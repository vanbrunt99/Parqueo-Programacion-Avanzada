using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Parqueo.Model.Entidades;
using Parqueo.Mvc.Modelos;

namespace Parqueo.Mvc.Controladores;

/// <summary>Inicio y cierre de sesión con alta automática mediante Google OAuth.</summary>
[AllowAnonymous]
public sealed class CuentaController : Controller
{
    private readonly SignInManager<IdentityUser> _signIn;
    private readonly UserManager<IdentityUser> _users;
    private readonly RoleManager<IdentityRole> _roles;
    private readonly IConfiguration _configuracion;

    public CuentaController(
        SignInManager<IdentityUser> signIn,
        UserManager<IdentityUser> users,
        RoleManager<IdentityRole> roles,
        IConfiguration configuracion)
    {
        _signIn = signIn;
        _users = users;
        _roles = roles;
        _configuracion = configuracion;
    }

    [HttpGet]
    public IActionResult Ingreso(string? returnUrl = null) =>
        View(new CuentaViewModel(GoogleConfigurado(), TempData["CuentaMensaje"] as string, returnUrl));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult IniciarConGoogle(string? returnUrl = null)
    {
        if (!GoogleConfigurado())
        {
            TempData["CuentaMensaje"] = "Configure las credenciales Google OAuth en User Secrets o en la configuración segura de la nube.";
            return RedirectToAction(nameof(Ingreso), new { returnUrl });
        }

        string destino = Url.Action(nameof(CompletarGoogle), "Cuenta", new { returnUrl })!;
        var propiedades = _signIn.ConfigureExternalAuthenticationProperties(GoogleDefaults.AuthenticationScheme, destino);
        return Challenge(propiedades, GoogleDefaults.AuthenticationScheme);
    }

    [HttpGet]
    public async Task<IActionResult> CompletarGoogle(string? returnUrl = null)
    {
        var informacion = await _signIn.GetExternalLoginInfoAsync();
        if (informacion is null)
        {
            return Error("No se recibió la confirmación de Google. Vuelva a iniciar sesión.", returnUrl);
        }

        string? correo = informacion.Principal.FindFirstValue(ClaimTypes.Email)
            ?? informacion.Principal.FindFirstValue("email");
        string? correoVerificado = informacion.Principal.FindFirstValue("email_verified")
            ?? informacion.Principal.FindFirstValue("verified_email");
        if (string.IsNullOrWhiteSpace(correo) || !bool.TryParse(correoVerificado, out bool verificado) || !verificado)
        {
            return Error("Google no confirmó una dirección de correo verificada para esta cuenta.", returnUrl);
        }

        await AsegurarRolesAsync();
        var usuario = await _users.FindByLoginAsync(informacion.LoginProvider, informacion.ProviderKey);
        if (usuario is null)
        {
            usuario = await _users.FindByEmailAsync(correo);
            if (usuario is null)
            {
                usuario = new IdentityUser { UserName = correo, Email = correo, EmailConfirmed = true };
                var creado = await _users.CreateAsync(usuario);
                if (!creado.Succeeded)
                {
                    return Error("No se pudo crear el perfil local. Vuelva a intentarlo o contacte al administrador.", returnUrl);
                }
            }
            else if (!usuario.EmailConfirmed)
            {
                return Error("La cuenta local existente todavía no tiene el correo confirmado.", returnUrl);
            }

            var login = new UserLoginInfo(informacion.LoginProvider, informacion.ProviderKey, informacion.ProviderDisplayName);
            var vinculado = await _users.AddLoginAsync(usuario, login);
            if (!vinculado.Succeeded)
            {
                return Error("No se pudo vincular la cuenta Google al perfil local.", returnUrl);
            }
        }

        await AsignarPerfilInicialAsync(usuario, correo);
        await _signIn.SignInAsync(usuario, isPersistent: true);
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "Inicio");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Salir()
    {
        await _signIn.SignOutAsync();
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        return RedirectToAction("Index", "Inicio");
    }

    [HttpGet]
    public IActionResult Denegado() =>
        View(new CuentaViewModel(GoogleConfigurado(), "Su perfil no tiene permiso para realizar esa operación.", null));

    private bool GoogleConfigurado() =>
        !string.IsNullOrWhiteSpace(_configuracion["Authentication:Google:ClientId"])
        && !string.IsNullOrWhiteSpace(_configuracion["Authentication:Google:ClientSecret"]);

    private async Task AsegurarRolesAsync()
    {
        foreach (string nombre in RolesParqueo.Todos)
        {
            if (await _roles.RoleExistsAsync(nombre))
            {
                continue;
            }

            var resultado = await _roles.CreateAsync(new IdentityRole(nombre));
            if (!resultado.Succeeded && !await _roles.RoleExistsAsync(nombre))
            {
                throw new InvalidOperationException($"No se pudo registrar el perfil {nombre}.");
            }
        }
    }

    private async Task AsignarPerfilInicialAsync(IdentityUser usuario, string correo)
    {
        var actuales = await _users.GetRolesAsync(usuario);
        string? administradorInicial = _configuracion["Identity:AdministradorInicial"];
        string? perfil = !string.IsNullOrWhiteSpace(administradorInicial)
            && string.Equals(administradorInicial.Trim(), correo, StringComparison.OrdinalIgnoreCase)
                ? RolesParqueo.Administrador
                : actuales.FirstOrDefault();

        perfil ??= RolesParqueo.SoloLectura;

        if (!actuales.Contains(perfil, StringComparer.Ordinal))
        {
            var asignado = await _users.AddToRoleAsync(usuario, perfil);
            if (!asignado.Succeeded)
            {
                throw new InvalidOperationException("No se pudo asignar un perfil al usuario.");
            }
        }

        var sobrantes = actuales.Where(nombre => nombre != perfil).ToArray();
        if (sobrantes.Length > 0)
        {
            var retirados = await _users.RemoveFromRolesAsync(usuario, sobrantes);
            if (!retirados.Succeeded)
            {
                throw new InvalidOperationException("No se pudo normalizar el perfil del usuario.");
            }
        }
    }

    private IActionResult Error(string mensaje, string? returnUrl)
    {
        TempData["CuentaMensaje"] = mensaje;
        return RedirectToAction(nameof(Ingreso), new { returnUrl });
    }
}

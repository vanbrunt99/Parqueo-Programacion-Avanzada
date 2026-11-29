using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Parqueo.Model.Entidades;
using Parqueo.Mvc.Modelos;

namespace Parqueo.Mvc.Controladores;

/// <summary>Administración de perfiles: solo el administrador puede cambiar roles.</summary>
[Authorize(Roles = RolesParqueo.Administrador)]
public sealed class AdministracionController : Controller
{
    private readonly UserManager<IdentityUser> _users;

    public AdministracionController(UserManager<IdentityUser> users)
    {
        _users = users;
    }

    [HttpGet]
    public async Task<IActionResult> Usuarios(CancellationToken cancelacion)
    {
        var usuarios = await _users.Users.OrderBy(u => u.Email).ToListAsync(cancelacion);
        var filas = new List<UsuarioPerfilViewModel>(usuarios.Count);
        foreach (var usuario in usuarios)
        {
            var perfiles = await _users.GetRolesAsync(usuario);
            filas.Add(new UsuarioPerfilViewModel(usuario.Id, usuario.Email ?? usuario.UserName ?? "(sin correo)",
                perfiles.FirstOrDefault() ?? RolesParqueo.SoloLectura));
        }

        return View(filas);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarPerfil(CambiarPerfilViewModel formulario)
    {
        if (!RolesParqueo.Todos.Contains(formulario.Perfil, StringComparer.Ordinal))
        {
            return BadRequest("Seleccione un perfil permitido.");
        }

        var usuario = await _users.FindByIdAsync(formulario.Id);
        if (usuario is null)
        {
            return NotFound();
        }

        var anteriores = await _users.GetRolesAsync(usuario);
        if (anteriores.Contains(RolesParqueo.Administrador, StringComparer.Ordinal)
            && formulario.Perfil != RolesParqueo.Administrador)
        {
            var administradores = await _users.GetUsersInRoleAsync(RolesParqueo.Administrador);
            if (administradores.Count <= 1)
            {
                TempData["AvisoError"] = "No se puede retirar el perfil del último administrador.";
                return RedirectToAction(nameof(Usuarios));
            }
        }

        if (!anteriores.Contains(formulario.Perfil, StringComparer.Ordinal))
        {
            var agregado = await _users.AddToRoleAsync(usuario, formulario.Perfil);
            if (!agregado.Succeeded)
            {
                TempData["AvisoError"] = "No se pudo asignar el perfil seleccionado.";
                return RedirectToAction(nameof(Usuarios));
            }
        }

        var quitar = anteriores.Where(r => r != formulario.Perfil).ToArray();
        if (quitar.Length > 0)
        {
            await _users.RemoveFromRolesAsync(usuario, quitar);
        }

        TempData["Aviso"] = $"Se actualizó el perfil de {usuario.Email ?? usuario.UserName}.";
        return RedirectToAction(nameof(Usuarios));
    }
}

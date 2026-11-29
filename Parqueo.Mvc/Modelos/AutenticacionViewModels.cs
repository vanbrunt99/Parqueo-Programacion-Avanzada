namespace Parqueo.Mvc.Modelos;

public sealed record CuentaViewModel(bool GoogleConfigurado, string? Mensaje, string? ReturnUrl);

public sealed record UsuarioPerfilViewModel(string Id, string Correo, string Perfil);

public sealed class CambiarPerfilViewModel
{
    public string Id { get; set; } = string.Empty;

    public string Perfil { get; set; } = string.Empty;
}

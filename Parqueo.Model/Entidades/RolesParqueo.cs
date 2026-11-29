namespace Parqueo.Model.Entidades;

/// <summary>Roles usados por MVC y por el alta automática de cuentas externas.</summary>
public static class RolesParqueo
{
    public const string SoloLectura = "ReadOnly";
    public const string Cajero = "Cajero";
    public const string Administrador = "Administrador";

    public static readonly IReadOnlyList<string> Todos = [SoloLectura, Cajero, Administrador];
}

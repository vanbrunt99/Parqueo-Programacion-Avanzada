using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Parqueo.Model.Contexto;

/// <summary>
/// Configuración de diseño para generar migraciones sin imprimir ni incrustar la cadena
/// privada del curso. El comando de actualización usa ConnectionStrings:ParqueoDb.
/// </summary>
public sealed class ParqueoIdentityContextFactory : IDesignTimeDbContextFactory<ParqueoIdentityContext>
{
    public ParqueoIdentityContext CreateDbContext(string[] args)
    {
        string cadena = Environment.GetEnvironmentVariable("ConnectionStrings__ParqueoDb")
            ?? "Host=localhost;Database=parqueo_design;Username=parqueo;Password=placeholder";
        var opciones = new DbContextOptionsBuilder<ParqueoIdentityContext>()
            .UseNpgsql(cadena)
            .Options;
        return new ParqueoIdentityContext(opciones);
    }
}

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Parqueo.Model.Contexto;

/// <summary>Usuarios, roles, accesos externos y relaciones de Identity en el esquema personal.</summary>
public sealed class ParqueoIdentityContext(DbContextOptions<ParqueoIdentityContext> opciones)
    : IdentityDbContext<IdentityUser>(opciones)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("user_13");
    }
}

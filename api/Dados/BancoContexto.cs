using HelpDesk.Api.Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace HelpDesk.Api.Dados;

public class BancoContexto(DbContextOptions<BancoContexto> opcoes) : DbContext(opcoes)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Chamado> Chamados => Set<Chamado>();

    protected override void ConfigureConventions(ModelConfigurationBuilder config)
    {
        // Enums viram texto no banco: mais fácil de ler e não quebra se a ordem mudar.
        config.Properties<Enum>().HaveConversion<string>().HaveMaxLength(20);
        // O SQLite não guarda o fuso. Tudo é gravado em UTC e lido como UTC.
        config.Properties<DateTime>().HaveConversion<ConversorUtc>();
    }

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.Entity<Usuario>(u =>
        {
            u.Property(x => x.Nome).HasMaxLength(100);
            u.Property(x => x.Email).HasMaxLength(200);
            u.HasIndex(x => x.Email).IsUnique();
        });

        modelo.Entity<Chamado>(c =>
        {
            c.Property(x => x.Titulo).HasMaxLength(120);
            c.Property(x => x.Descricao).HasMaxLength(4000);
            c.Property(x => x.Versao).IsConcurrencyToken();
            c.HasOne(x => x.Solicitante).WithMany().HasForeignKey(x => x.SolicitanteId).OnDelete(DeleteBehavior.Restrict);
            c.HasOne(x => x.Tecnico).WithMany().HasForeignKey(x => x.TecnicoId).OnDelete(DeleteBehavior.Restrict);
            c.HasMany(x => x.Eventos).WithOne().HasForeignKey(x => x.ChamadoId);
            c.HasIndex(x => new { x.Status, x.Prazo });
        });

        modelo.Entity<Evento>(e =>
        {
            e.Property(x => x.Texto).HasMaxLength(4000);
            e.HasOne(x => x.Autor).WithMany().HasForeignKey(x => x.AutorId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private class ConversorUtc() : ValueConverter<DateTime, DateTime>(
        v => v.ToUniversalTime(),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
}

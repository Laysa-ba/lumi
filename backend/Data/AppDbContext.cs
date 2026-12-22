using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Disciplina> Disciplinas => Set<Disciplina>();
    public DbSet<Material> Materiais => Set<Material>();
    public DbSet<Cartao> Cartoes => Set<Cartao>();
    public DbSet<QuestaoQuiz> QuestoesQuiz => Set<QuestaoQuiz>();
    public DbSet<TentativaQuiz> TentativasQuiz => Set<TentativaQuiz>();
    public DbSet<RegistroRevisao> RegistrosRevisao => Set<RegistroRevisao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<Material>()
            .HasOne(m => m.Disciplina)
            .WithMany()
            .HasForeignKey(m => m.DisciplinaId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Material>()
            .HasMany(m => m.Cartoes)
            .WithOne(c => c.Material)
            .HasForeignKey(c => c.MaterialId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Material>()
            .HasMany(m => m.QuestoesQuiz)
            .WithOne(q => q.Material)
            .HasForeignKey(q => q.MaterialId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RegistroRevisao>()
            .HasOne(r => r.Cartao)
            .WithMany()
            .HasForeignKey(r => r.CartaoId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TentativaQuiz>()
            .HasOne(t => t.Material)
            .WithMany()
            .HasForeignKey(t => t.MaterialId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

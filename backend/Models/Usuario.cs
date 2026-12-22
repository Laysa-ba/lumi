namespace backend.Models;

public class Usuario
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string SenhaHash { get; set; } = string.Empty;
    public int MetaDiariaCartoes { get; set; } = 20;
    public string Tema { get; set; } = "claro"; // "claro" ou "escuro"
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
}

using System.Text.Json.Serialization;

namespace backend.Models;

public class Disciplina
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }

    [JsonIgnore]
    public Usuario? Usuario { get; set; }

    public string Nome { get; set; } = string.Empty;
    public string CorHex { get; set; } = "#4A7C68";
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
}

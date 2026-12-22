using System.Text.Json.Serialization;

namespace backend.Models;

public class TentativaQuiz
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public int MaterialId { get; set; }

    [JsonIgnore]
    public Material? Material { get; set; }

    public int TotalQuestoes { get; set; }
    public int Acertos { get; set; }
    public DateTime RealizadoEm { get; set; } = DateTime.UtcNow;
}

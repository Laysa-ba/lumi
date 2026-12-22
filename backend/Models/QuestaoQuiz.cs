using System.Text.Json.Serialization;

namespace backend.Models;

public class QuestaoQuiz
{
    public int Id { get; set; }
    public int MaterialId { get; set; }

    [JsonIgnore]
    public Material? Material { get; set; }

    public string Enunciado { get; set; } = string.Empty;
    public string AlternativasJson { get; set; } = "[]";
    public int IndiceCorreto { get; set; }
    public string Explicacao { get; set; } = string.Empty;
}

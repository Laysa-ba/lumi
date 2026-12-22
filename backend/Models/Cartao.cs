using System.Text.Json.Serialization;

namespace backend.Models;

public class Cartao
{
    public int Id { get; set; }
    public int MaterialId { get; set; }

    [JsonIgnore]
    public Material? Material { get; set; }

    public string Enunciado { get; set; } = string.Empty;
    public string AlternativasJson { get; set; } = "[]"; // Array JSON com 4 opções (A-D)
    public int IndiceCorreto { get; set; } // 0 = A, 1 = B, 2 = C, 3 = D
    public string Explicacao { get; set; } = string.Empty;

    // Revisão espaçada (SM-2)
    public string Status { get; set; } = "novo"; // "novo", "aprendizagem" ou "dominado"
    public int Repeticoes { get; set; }
    public int IntervaloDias { get; set; }
    public double FatorFacilidade { get; set; } = 2.5;
    public DateTime ProximaRevisaoEm { get; set; } = DateTime.UtcNow;
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
}

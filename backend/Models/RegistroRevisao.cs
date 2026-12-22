using System.Text.Json.Serialization;

namespace backend.Models;

public class RegistroRevisao
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public int CartaoId { get; set; }

    [JsonIgnore]
    public Cartao? Cartao { get; set; }

    // 1 = Não lembrei, 2 = Difícil, 3 = Bom, 4 = Fácil
    public int Qualidade { get; set; }
    public bool? Acertou { get; set; }
    public DateTime RevisadoEm { get; set; } = DateTime.UtcNow;
}

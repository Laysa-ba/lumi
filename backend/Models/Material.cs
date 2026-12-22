using System.Text.Json.Serialization;

namespace backend.Models;

public class Material
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }

    [JsonIgnore]
    public Usuario? Usuario { get; set; }

    public int DisciplinaId { get; set; }
    public Disciplina? Disciplina { get; set; }

    public string Titulo { get; set; } = string.Empty;
    public string TipoOrigem { get; set; } = "texto"; // "texto" ou "pdf"
    public string? NomeArquivoOriginal { get; set; }
    public string ConteudoOriginal { get; set; } = string.Empty;
    public string? ResumoEstruturado { get; set; }
    public string NivelDetalhe { get; set; } = "equilibrado"; // "enxuto", "equilibrado" ou "detalhado"
    public string Status { get; set; } = "pronto"; // "processando", "pronto" ou "erro"
    public bool Favorito { get; set; }
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

    public List<Cartao> Cartoes { get; set; } = new();
    public List<QuestaoQuiz> QuestoesQuiz { get; set; } = new();
}

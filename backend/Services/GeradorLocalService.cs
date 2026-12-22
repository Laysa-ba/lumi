using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using backend.Models;

namespace backend.Services;

public record ConteudoGerado(
    string? ResumoEstruturado,
    List<Cartao> Cartoes,
    List<QuestaoQuiz> QuestoesQuiz
);

public class GeradorLocalService
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly string[] DistratoresPadrao =
    [
        "Aplica-se apenas em situações excepcionais sem relação com o tema principal.",
        "Representa o oposto do conceito descrito no material de estudo.",
        "Refere-se exclusivamente a uma regra histórica sem efeito prático atual.",
        "Indica uma prática desaconselhada pela abordagem apresentada no texto."
    ];

    public ConteudoGerado Gerar(
        string titulo,
        string conteudoOriginal,
        string nivelDetalhe,
        bool gerarResumo,
        bool gerarCartoes,
        bool gerarQuiz)
    {
        var nivel = (nivelDetalhe ?? "equilibrado").Trim().ToLowerInvariant();
        var qtdTopicos = nivel switch
        {
            "enxuto" => 3,
            "detalhado" => 8,
            _ => 5
        };

        var frases = ExtrairFrases(conteudoOriginal);
        var pares = ExtrairParesConceitoDefinicao(frases);

        string? resumo = null;
        if (gerarResumo)
        {
            resumo = MontarResumo(titulo, frases, qtdTopicos);
        }

        var cartoes = new List<Cartao>();
        var questoes = new List<QuestaoQuiz>();

        var qtdItens = Math.Max(1, Math.Min(qtdTopicos, Math.Max(frases.Count, pares.Count)));

        if (gerarCartoes)
        {
            for (var i = 0; i < qtdItens; i++)
            {
                var (enunciado, alternativas, indiceCorreto, explicacao) =
                    MontarQuestaoMultiplaEscolha(titulo, frases, pares, i);

                cartoes.Add(new Cartao
                {
                    Enunciado = enunciado,
                    AlternativasJson = JsonSerializer.Serialize(alternativas, JsonOpts),
                    IndiceCorreto = indiceCorreto,
                    Explicacao = explicacao,
                    Status = "novo",
                    Repeticoes = 0,
                    IntervaloDias = 0,
                    FatorFacilidade = 2.5,
                    ProximaRevisaoEm = DateTime.UtcNow
                });
            }
        }

        if (gerarQuiz)
        {
            for (var i = 0; i < qtdItens; i++)
            {
                var (enunciado, alternativas, indiceCorreto, explicacao) =
                    MontarQuestaoMultiplaEscolha(titulo, frases, pares, i, prefixoQuiz: true);

                questoes.Add(new QuestaoQuiz
                {
                    Enunciado = enunciado,
                    AlternativasJson = JsonSerializer.Serialize(alternativas, JsonOpts),
                    IndiceCorreto = indiceCorreto,
                    Explicacao = explicacao
                });
            }
        }

        return new ConteudoGerado(resumo, cartoes, questoes);
    }

    private static List<string> ExtrairFrases(string texto)
    {
        var limpo = Regex.Replace(texto ?? string.Empty, @"\s+", " ").Trim();
        if (string.IsNullOrEmpty(limpo))
            return [];

        var brutas = Regex.Split(limpo, @"(?<=[.!?;\n])\s+");
        var resultado = brutas
            .Select(f => f.Trim().TrimEnd(';'))
            .Where(f => f.Length >= 18)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (resultado.Count == 0)
            resultado.Add(limpo);

        return resultado;
    }

    private static List<(string Termo, string Definicao)> ExtrairParesConceitoDefinicao(List<string> frases)
    {
        var pares = new List<(string, string)>();
        foreach (var frase in frases)
        {
            var idx = frase.IndexOf(':');
            if (idx > 2 && idx < 45 && idx < frase.Length - 10)
            {
                var termo = frase[..idx].Trim().TrimStart('-', '*', '•', ' ');
                var definicao = frase[(idx + 1)..].Trim();
                if (termo.Length >= 2 && definicao.Length >= 8)
                {
                    pares.Add((termo, definicao));
                }
            }
        }
        return pares;
    }

    private static string MontarResumo(string titulo, List<string> frases, int limite)
    {
        var sb = new StringBuilder();
        sb.AppendLine("## Visão geral");
        sb.AppendLine($"Síntese estruturada gerada a partir do material **\"{titulo}\"** (prévia local — conecte uma API de IA para aprofundar o resumo).");
        sb.AppendLine();

        foreach (var frase in frases.Take(limite))
        {
            var idx = frase.IndexOf(':');
            if (idx > 2 && idx < 45 && idx < frase.Length - 5)
            {
                var termo = frase[..idx].Trim().TrimStart('-', '*', '•', ' ');
                var resto = frase[(idx + 1)..].Trim();
                sb.AppendLine($"- **{termo}:** {resto}");
            }
            else
            {
                sb.AppendLine($"- {frase}");
            }
        }

        return sb.ToString().TrimEnd();
    }

    private static (string Enunciado, string[] Alternativas, int IndiceCorreto, string Explicacao)
        MontarQuestaoMultiplaEscolha(
            string titulo,
            List<string> frases,
            List<(string Termo, string Definicao)> pares,
            int indice,
            bool prefixoQuiz = false)
    {
        string enunciado;
        string respostaCorreta;
        var candidatosDistrator = new List<string>();

        if (indice < pares.Count)
        {
            var (termo, definicao) = pares[indice];
            enunciado = prefixoQuiz
                ? $"De acordo com o material, qual alternativa define corretamente “{termo}”?"
                : $"Como você explicaria “{termo}”?";
            respostaCorreta = Encurtar(definicao, 160);
            candidatosDistrator.AddRange(
                pares.Where((_, j) => j != indice).Select(p => Encurtar(p.Definicao, 160)));
            candidatosDistrator.AddRange(
                frases.Where(f => !f.Contains(definicao, StringComparison.OrdinalIgnoreCase))
                      .Select(f => Encurtar(f, 160)));
        }
        else if (frases.Count > 0)
        {
            var alvo = frases[indice % frases.Count];
            enunciado = prefixoQuiz
                ? $"Qual afirmação está de acordo com o conteúdo de “{titulo}”?"
                : $"Sobre “{titulo}”, qual das alternativas resume corretamente o ponto central {indice + 1}?";
            respostaCorreta = Encurtar(alvo, 160);
            candidatosDistrator.AddRange(
                frases.Where((_, j) => j != indice % frases.Count).Select(f => Encurtar(f, 160)));
        }
        else
        {
            enunciado = $"Qual é o tema principal de “{titulo}”?";
            respostaCorreta = $"O conteúdo apresentado em {titulo}.";
        }

        var opcoes = new List<string> { respostaCorreta };
        foreach (var cand in candidatosDistrator.Concat(DistratoresPadrao))
        {
            if (opcoes.Count == 4) break;
            if (!opcoes.Contains(cand, StringComparer.OrdinalIgnoreCase))
                opcoes.Add(cand);
        }

        while (opcoes.Count < 4)
        {
            opcoes.Add($"Alternativa complementar {opcoes.Count + 1} sem relação direta com o texto.");
        }

        // Posição determinística variada (0 a 3) sem ficar sempre na letra A
        var posicaoCorreta = (indice + (prefixoQuiz ? 2 : 1)) % 4;
        var alternativas = new string[4];
        alternativas[posicaoCorreta] = opcoes[0];

        var cursor = 1;
        for (var p = 0; p < 4; p++)
        {
            if (p == posicaoCorreta) continue;
            alternativas[p] = opcoes[cursor++];
        }

        var explicacao = $"Com base no material original: {respostaCorreta}";
        return (enunciado, alternativas, posicaoCorreta, explicacao);
    }

    private static string Encurtar(string texto, int max)
    {
        if (texto.Length <= max) return texto;
        return texto[..(max - 1)].TrimEnd() + "…";
    }
}

using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using backend.Data;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class MateriaisController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly GeradorLocalService _gerador;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public MateriaisController(AppDbContext db, GeradorLocalService gerador)
    {
        _db = db;
        _gerador = gerador;
    }

    public record CriarMaterialRequest(
        string Titulo,
        int DisciplinaId,
        string ConteudoOriginal,
        string? NivelDetalhe,
        bool GerarResumo = true,
        bool GerarCartoes = true,
        bool GerarQuiz = true
    );

    public record AtualizarMaterialRequest(string Titulo, int? DisciplinaId, string? ResumoEstruturado, bool? Favorito);
    public record RegenerarMaterialRequest(string? NivelDetalhe, bool GerarResumo = true, bool GerarCartoes = true, bool GerarQuiz = true);
    public record CartaoRequest(string Enunciado, string[] Alternativas, int IndiceCorreto, string? Explicacao);
    public record TentativaQuizRequest(int TotalQuestoes, int Acertos);
    public record ConverterErrosRequest(List<int> QuestaoIds);

    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromQuery] int? disciplinaId,
        [FromQuery] string? busca,
        [FromQuery] bool? favorito,
        [FromQuery] bool? comPendentes)
    {
        var usuarioId = ObterUsuarioId();
        var fimHoje = DateTime.UtcNow.Date.AddDays(1);

        var query = _db.Materiais
            .Include(m => m.Disciplina)
            .Include(m => m.Cartoes)
            .Include(m => m.QuestoesQuiz)
            .Where(m => m.UsuarioId == usuarioId);

        if (disciplinaId.HasValue)
            query = query.Where(m => m.DisciplinaId == disciplinaId.Value);

        if (favorito == true)
            query = query.Where(m => m.Favorito);

        var materiais = await query
            .OrderByDescending(m => m.CriadoEm)
            .ThenByDescending(m => m.Id)
            .ToListAsync();

        var tentativas = await _db.TentativasQuiz
            .Where(t => t.UsuarioId == usuarioId)
            .OrderByDescending(t => t.RealizadoEm)
            .ToListAsync();

        var termo = (busca ?? string.Empty).Trim().ToLowerInvariant();

        var resultado = materiais
            .Select(m =>
            {
                var pendentes = m.Cartoes.Count(c => c.ProximaRevisaoEm < fimHoje);
                var ultima = tentativas.FirstOrDefault(t => t.MaterialId == m.Id);
                return new
                {
                    m.Id,
                    m.Titulo,
                    m.DisciplinaId,
                    disciplinaNome = m.Disciplina?.Nome ?? "",
                    disciplinaCor = m.Disciplina?.CorHex ?? "#4A7C68",
                    m.TipoOrigem,
                    m.NivelDetalhe,
                    m.Status,
                    m.Favorito,
                    m.CriadoEm,
                    totalCartoes = m.Cartoes.Count,
                    pendentes,
                    totalQuestoesQuiz = m.QuestoesQuiz.Count,
                    ultimoQuizPct = ultima is null
                        ? (int?)null
                        : (int)Math.Round((double)ultima.Acertos / Math.Max(1, ultima.TotalQuestoes) * 100)
                };
            })
            .Where(x => string.IsNullOrEmpty(termo)
                || x.Titulo.ToLowerInvariant().Contains(termo)
                || x.disciplinaNome.ToLowerInvariant().Contains(termo))
            .Where(x => comPendentes != true || x.pendentes > 0)
            .ToList();

        return Ok(resultado);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Obter(int id)
    {
        var usuarioId = ObterUsuarioId();
        var m = await _db.Materiais
            .Include(x => x.Disciplina)
            .Include(x => x.Cartoes)
            .Include(x => x.QuestoesQuiz)
            .FirstOrDefaultAsync(x => x.Id == id && x.UsuarioId == usuarioId);

        if (m is null) return NotFound();

        var ultimaTentativa = await _db.TentativasQuiz
            .Where(t => t.UsuarioId == usuarioId && t.MaterialId == id)
            .OrderByDescending(t => t.RealizadoEm)
            .Select(t => new { t.TotalQuestoes, t.Acertos, t.RealizadoEm })
            .FirstOrDefaultAsync();

        return Ok(MontarDetalheDto(m, ultimaTentativa));
    }

    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] CriarMaterialRequest req)
    {
        var usuarioId = ObterUsuarioId();
        var titulo = (req.Titulo ?? string.Empty).Trim();
        var conteudo = (req.ConteudoOriginal ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(titulo))
            return BadRequest("Informe o título do material.");

        if (string.IsNullOrWhiteSpace(conteudo))
            return BadRequest("Cole o texto ou as anotações do material.");

        if (!req.GerarResumo && !req.GerarCartoes && !req.GerarQuiz)
            return BadRequest("Selecione pelo menos um tipo de conteúdo para gerar.");

        var disciplina = await _db.Disciplinas
            .FirstOrDefaultAsync(d => d.Id == req.DisciplinaId && d.UsuarioId == usuarioId);

        if (disciplina is null)
            return BadRequest("Disciplina inválida.");

        var nivel = (req.NivelDetalhe ?? "equilibrado").Trim().ToLowerInvariant();
        if (nivel != "enxuto" && nivel != "equilibrado" && nivel != "detalhado")
            nivel = "equilibrado";

        var gerado = _gerador.Gerar(
            titulo, conteudo, nivel, req.GerarResumo, req.GerarCartoes, req.GerarQuiz);

        var material = new Material
        {
            UsuarioId = usuarioId,
            DisciplinaId = disciplina.Id,
            Disciplina = disciplina,
            Titulo = titulo,
            TipoOrigem = "texto",
            ConteudoOriginal = conteudo,
            ResumoEstruturado = gerado.ResumoEstruturado,
            NivelDetalhe = nivel,
            Status = "pronto",
            CriadoEm = DateTime.UtcNow,
            Cartoes = gerado.Cartoes,
            QuestoesQuiz = gerado.QuestoesQuiz
        };

        _db.Materiais.Add(material);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(Obter), new { id = material.Id }, MontarDetalheDto(material, null));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Atualizar(int id, [FromBody] AtualizarMaterialRequest req)
    {
        var usuarioId = ObterUsuarioId();
        var material = await _db.Materiais
            .Include(m => m.Disciplina)
            .Include(m => m.Cartoes)
            .Include(m => m.QuestoesQuiz)
            .FirstOrDefaultAsync(m => m.Id == id && m.UsuarioId == usuarioId);

        if (material is null) return NotFound();

        var titulo = (req.Titulo ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(titulo))
            return BadRequest("O título não pode ficar vazio.");

        if (req.DisciplinaId.HasValue && req.DisciplinaId.Value != material.DisciplinaId)
        {
            var disc = await _db.Disciplinas
                .FirstOrDefaultAsync(d => d.Id == req.DisciplinaId.Value && d.UsuarioId == usuarioId);
            if (disc is null) return BadRequest("Disciplina inválida.");
            material.DisciplinaId = disc.Id;
            material.Disciplina = disc;
        }

        material.Titulo = titulo;
        if (req.ResumoEstruturado is not null)
            material.ResumoEstruturado = req.ResumoEstruturado;
        if (req.Favorito.HasValue)
            material.Favorito = req.Favorito.Value;

        await _db.SaveChangesAsync();
        return Ok(MontarDetalheDto(material, null));
    }

    [HttpPatch("{id:int}/favorito")]
    public async Task<IActionResult> AlternarFavorito(int id)
    {
        var usuarioId = ObterUsuarioId();
        var material = await _db.Materiais
            .FirstOrDefaultAsync(m => m.Id == id && m.UsuarioId == usuarioId);

        if (material is null) return NotFound();

        material.Favorito = !material.Favorito;
        await _db.SaveChangesAsync();
        return Ok(new { material.Id, material.Favorito });
    }

    [HttpPost("{id:int}/regenerar")]
    public async Task<IActionResult> Regenerar(int id, [FromBody] RegenerarMaterialRequest req)
    {
        var usuarioId = ObterUsuarioId();
        var material = await _db.Materiais
            .Include(m => m.Disciplina)
            .Include(m => m.Cartoes)
            .Include(m => m.QuestoesQuiz)
            .FirstOrDefaultAsync(m => m.Id == id && m.UsuarioId == usuarioId);

        if (material is null) return NotFound();

        var nivel = (req.NivelDetalhe ?? material.NivelDetalhe).Trim().ToLowerInvariant();
        var gerado = _gerador.Gerar(
            material.Titulo,
            material.ConteudoOriginal,
            nivel,
            req.GerarResumo,
            req.GerarCartoes,
            req.GerarQuiz);

        material.NivelDetalhe = nivel;

        if (req.GerarResumo)
            material.ResumoEstruturado = gerado.ResumoEstruturado;

        if (req.GerarCartoes)
        {
            _db.Cartoes.RemoveRange(material.Cartoes);
            material.Cartoes = gerado.Cartoes;
        }

        if (req.GerarQuiz)
        {
            _db.QuestoesQuiz.RemoveRange(material.QuestoesQuiz);
            material.QuestoesQuiz = gerado.QuestoesQuiz;
        }

        material.Status = "pronto";
        await _db.SaveChangesAsync();
        return Ok(MontarDetalheDto(material, null));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Excluir(int id)
    {
        var usuarioId = ObterUsuarioId();
        var material = await _db.Materiais
            .FirstOrDefaultAsync(m => m.Id == id && m.UsuarioId == usuarioId);

        if (material is null) return NotFound();

        _db.Materiais.Remove(material);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // --- Cartões (questões A-D revisáveis) ---
    [HttpPost("{id:int}/cartoes")]
    public async Task<IActionResult> AdicionarCartao(int id, [FromBody] CartaoRequest req)
    {
        var usuarioId = ObterUsuarioId();
        var material = await _db.Materiais
            .FirstOrDefaultAsync(m => m.Id == id && m.UsuarioId == usuarioId);

        if (material is null) return NotFound();

        var erro = ValidarCartao(req);
        if (erro is not null) return BadRequest(erro);

        var cartao = new Cartao
        {
            MaterialId = material.Id,
            Enunciado = req.Enunciado.Trim(),
            AlternativasJson = JsonSerializer.Serialize(req.Alternativas.Select(a => a.Trim()).ToArray(), JsonOpts),
            IndiceCorreto = req.IndiceCorreto,
            Explicacao = (req.Explicacao ?? string.Empty).Trim(),
            Status = "novo",
            ProximaRevisaoEm = DateTime.UtcNow
        };

        _db.Cartoes.Add(cartao);
        await _db.SaveChangesAsync();
        return Created("", CartaoParaDto(cartao));
    }

    [HttpPut("cartoes/{cartaoId:int}")]
    public async Task<IActionResult> EditarCartao(int cartaoId, [FromBody] CartaoRequest req)
    {
        var usuarioId = ObterUsuarioId();
        var cartao = await _db.Cartoes
            .Include(c => c.Material)
            .FirstOrDefaultAsync(c => c.Id == cartaoId && c.Material!.UsuarioId == usuarioId);

        if (cartao is null) return NotFound();

        var erro = ValidarCartao(req);
        if (erro is not null) return BadRequest(erro);

        cartao.Enunciado = req.Enunciado.Trim();
        cartao.AlternativasJson = JsonSerializer.Serialize(req.Alternativas.Select(a => a.Trim()).ToArray(), JsonOpts);
        cartao.IndiceCorreto = req.IndiceCorreto;
        cartao.Explicacao = (req.Explicacao ?? string.Empty).Trim();

        await _db.SaveChangesAsync();
        return Ok(CartaoParaDto(cartao));
    }

    [HttpDelete("cartoes/{cartaoId:int}")]
    public async Task<IActionResult> ExcluirCartao(int cartaoId)
    {
        var usuarioId = ObterUsuarioId();
        var cartao = await _db.Cartoes
            .Include(c => c.Material)
            .FirstOrDefaultAsync(c => c.Id == cartaoId && c.Material!.UsuarioId == usuarioId);

        if (cartao is null) return NotFound();

        _db.Cartoes.Remove(cartao);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // --- Quiz ---
    [HttpPost("{id:int}/quiz/tentativas")]
    public async Task<IActionResult> RegistrarTentativaQuiz(int id, [FromBody] TentativaQuizRequest req)
    {
        var usuarioId = ObterUsuarioId();
        var existe = await _db.Materiais.AnyAsync(m => m.Id == id && m.UsuarioId == usuarioId);
        if (!existe) return NotFound();

        if (req.TotalQuestoes <= 0 || req.Acertos < 0 || req.Acertos > req.TotalQuestoes)
            return BadRequest("Dados da tentativa inválidos.");

        var tentativa = new TentativaQuiz
        {
            UsuarioId = usuarioId,
            MaterialId = id,
            TotalQuestoes = req.TotalQuestoes,
            Acertos = req.Acertos,
            RealizadoEm = DateTime.UtcNow
        };

        _db.TentativasQuiz.Add(tentativa);
        await _db.SaveChangesAsync();

        var pct = (int)Math.Round((double)tentativa.Acertos / tentativa.TotalQuestoes * 100);
        return Ok(new { tentativa.Id, tentativa.TotalQuestoes, tentativa.Acertos, percentual = pct, tentativa.RealizadoEm });
    }

    [HttpPost("{id:int}/quiz/erros-para-cartoes")]
    public async Task<IActionResult> ConverterErrosEmCartoes(int id, [FromBody] ConverterErrosRequest req)
    {
        var usuarioId = ObterUsuarioId();
        var material = await _db.Materiais
            .Include(m => m.Cartoes)
            .Include(m => m.QuestoesQuiz)
            .FirstOrDefaultAsync(m => m.Id == id && m.UsuarioId == usuarioId);

        if (material is null) return NotFound();
        if (req.QuestaoIds is null || req.QuestaoIds.Count == 0)
            return Ok(new { adicionados = 0 });

        var existentes = material.Cartoes
            .Select(c => c.Enunciado.Trim().ToLowerInvariant())
            .ToHashSet();

        var novos = new List<Cartao>();
        foreach (var q in material.QuestoesQuiz.Where(q => req.QuestaoIds.Contains(q.Id)))
        {
            if (existentes.Contains(q.Enunciado.Trim().ToLowerInvariant()))
                continue;

            novos.Add(new Cartao
            {
                MaterialId = material.Id,
                Enunciado = q.Enunciado,
                AlternativasJson = q.AlternativasJson,
                IndiceCorreto = q.IndiceCorreto,
                Explicacao = q.Explicacao,
                Status = "novo",
                ProximaRevisaoEm = DateTime.UtcNow
            });
            existentes.Add(q.Enunciado.Trim().ToLowerInvariant());
        }

        if (novos.Count > 0)
        {
            _db.Cartoes.AddRange(novos);
            await _db.SaveChangesAsync();
        }

        return Ok(new { adicionados = novos.Count });
    }

    private int ObterUsuarioId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(claim, out var id)
            ? id
            : throw new UnauthorizedAccessException("Usuário não identificado no token.");
    }

    private static string? ValidarCartao(CartaoRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Enunciado))
            return "Informe o enunciado da questão.";
        if (req.Alternativas is null || req.Alternativas.Length != 4 || req.Alternativas.Any(string.IsNullOrWhiteSpace))
            return "Informe exatamente 4 alternativas (A–D) preenchidas.";
        if (req.IndiceCorreto < 0 || req.IndiceCorreto > 3)
            return "Selecione a alternativa correta (A–D).";
        return null;
    }

    private static object MontarDetalheDto(Material m, object? ultimaTentativa) => new
    {
        m.Id,
        m.Titulo,
        m.DisciplinaId,
        disciplinaNome = m.Disciplina?.Nome ?? "",
        disciplinaCor = m.Disciplina?.CorHex ?? "#4A7C68",
        m.TipoOrigem,
        m.NomeArquivoOriginal,
        m.ConteudoOriginal,
        m.ResumoEstruturado,
        m.NivelDetalhe,
        m.Status,
        m.Favorito,
        m.CriadoEm,
        cartoes = m.Cartoes.OrderBy(c => c.Id).Select(CartaoParaDto).ToList(),
        questoesQuiz = m.QuestoesQuiz.OrderBy(q => q.Id).Select(q => new
        {
            q.Id,
            q.Enunciado,
            alternativas = LerAlternativas(q.AlternativasJson),
            q.IndiceCorreto,
            q.Explicacao
        }).ToList(),
        ultimaTentativa
    };

    private static object CartaoParaDto(Cartao c) => new
    {
        c.Id,
        c.MaterialId,
        c.Enunciado,
        alternativas = LerAlternativas(c.AlternativasJson),
        c.IndiceCorreto,
        c.Explicacao,
        c.Status,
        c.Repeticoes,
        c.IntervaloDias,
        c.ProximaRevisaoEm
    };

    private static string[] LerAlternativas(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<string[]>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }
}

using System.Security.Claims;
using backend.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ProgressoController : ControllerBase
{
    private readonly AppDbContext _db;

    public ProgressoController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Obter([FromQuery] int dias = 7)
    {
        var usuarioId = ObterUsuarioId();
        var diasPeriodo = dias == 30 ? 30 : 7;

        var hoje = DateTime.UtcNow.Date;
        var inicioPeriodo = hoje.AddDays(-(diasPeriodo - 1));
        var fimHoje = hoje.AddDays(1);

        var usuario = await _db.Usuarios.FindAsync(usuarioId);
        if (usuario is null) return NotFound();

        var registros = await _db.RegistrosRevisao
            .Include(r => r.Cartao)
            .Where(r => r.UsuarioId == usuarioId && r.RevisadoEm >= inicioPeriodo && r.RevisadoEm < fimHoje)
            .ToListAsync();

        var diasHistorico = Enumerable.Range(0, diasPeriodo)
            .Select(offset => inicioPeriodo.AddDays(offset))
            .Select(data => new
            {
                data = data.ToString("yyyy-MM-dd"),
                quantidade = registros.Count(r => r.RevisadoEm.Date == data),
                ehHoje = data == hoje
            })
            .ToList();

        var disciplinas = await _db.Disciplinas
            .Where(d => d.UsuarioId == usuarioId)
            .OrderBy(d => d.CriadoEm)
            .ToListAsync();

        var materiais = await _db.Materiais
            .Include(m => m.Cartoes)
            .Where(m => m.UsuarioId == usuarioId)
            .ToListAsync();

        var todosCartoes = materiais.SelectMany(m => m.Cartoes).ToList();

        var proximos7Dias = Enumerable.Range(1, 7)
            .Select(offset => hoje.AddDays(offset))
            .Select(data => new
            {
                data = data.ToString("yyyy-MM-dd"),
                quantidade = todosCartoes.Count(c => c.ProximaRevisaoEm >= data && c.ProximaRevisaoEm < data.AddDays(1))
            })
            .ToList();

        var tentativas = await _db.TentativasQuiz
            .Where(t => t.UsuarioId == usuarioId)
            .ToListAsync();

        var dominioPorDisciplina = disciplinas.Select(d =>
        {
            var mats = materiais.Where(m => m.DisciplinaId == d.Id).ToList();
            var idsMats = mats.Select(m => m.Id).ToHashSet();
            var cartoesDisc = mats.SelectMany(m => m.Cartoes).ToList();
            var dominados = cartoesDisc.Count(c => c.Status == "dominado");
            var emRevisao = cartoesDisc.Count - dominados;

            var tentDisc = tentativas.Where(t => idsMats.Contains(t.MaterialId)).ToList();
            int? mediaQuizPct = tentDisc.Count == 0
                ? null
                : (int)Math.Round(tentDisc.Average(t => (double)t.Acertos / Math.Max(1, t.TotalQuestoes) * 100));

            return new
            {
                disciplinaId = d.Id,
                nome = d.Nome,
                corHex = d.CorHex,
                dominados,
                emRevisao,
                total = cartoesDisc.Count,
                mediaQuizPct
            };
        }).ToList();

        var mapaDisc = disciplinas.ToDictionary(d => d.Id);

        var materiaisDificuldade = materiais
            .Select(m =>
            {
                var revsMat = registros.Where(r => r.Cartao != null && r.Cartao.MaterialId == m.Id && r.Acertou.HasValue).ToList();
                var tentsMat = tentativas.Where(t => t.MaterialId == m.Id).ToList();

                double? taxaAcerto = null;
                if (revsMat.Count > 0)
                    taxaAcerto = revsMat.Average(r => r.Acertou == true ? 100.0 : 0.0);
                else if (tentsMat.Count > 0)
                    taxaAcerto = tentsMat.Average(t => (double)t.Acertos / Math.Max(1, t.TotalQuestoes) * 100.0);

                return new
                {
                    materialId = m.Id,
                    titulo = m.Titulo,
                    disciplinaNome = mapaDisc.TryGetValue(m.DisciplinaId, out var disc) ? disc.Nome : "",
                    disciplinaCor = disc?.CorHex ?? "#4A7C68",
                    taxaAcertoPct = taxaAcerto.HasValue ? (int)Math.Round(taxaAcerto.Value) : (int?)null,
                    errosRecentes = revsMat.Count(r => r.Acertou == false)
                };
            })
            .Where(x => x.taxaAcertoPct.HasValue)
            .OrderBy(x => x.taxaAcertoPct)
            .ThenByDescending(x => x.errosRecentes)
            .Take(5)
            .ToList();

        return Ok(new
        {
            metaDiariaCartoes = usuario.MetaDiariaCartoes,
            totalRevisadoPeriodo = registros.Count,
            diasHistorico,
            proximos7Dias,
            dominioPorDisciplina,
            materiaisDificuldade
        });
    }

    private int ObterUsuarioId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(claim, out var id)
            ? id
            : throw new UnauthorizedAccessException("Usuário não identificado no token.");
    }
}

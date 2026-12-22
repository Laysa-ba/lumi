using System.Security.Claims;
using backend.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _db;

    public DashboardController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Obter()
    {
        var usuarioId = ObterUsuarioId();
        var hoje = DateTime.UtcNow.Date;
        var fimHoje = hoje.AddDays(1);

        var usuario = await _db.Usuarios.FindAsync(usuarioId);
        if (usuario is null) return NotFound();

        var disciplinas = await _db.Disciplinas
            .Where(d => d.UsuarioId == usuarioId)
            .ToListAsync();

        var materiais = await _db.Materiais
            .Where(m => m.UsuarioId == usuarioId)
            .Select(m => new
            {
                m.Id,
                m.DisciplinaId,
                m.Titulo,
                m.TipoOrigem,
                m.Status,
                m.Favorito,
                m.CriadoEm,
                TotalCartoes = m.Cartoes.Count,
                Pendentes = m.Cartoes.Count(c => c.ProximaRevisaoEm < fimHoje)
            })
            .ToListAsync();

        var cartoesPendentes = materiais.Sum(m => m.Pendentes);
        var tempoEstimadoMin = cartoesPendentes == 0
            ? 0
            : (int)Math.Ceiling(cartoesPendentes * 0.35);

        var datasRevisoes = await _db.RegistrosRevisao
            .Where(r => r.UsuarioId == usuarioId)
            .Select(r => r.RevisadoEm)
            .ToListAsync();

        var revisadosHoje = datasRevisoes.Count(d => d >= hoje && d < fimHoje);

        var diasDistintos = datasRevisoes
            .Select(d => d.Date)
            .Distinct()
            .ToHashSet();

        var sequenciaDias = 0;
        var cursorDia = diasDistintos.Contains(hoje) ? hoje : hoje.AddDays(-1);
        while (diasDistintos.Contains(cursorDia))
        {
            sequenciaDias++;
            cursorDia = cursorDia.AddDays(-1);
        }

        var tentativas = await _db.TentativasQuiz
            .Where(t => t.UsuarioId == usuarioId)
            .OrderByDescending(t => t.RealizadoEm)
            .Take(20)
            .ToListAsync();

        var mediaAcertosQuiz = tentativas.Count == 0
            ? 0
            : (int)Math.Round(tentativas.Average(t => (double)t.Acertos / Math.Max(1, t.TotalQuestoes) * 100));

        var mapaDisc = disciplinas.ToDictionary(d => d.Id);

        var revisoesPorDisciplina = disciplinas
            .Select(d => new
            {
                disciplinaId = d.Id,
                nome = d.Nome,
                corHex = d.CorHex,
                pendentes = materiais.Where(m => m.DisciplinaId == d.Id).Sum(m => m.Pendentes)
            })
            .Where(x => x.pendentes > 0)
            .OrderByDescending(x => x.pendentes)
            .ToList();

        var materiaisRecentes = materiais
            .OrderByDescending(m => m.CriadoEm)
            .ThenByDescending(m => m.Id)
            .Take(5)
            .Select(m => new
            {
                m.Id,
                m.Titulo,
                m.DisciplinaId,
                disciplinaNome = mapaDisc.TryGetValue(m.DisciplinaId, out var disc) ? disc.Nome : "",
                disciplinaCor = disc?.CorHex ?? "#4A7C68",
                m.TipoOrigem,
                m.Status,
                m.Favorito,
                m.CriadoEm,
                m.TotalCartoes
            })
            .ToList();

        return Ok(new
        {
            cartoesPendentes,
            tempoEstimadoMin,
            revisadosHoje,
            metaDiariaCartoes = usuario.MetaDiariaCartoes,
            sequenciaDias,
            mediaAcertosQuiz,
            revisoesPorDisciplina,
            materiaisRecentes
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

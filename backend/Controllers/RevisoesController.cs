using System.Security.Claims;
using System.Text.Json;
using backend.Data;
using backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class RevisoesController : ControllerBase
{
    private readonly AppDbContext _db;

    public RevisoesController(AppDbContext db)
    {
        _db = db;
    }

    public record ResponderRevisaoRequest(int IndiceEscolhido, int? Qualidade);

    [HttpGet("pendentes")]
    public async Task<IActionResult> Pendentes([FromQuery] int? disciplinaId, [FromQuery] int? materialId)
    {
        var usuarioId = ObterUsuarioId();
        var fimHoje = DateTime.UtcNow.Date.AddDays(1);

        var query = _db.Cartoes
            .Include(c => c.Material)
                .ThenInclude(m => m!.Disciplina)
            .Where(c => c.Material!.UsuarioId == usuarioId && c.ProximaRevisaoEm < fimHoje);

        if (disciplinaId.HasValue)
            query = query.Where(c => c.Material!.DisciplinaId == disciplinaId.Value);

        if (materialId.HasValue)
            query = query.Where(c => c.MaterialId == materialId.Value);

        var cartoes = await query
            .OrderBy(c => c.ProximaRevisaoEm)
            .ThenBy(c => c.Id)
            .ToListAsync();

        var resultado = cartoes.Select(c => new
        {
            c.Id,
            c.MaterialId,
            materialTitulo = c.Material?.Titulo ?? "",
            disciplinaId = c.Material?.DisciplinaId ?? 0,
            disciplinaNome = c.Material?.Disciplina?.Nome ?? "",
            disciplinaCor = c.Material?.Disciplina?.CorHex ?? "#4A7C68",
            c.Enunciado,
            alternativas = LerAlternativas(c.AlternativasJson),
            c.IndiceCorreto,
            c.Explicacao,
            c.Status,
            c.Repeticoes,
            c.IntervaloDias
        }).ToList();

        return Ok(resultado);
    }

    [HttpPost("{cartaoId:int}/responder")]
    public async Task<IActionResult> Responder(int cartaoId, [FromBody] ResponderRevisaoRequest req)
    {
        var usuarioId = ObterUsuarioId();
        if (req.IndiceEscolhido < 0 || req.IndiceEscolhido > 3)
            return BadRequest("Alternativa inválida.");

        var cartao = await _db.Cartoes
            .Include(c => c.Material)
            .FirstOrDefaultAsync(c => c.Id == cartaoId && c.Material!.UsuarioId == usuarioId);

        if (cartao is null) return NotFound();

        var agora = DateTime.UtcNow;
        var hoje = agora.Date;
        var acertou = req.IndiceEscolhido == cartao.IndiceCorreto;

        // 1 = Não lembrei, 2 = Difícil, 3 = Bom, 4 = Fácil
        var qualidade = req.Qualidade.HasValue && req.Qualidade.Value is >= 1 and <= 4
            ? req.Qualidade.Value
            : (acertou ? 3 : 1);

        if (!acertou)
            qualidade = 1;

        AplicarSM2(cartao, qualidade, agora, hoje);

        _db.RegistrosRevisao.Add(new RegistroRevisao
        {
            UsuarioId = usuarioId,
            CartaoId = cartao.Id,
            Qualidade = qualidade,
            Acertou = acertou,
            RevisadoEm = agora
        });

        await _db.SaveChangesAsync();

        return Ok(new
        {
            cartaoId = cartao.Id,
            acertou,
            cartao.IndiceCorreto,
            cartao.Explicacao,
            qualidadeUsada = qualidade,
            novoStatus = cartao.Status,
            novoIntervaloDias = cartao.IntervaloDias,
            proximaRevisaoEm = cartao.ProximaRevisaoEm
        });
    }

    private static void AplicarSM2(Cartao cartao, int qualidade, DateTime agora, DateTime hoje)
    {
        if (qualidade == 1)
        {
            cartao.Repeticoes = 0;
            cartao.IntervaloDias = 0;
            cartao.FatorFacilidade = Math.Max(1.3, cartao.FatorFacilidade - 0.20);
            cartao.Status = "aprendizagem";
            cartao.ProximaRevisaoEm = agora.AddMinutes(10);
            return;
        }

        if (qualidade == 2)
        {
            cartao.IntervaloDias = cartao.IntervaloDias == 0
                ? 1
                : Math.Max(1, (int)Math.Round(cartao.IntervaloDias * 1.2));
            cartao.Repeticoes = Math.Max(1, cartao.Repeticoes);
            cartao.FatorFacilidade = Math.Max(1.3, cartao.FatorFacilidade - 0.15);
            cartao.Status = "aprendizagem";
            cartao.ProximaRevisaoEm = hoje.AddDays(cartao.IntervaloDias);
            return;
        }

        if (qualidade == 3)
        {
            cartao.Repeticoes += 1;
            cartao.IntervaloDias = cartao.Repeticoes switch
            {
                1 => 1,
                2 => 4,
                _ => Math.Max(1, (int)Math.Round(Math.Max(1, cartao.IntervaloDias) * cartao.FatorFacilidade))
            };
            cartao.Status = (cartao.Repeticoes >= 3 || cartao.IntervaloDias >= 7) ? "dominado" : "aprendizagem";
            cartao.ProximaRevisaoEm = hoje.AddDays(cartao.IntervaloDias);
            return;
        }

        // qualidade == 4 (Fácil)
        cartao.Repeticoes += 1;
        cartao.FatorFacilidade = Math.Min(3.2, cartao.FatorFacilidade + 0.15);
        cartao.IntervaloDias = cartao.Repeticoes switch
        {
            1 => 4,
            2 => 7,
            _ => Math.Max(1, (int)Math.Round(Math.Max(1, cartao.IntervaloDias) * cartao.FatorFacilidade * 1.3))
        };
        cartao.Status = (cartao.Repeticoes >= 2 || cartao.IntervaloDias >= 7) ? "dominado" : "aprendizagem";
        cartao.ProximaRevisaoEm = hoje.AddDays(cartao.IntervaloDias);
    }

    private int ObterUsuarioId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(claim, out var id)
            ? id
            : throw new UnauthorizedAccessException("Usuário não identificado no token.");
    }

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

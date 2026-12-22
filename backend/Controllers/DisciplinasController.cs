using System.Security.Claims;
using backend.Data;
using backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class DisciplinasController : ControllerBase
{
    private readonly AppDbContext _db;

    public DisciplinasController(AppDbContext db)
    {
        _db = db;
    }

    public record DisciplinaRequest(string Nome, string? CorHex);

    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] string? busca)
    {
        var usuarioId = ObterUsuarioId();
        var fimHoje = DateTime.UtcNow.Date.AddDays(1);

        var disciplinas = await _db.Disciplinas
            .Where(d => d.UsuarioId == usuarioId)
            .OrderBy(d => d.CriadoEm)
            .ToListAsync();

        var materiais = await _db.Materiais
            .Where(m => m.UsuarioId == usuarioId)
            .Select(m => new
            {
                m.DisciplinaId,
                m.Titulo,
                TotalCartoes = m.Cartoes.Count,
                Pendentes = m.Cartoes.Count(c => c.ProximaRevisaoEm < fimHoje)
            })
            .ToListAsync();

        var termo = (busca ?? string.Empty).Trim().ToLowerInvariant();

        var resultado = disciplinas
            .Select(d =>
            {
                var mats = materiais.Where(m => m.DisciplinaId == d.Id).ToList();
                return new
                {
                    d.Id,
                    d.Nome,
                    d.CorHex,
                    d.CriadoEm,
                    totalMateriais = mats.Count,
                    totalCartoes = mats.Sum(m => m.TotalCartoes),
                    pendentes = mats.Sum(m => m.Pendentes),
                    titulosMateriais = mats.Select(m => m.Titulo).ToList()
                };
            })
            .Where(x => string.IsNullOrEmpty(termo)
                || x.Nome.ToLowerInvariant().Contains(termo)
                || x.titulosMateriais.Any(t => t.ToLowerInvariant().Contains(termo)))
            .Select(x => new
            {
                x.Id,
                x.Nome,
                x.CorHex,
                x.CriadoEm,
                x.totalMateriais,
                x.totalCartoes,
                x.pendentes
            })
            .ToList();

        return Ok(resultado);
    }

    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] DisciplinaRequest req)
    {
        var usuarioId = ObterUsuarioId();
        var nome = (req.Nome ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(nome))
            return BadRequest("Informe o nome da disciplina.");

        var jaExiste = await _db.Disciplinas
            .Where(d => d.UsuarioId == usuarioId)
            .ToListAsync();

        if (jaExiste.Any(d => string.Equals(d.Nome, nome, StringComparison.OrdinalIgnoreCase)))
            return Conflict("Você já possui uma disciplina com esse nome.");

        var disciplina = new Disciplina
        {
            UsuarioId = usuarioId,
            Nome = nome,
            CorHex = string.IsNullOrWhiteSpace(req.CorHex) ? "#4A7C68" : req.CorHex.Trim(),
            CriadoEm = DateTime.UtcNow
        };

        _db.Disciplinas.Add(disciplina);
        await _db.SaveChangesAsync();

        return Created("", new
        {
            disciplina.Id,
            disciplina.Nome,
            disciplina.CorHex,
            disciplina.CriadoEm,
            totalMateriais = 0,
            totalCartoes = 0,
            pendentes = 0
        });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Atualizar(int id, [FromBody] DisciplinaRequest req)
    {
        var usuarioId = ObterUsuarioId();
        var disciplina = await _db.Disciplinas
            .FirstOrDefaultAsync(d => d.Id == id && d.UsuarioId == usuarioId);

        if (disciplina is null) return NotFound();

        var nome = (req.Nome ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(nome))
            return BadRequest("Informe o nome da disciplina.");

        disciplina.Nome = nome;
        if (!string.IsNullOrWhiteSpace(req.CorHex))
            disciplina.CorHex = req.CorHex.Trim();

        await _db.SaveChangesAsync();
        return Ok(disciplina);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Excluir(int id)
    {
        var usuarioId = ObterUsuarioId();
        var disciplina = await _db.Disciplinas
            .FirstOrDefaultAsync(d => d.Id == id && d.UsuarioId == usuarioId);

        if (disciplina is null) return NotFound();

        _db.Disciplinas.Remove(disciplina);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private int ObterUsuarioId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(claim, out var id)
            ? id
            : throw new UnauthorizedAccessException("Usuário não identificado no token.");
    }
}

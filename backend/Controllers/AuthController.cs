using System.Security.Claims;
using backend.Data;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly TokenService _tokenService;
    private readonly PasswordHasher<Usuario> _hasher = new();

    public AuthController(AppDbContext db, TokenService tokenService)
    {
        _db = db;
        _tokenService = tokenService;
    }

    public record RegisterRequest(string Nome, string Email, string Senha);
    public record LoginRequest(string Email, string Senha);
    public record UpdatePerfilRequest(string Nome, string? Email, int MetaDiariaCartoes, string Tema);

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        var nome = (req.Nome ?? string.Empty).Trim();
        var email = (req.Email ?? string.Empty).Trim().ToLowerInvariant();
        var senha = req.Senha ?? string.Empty;

        if (string.IsNullOrWhiteSpace(nome))
            return BadRequest("Informe seu nome.");

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || !email.Contains('.'))
            return BadRequest("Informe um e-mail válido.");

        if (senha.Length < 6)
            return BadRequest("A senha precisa ter pelo menos 6 caracteres.");

        if (await _db.Usuarios.AnyAsync(u => u.Email == email))
            return Conflict("Já existe uma conta cadastrada com esse e-mail.");

        var usuario = new Usuario
        {
            Nome = nome,
            Email = email,
            MetaDiariaCartoes = 20,
            Tema = "claro",
            CriadoEm = DateTime.UtcNow
        };
        usuario.SenhaHash = _hasher.HashPassword(usuario, senha);

        _db.Usuarios.Add(usuario);
        await _db.SaveChangesAsync();

        var token = _tokenService.GerarToken(usuario);
        return Created("", new { token, usuario = ParaDto(usuario) });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        var email = (req.Email ?? string.Empty).Trim().ToLowerInvariant();
        var senha = req.Senha ?? string.Empty;

        var usuario = await _db.Usuarios.FirstOrDefaultAsync(u => u.Email == email);
        if (usuario is null)
            return Unauthorized("E-mail ou senha inválidos.");

        var verificacao = _hasher.VerifyHashedPassword(usuario, usuario.SenhaHash, senha);
        if (verificacao == PasswordVerificationResult.Failed)
            return Unauthorized("E-mail ou senha inválidos.");

        if (verificacao == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.SenhaHash = _hasher.HashPassword(usuario, senha);
            await _db.SaveChangesAsync();
        }

        var token = _tokenService.GerarToken(usuario);
        return Ok(new { token, usuario = ParaDto(usuario) });
    }

    [HttpPost("demo")]
    public async Task<IActionResult> Demo()
    {
        var marina = await _db.Usuarios.FirstOrDefaultAsync(u => u.Email == "marina@exemplo.com");
        if (marina is null)
            return NotFound("Conta de demonstração não encontrada.");

        var token = _tokenService.GerarToken(marina);
        return Ok(new { token, usuario = ParaDto(marina) });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var usuario = await _db.Usuarios.FindAsync(ObterUsuarioId());
        if (usuario is null) return NotFound();
        return Ok(ParaDto(usuario));
    }

    [Authorize]
    [HttpPut("me")]
    public async Task<IActionResult> AtualizarPerfil([FromBody] UpdatePerfilRequest req)
    {
        var usuarioId = ObterUsuarioId();
        var usuario = await _db.Usuarios.FindAsync(usuarioId);
        if (usuario is null) return NotFound();

        var nome = (req.Nome ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(nome))
            return BadRequest("O nome não pode ficar vazio.");

        if (!string.IsNullOrWhiteSpace(req.Email))
        {
            var novoEmail = req.Email.Trim().ToLowerInvariant();
            if (!novoEmail.Contains('@') || !novoEmail.Contains('.'))
                return BadRequest("Informe um e-mail válido.");

            if (novoEmail != usuario.Email && await _db.Usuarios.AnyAsync(u => u.Email == novoEmail))
                return Conflict("Esse e-mail já está em uso por outra conta.");

            usuario.Email = novoEmail;
        }

        if (req.MetaDiariaCartoes < 1 || req.MetaDiariaCartoes > 500)
            return BadRequest("A meta diária deve estar entre 1 e 500 cartões.");

        var tema = (req.Tema ?? "claro").Trim().ToLowerInvariant();
        if (tema != "claro" && tema != "escuro")
            return BadRequest("Tema inválido. Use 'claro' ou 'escuro'.");

        usuario.Nome = nome;
        usuario.MetaDiariaCartoes = req.MetaDiariaCartoes;
        usuario.Tema = tema;

        await _db.SaveChangesAsync();
        return Ok(ParaDto(usuario));
    }

    private int ObterUsuarioId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(claim, out var id)
            ? id
            : throw new UnauthorizedAccessException("Usuário não identificado no token.");
    }

    private static object ParaDto(Usuario u) => new
    {
        u.Id,
        u.Nome,
        u.Email,
        u.MetaDiariaCartoes,
        u.Tema
    };
}

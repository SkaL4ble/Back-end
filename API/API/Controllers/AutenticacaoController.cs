using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using API.Applications.Services.ValidacaoService;
using API.Applications.Services.ValidacaoServices;
using API.DTOs.AutenticacaoDto;
using API.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AutenticacaoController : ControllerBase
{
    private readonly AutenticacaoService _service;
    private readonly AutenticacaoGitHubService _serviceGit;

    public AutenticacaoController(
        AutenticacaoService service, AutenticacaoGitHubService serviceGit)
    {
        _service = service;
        _serviceGit = serviceGit;
    }

    [HttpPost("login")]
    public async Task<ActionResult<TokenDto>> Login(LoginDto loginDto)
    {
        try
        {
            return Ok(await _service.Login(loginDto));
        }
        catch (DomainException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("github")]
    public async Task<ActionResult<TokenDto>> LoginWithGitHub(
    [FromBody] GitHubLoginDto request)
    {
        try
        {
            var email = await _serviceGit.ObterEmailVerificadoAsync(request.Code);

            return Ok(await _service.LoginGitHubAsync(email));
        }
        catch (DomainException ex)
        {
            return BadRequest(ex.Message);
        }
    }
    

    [HttpPost("solicitar-redefinicao")]
    public async Task<IActionResult> SolicitarRedefinicaoSenha(SolicitarRedefinicaoSenhaDto dto)
    {
        await _service.SolicitarRedefinicaoSenhaAsync(dto);
        return Ok("Se o e-mail estiver cadastrado, enviaremos as instruções.");
    }

    [HttpPost("redefinir-senha")]
    public async Task<IActionResult> RedefinirSenha(RedefinirSenhaDto dto)
    {
        bool resultado = await _service.RedefinirSenhaAsync(dto);
        return resultado ? Ok("Senha definida com sucesso.") : BadRequest("Token inválido ou expirado.");
    }
}
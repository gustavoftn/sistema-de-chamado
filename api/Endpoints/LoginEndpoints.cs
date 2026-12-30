using System.Security.Claims;
using HelpDesk.Api.Dados;
using HelpDesk.Api.Dominio;
using HelpDesk.Api.Servicos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Api.Endpoints;

public static class LoginEndpoints
{
    public static void MapLogin(this RouteGroupBuilder api)
    {
        api.MapPost("/login", async (LoginPedido pedido, BancoContexto banco, IPasswordHasher<Usuario> hasher, Tokens tokens) =>
        {
            var email = pedido.Email.Trim().ToLowerInvariant();
            var usuario = await banco.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email);

            // A mesma resposta para e-mail e senha errados, para não revelar quem tem conta.
            if (usuario is null || hasher.VerifyHashedPassword(usuario, usuario.SenhaHash, pedido.Senha) == PasswordVerificationResult.Failed)
                return Results.Problem("E-mail ou senha incorretos.", statusCode: 401, title: "Não foi possível entrar");

            return Results.Ok(new LoginResposta(tokens.Criar(usuario),
                new UsuarioResposta(usuario.Id, usuario.Nome, usuario.Perfil)));
        }).AllowAnonymous().RequireRateLimiting("login");
    }

    public static int Id(this ClaimsPrincipal pessoa) => int.Parse(pessoa.FindFirstValue("sub")!);
}

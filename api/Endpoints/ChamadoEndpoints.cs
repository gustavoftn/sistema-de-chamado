using System.Linq.Expressions;
using System.Security.Claims;
using HelpDesk.Api.Dados;
using HelpDesk.Api.Dominio;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Api.Endpoints;

public static class ChamadoEndpoints
{
    private const int TamanhoPagina = 20;

    public static void MapChamados(this RouteGroupBuilder api)
    {
        var chamados = api.MapGroup("/chamados");

        chamados.MapGet("/", async (ClaimsPrincipal eu, BancoContexto banco, TimeProvider relogio,
            Status? status, Prioridade? prioridade, Nivel? nivel, string? busca, int pagina = 1) =>
        {
            var consulta = Visiveis(banco, eu).AsNoTracking();
            if (status is not null) consulta = consulta.Where(c => c.Status == status);
            if (prioridade is not null) consulta = consulta.Where(c => c.Prioridade == prioridade);
            if (nivel is not null) consulta = consulta.Where(c => c.Nivel == nivel);
            if (!string.IsNullOrWhiteSpace(busca))
            {
                var termo = busca.Trim().ToLower();
                consulta = consulta.Where(c => c.Titulo.ToLower().Contains(termo));
            }

            pagina = Math.Clamp(pagina, 1, 100_000);
            var total = await consulta.CountAsync();
            var itens = await consulta
                .OrderBy(c => c.Status == Status.Resolvido).ThenBy(c => c.Prazo).ThenBy(c => c.Id)
                .Skip((pagina - 1) * TamanhoPagina).Take(TamanhoPagina)
                .Select(ParaResumo(Agora(relogio))).ToListAsync();
            return new Pagina(itens, total, pagina, TamanhoPagina);
        });

        chamados.MapPost("/", async (NovoChamado novo, ClaimsPrincipal eu, BancoContexto banco, TimeProvider relogio) =>
        {
            var chamado = new Chamado(novo.Titulo, novo.Descricao, novo.Categoria!.Value, novo.Prioridade!.Value, eu.Id(), Agora(relogio));
            banco.Chamados.Add(chamado);
            await banco.SaveChangesAsync();
            return Results.Created($"/api/chamados/{chamado.Id}", await Detalhar(chamado.Id, eu, banco, relogio));
        });

        chamados.MapGet("/{id:int}", async (int id, ClaimsPrincipal eu, BancoContexto banco, TimeProvider relogio) =>
            await Detalhar(id, eu, banco, relogio) is { } detalhe ? Results.Ok(detalhe) : NaoEncontrado());

        chamados.MapPost("/{id:int}/comentar", (int id, TextoPedido p, ClaimsPrincipal eu, BancoContexto banco, TimeProvider relogio) =>
            Alterar(id, eu, banco, relogio, (c, agora) => c.Comentar(eu.Id(), p.Texto, agora)));

        chamados.MapPost("/{id:int}/reabrir", (int id, TextoPedido p, ClaimsPrincipal eu, BancoContexto banco, TimeProvider relogio) =>
            Alterar(id, eu, banco, relogio, (c, agora) => c.Reabrir(eu.Id(), p.Texto, agora)));

        var tecnico = chamados.MapGroup("/{id:int}").RequireAuthorization("Tecnico");

        tecnico.MapPost("/assumir", (int id, ClaimsPrincipal eu, BancoContexto banco, TimeProvider relogio) =>
            Alterar(id, eu, banco, relogio, (c, agora) => c.Assumir(eu.Id(), agora)));

        tecnico.MapPost("/escalar", (int id, TextoPedido p, ClaimsPrincipal eu, BancoContexto banco, TimeProvider relogio) =>
            Alterar(id, eu, banco, relogio, (c, agora) => c.Escalar(eu.Id(), p.Texto, agora)));

        tecnico.MapPost("/resolver", (int id, TextoPedido p, ClaimsPrincipal eu, BancoContexto banco, TimeProvider relogio) =>
            Alterar(id, eu, banco, relogio, (c, agora) => c.Resolver(eu.Id(), p.Texto, agora)));
    }

    /// <summary>Quem é usuário comum só enxerga o que abriu. Toda consulta de chamado passa por aqui.</summary>
    private static IQueryable<Chamado> Visiveis(BancoContexto banco, ClaimsPrincipal eu)
    {
        if (eu.IsInRole(nameof(Perfil.Tecnico)) || eu.IsInRole(nameof(Perfil.Gestor))) return banco.Chamados;
        var meuId = eu.Id();
        return banco.Chamados.Where(c => c.SolicitanteId == meuId);
    }

    private static async Task<IResult> Alterar(int id, ClaimsPrincipal eu, BancoContexto banco, TimeProvider relogio, Action<Chamado, DateTime> acao)
    {
        var chamado = await Visiveis(banco, eu).FirstOrDefaultAsync(c => c.Id == id);
        if (chamado is null) return NaoEncontrado();

        acao(chamado, Agora(relogio));
        await banco.SaveChangesAsync();
        return Results.Ok(await Detalhar(id, eu, banco, relogio));
    }

    private static async Task<ChamadoDetalhe?> Detalhar(int id, ClaimsPrincipal eu, BancoContexto banco, TimeProvider relogio)
    {
        var consulta = Visiveis(banco, eu).AsNoTracking().Where(c => c.Id == id);
        var resumo = await consulta.Select(ParaResumo(Agora(relogio))).FirstOrDefaultAsync();
        if (resumo is null) return null;

        var resto = await consulta.Select(c => new { c.Descricao, c.SolicitanteId, c.TecnicoId }).FirstAsync();
        var eventos = await consulta.SelectMany(c => c.Eventos).OrderBy(e => e.Id)
            .Select(e => new EventoResposta(e.Id, e.Tipo, e.Autor!.Nome, e.Texto, e.Em)).ToListAsync();
        return new ChamadoDetalhe(resumo, resto.Descricao, resto.SolicitanteId, resto.TecnicoId, eventos);
    }

    private static Expression<Func<Chamado, ChamadoResumo>> ParaResumo(DateTime agora) => c => new ChamadoResumo(
        c.Id, c.Titulo, c.Categoria, c.Prioridade, c.Nivel, c.Status, c.Solicitante!.Nome,
        c.Tecnico == null ? null : c.Tecnico.Nome, c.AbertoEm, c.Prazo, c.ResolvidoEm, c.EstaAtrasado(agora));

    private static DateTime Agora(TimeProvider relogio) => relogio.GetUtcNow().UtcDateTime;

    private static IResult NaoEncontrado() => Results.Problem("Chamado não encontrado.", statusCode: 404, title: "Não encontrado");
}

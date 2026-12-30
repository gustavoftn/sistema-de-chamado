using HelpDesk.Api.Dados;
using HelpDesk.Api.Dominio;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Api.Endpoints;

public static class RelatorioEndpoints
{
    public static void MapRelatorio(this RouteGroupBuilder api)
    {
        api.MapGet("/relatorio", async (BancoContexto banco, TimeProvider relogio) =>
        {
            var agora = relogio.GetUtcNow().UtcDateTime;
            var todos = await banco.Chamados.AsNoTracking().Include(c => c.Tecnico).ToListAsync();
            var resolvidos = todos.Where(c => c.Status == Status.Resolvido).ToList();

            return new Relatorio(
                Abertos: todos.Count(c => c.Status == Status.Aberto),
                EmAtendimento: todos.Count(c => c.Status == Status.EmAtendimento),
                Resolvidos: resolvidos.Count,
                PendentesAtrasados: todos.Count(c => c.Status != Status.Resolvido && c.EstaAtrasado(agora)),
                PercentualNoPrazo: resolvidos.Count == 0 ? null
                    : Math.Round(100.0 * resolvidos.Count(c => !c.EstaAtrasado(agora)) / resolvidos.Count, 1),
                Categorias: todos.GroupBy(c => c.Categoria)
                    .Select(g => new PorCategoria(g.Key, g.Count()))
                    .OrderByDescending(x => x.Total).ToList(),
                Tecnicos: todos.Where(c => c.Tecnico is not null).GroupBy(c => c.TecnicoId)
                    .Select(g =>
                    {
                        var feitos = g.Where(c => c.ResolvidoEm is not null).ToList();
                        return new PorTecnico(g.First().Tecnico!.Nome, g.Count(c => c.Status == Status.EmAtendimento), feitos.Count,
                            feitos.Count == 0 ? null : Math.Round(feitos.Average(c => (c.ResolvidoEm!.Value - c.AbertoEm).TotalHours), 1));
                    })
                    .OrderBy(x => x.Tecnico).ToList());
        }).RequireAuthorization("Gestor");
    }
}

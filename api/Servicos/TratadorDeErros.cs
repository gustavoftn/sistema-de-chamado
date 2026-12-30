using HelpDesk.Api.Dominio;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Api.Servicos;

/// <summary>Transforma regra quebrada e disputa entre técnicos em resposta 409, com mensagem para a tela.</summary>
public class TratadorDeErros(IProblemDetailsService problemas) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception erro, CancellationToken cancelar)
    {
        var mensagem = erro switch
        {
            RegraDeNegocioException => erro.Message,
            DbUpdateConcurrencyException => "Outra pessoa alterou este chamado agora. Atualize a página e tente de novo.",
            _ => null,
        };
        if (mensagem is null) return false;

        http.Response.StatusCode = StatusCodes.Status409Conflict;
        return await problemas.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = { Status = 409, Title = "Ação não permitida agora", Detail = mensagem },
        });
    }
}

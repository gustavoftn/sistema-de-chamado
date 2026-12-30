using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using HelpDesk.Api.Dados;
using HelpDesk.Api.Dominio;
using HelpDesk.Api.Endpoints;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HelpDesk.Tests;

// O xUnit cria a classe de novo para cada teste: cada um tem a sua API e o seu banco.
public sealed class ApiTests : IDisposable
{
    private readonly ApiFabrica _api = new();
    public void Dispose() => _api.Dispose();

    private static async Task<ChamadoDetalhe> Ler(HttpResponseMessage r)
    {
        Assert.True(r.IsSuccessStatusCode, $"{(int)r.StatusCode}: {await r.Content.ReadAsStringAsync()}");
        return (await r.Content.ReadFromJsonAsync<ChamadoDetalhe>(ApiFabrica.Json))!;
    }

    private static async Task<ChamadoDetalhe> Abrir(HttpClient quem, string prioridade = "Media") =>
        await Ler(await quem.PostAsJsonAsync("/api/chamados",
            new { titulo = "Teclado com defeito", descricao = "Algumas teclas não funcionam.", categoria = "Hardware", prioridade }));

    private static Task<HttpResponseMessage> Agir(HttpClient quem, int id, string acao, string texto = "Texto do teste") =>
        quem.PostAsJsonAsync($"/api/chamados/{id}/{acao}", new { texto });

    [Fact]
    public async Task Sem_login_ou_com_token_falso_nao_entra()
    {
        var http = _api.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/chamados")).StatusCode);
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "a.b.c");
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/chamados")).StatusCode);
    }

    [Fact]
    public async Task Senha_errada_e_email_inexistente_dao_a_mesma_resposta()
    {
        var http = _api.CreateClient();
        var senha = await http.PostAsJsonAsync("/api/login", new { email = "ana@demo.test", senha = "errada" });
        var email = await http.PostAsJsonAsync("/api/login", new { email = "ninguem@demo.test", senha = "errada" });
        Assert.Equal(HttpStatusCode.Unauthorized, senha.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, email.StatusCode);
    }

    [Fact]
    public async Task Muitas_tentativas_de_login_sao_barradas()
    {
        using var api = new ApiFabrica { TentativasDeLogin = 2 };
        var http = api.CreateClient();
        var codigos = new List<HttpStatusCode>();
        for (var i = 0; i < 3; i++)
            codigos.Add((await http.PostAsJsonAsync("/api/login", new { email = "ana@demo.test", senha = "errada" })).StatusCode);
        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], codigos);
    }

    [Fact]
    public async Task Fluxo_completo_fica_registrado_no_historico()
    {
        var (ana, carla, diego) = (await _api.Entrar("ana"), await _api.Entrar("carla"), await _api.Entrar("diego"));
        var id = (await Abrir(ana)).Resumo.Id;

        await Ler(await carla.PostAsync($"/api/chamados/{id}/assumir", null));
        await Ler(await Agir(ana, id, "comentar", "É urgente."));
        var escalado = await Ler(await Agir(carla, id, "escalar", "Precisa de peça."));
        Assert.Equal((Nivel.N2, Status.Aberto), (escalado.Resumo.Nivel, escalado.Resumo.Status));

        await Ler(await diego.PostAsync($"/api/chamados/{id}/assumir", null));
        await Ler(await Agir(diego, id, "resolver", "Teclado trocado."));
        var final = await Ler(await Agir(ana, id, "reabrir", "Falhou de novo."));

        Assert.Equal(Status.Aberto, final.Resumo.Status);
        Assert.Equal(
            [TipoEvento.Abertura, TipoEvento.Assumido, TipoEvento.Comentario, TipoEvento.Escalado, TipoEvento.Assumido, TipoEvento.Resolvido, TipoEvento.Reaberto],
            final.Eventos.Select(e => e.Tipo));
        Assert.Equal("Diego Reis", final.Eventos[5].Autor);
    }

    [Fact]
    public async Task Usuario_nao_ve_nem_altera_chamado_de_outra_pessoa()
    {
        var (ana, bruno) = (await _api.Entrar("ana"), await _api.Entrar("bruno"));
        var id = (await Abrir(ana)).Resumo.Id;

        Assert.Equal(HttpStatusCode.NotFound, (await bruno.GetAsync($"/api/chamados/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Agir(bruno, id, "comentar")).StatusCode);
        var lista = await bruno.GetFromJsonAsync<Pagina>("/api/chamados", ApiFabrica.Json);
        Assert.NotEmpty(lista!.Itens);
        Assert.All(lista.Itens, c => Assert.Equal("Bruno Lima", c.Solicitante));
    }

    [Fact]
    public async Task Cada_perfil_so_faz_o_que_pode()
    {
        var (ana, carla, elisa) = (await _api.Entrar("ana"), await _api.Entrar("carla"), await _api.Entrar("elisa"));
        var id = (await Abrir(ana)).Resumo.Id;

        Assert.Equal(HttpStatusCode.Forbidden, (await ana.PostAsync($"/api/chamados/{id}/assumir", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Agir(elisa, id, "resolver")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ana.GetAsync("/api/relatorio")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await carla.GetAsync("/api/relatorio")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await elisa.GetAsync("/api/relatorio")).StatusCode);
    }

    [Fact]
    public async Task Segundo_tecnico_recebe_409()
    {
        var (ana, carla, diego) = (await _api.Entrar("ana"), await _api.Entrar("carla"), await _api.Entrar("diego"));
        var id = (await Abrir(ana)).Resumo.Id;

        await Ler(await carla.PostAsync($"/api/chamados/{id}/assumir", null));
        var segundo = await diego.PostAsync($"/api/chamados/{id}/assumir", null);
        Assert.Equal(HttpStatusCode.Conflict, segundo.StatusCode);
        Assert.Contains("detail", await segundo.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Banco_recusa_quem_salvou_por_ultimo_quando_os_dois_leram_juntos()
    {
        var ana = await _api.Entrar("ana");
        var id = (await Abrir(ana)).Resumo.Id;

        using var escopo1 = _api.Services.CreateScope();
        using var escopo2 = _api.Services.CreateScope();
        var banco1 = escopo1.ServiceProvider.GetRequiredService<BancoContexto>();
        var banco2 = escopo2.ServiceProvider.GetRequiredService<BancoContexto>();
        var visto1 = await banco1.Chamados.SingleAsync(c => c.Id == id);
        var visto2 = await banco2.Chamados.SingleAsync(c => c.Id == id);

        visto1.Assumir(3, DateTime.UtcNow);
        visto2.Assumir(4, DateTime.UtcNow);
        await banco1.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => banco2.SaveChangesAsync());
    }

    [Fact]
    public async Task Chamado_fica_atrasado_quando_o_prazo_passa()
    {
        var ana = await _api.Entrar("ana");
        var chamado = (await Abrir(ana, "Critica")).Resumo;
        Assert.False(chamado.Atrasado);
        Assert.Equal(TimeSpan.FromHours(4), chamado.Prazo - chamado.AbertoEm);

        _api.Relogio.Adiantar(TimeSpan.FromHours(5));
        Assert.True((await Ler(await ana.GetAsync($"/api/chamados/{chamado.Id}"))).Resumo.Atrasado);
    }

    [Theory]
    [InlineData("""{"titulo":"","descricao":"Descrição válida aqui.","categoria":"Rede","prioridade":"Alta"}""")]
    [InlineData("""{"titulo":"Título válido","descricao":"curta","categoria":"Rede","prioridade":"Alta"}""")]
    [InlineData("""{"titulo":"Título válido","descricao":"Descrição válida aqui.","prioridade":"Alta"}""")]
    [InlineData("""{"titulo":"Título válido","descricao":"Descrição válida aqui.","categoria":"Rede","prioridade":"Urgentissima"}""")]
    public async Task Chamado_invalido_recebe_400(string corpo)
    {
        var ana = await _api.Entrar("ana");
        var r = await ana.PostAsync("/api/chamados", new StringContent(corpo, System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Escalar_sem_motivo_recebe_400()
    {
        var (ana, carla) = (await _api.Entrar("ana"), await _api.Entrar("carla"));
        var id = (await Abrir(ana)).Resumo.Id;
        await Ler(await carla.PostAsync($"/api/chamados/{id}/assumir", null));
        Assert.Equal(HttpStatusCode.BadRequest, (await Agir(carla, id, "escalar", "   ")).StatusCode);
    }

    [Fact]
    public async Task Filtros_combinam()
    {
        var carla = await _api.Entrar("carla");
        var r = await carla.GetFromJsonAsync<Pagina>("/api/chamados?status=Aberto&nivel=N2&busca=internet", ApiFabrica.Json);
        Assert.Equal("Sala de reunião sem internet", Assert.Single(r!.Itens).Titulo);
        Assert.Equal(1, r.Total);
    }

    [Fact]
    public async Task Relatorio_bate_com_os_dados_de_demonstracao()
    {
        var elisa = await _api.Entrar("elisa");
        var r = (await elisa.GetFromJsonAsync<Relatorio>("/api/relatorio", ApiFabrica.Json))!;
        Assert.Equal((2, 1, 2), (r.Abertos, r.EmAtendimento, r.Resolvidos));
        Assert.Equal(1, r.PendentesAtrasados);   // a sala sem internet
        Assert.Equal(50, r.PercentualNoPrazo);   // um no prazo, um fora
        Assert.Equal(5, r.Categorias.Sum(c => c.Total));
        Assert.Equal(["Carla Dias", "Diego Reis"], r.Tecnicos.Select(t => t.Tecnico)); // uma linha por pessoa
    }

    [Fact]
    public void Producao_sem_chave_jwt_nao_sobe()
    {
        using var producao = _api.WithWebHostBuilder(b => b.UseEnvironment("Production"));
        Assert.Throws<InvalidOperationException>(() => producao.CreateClient());
    }
}

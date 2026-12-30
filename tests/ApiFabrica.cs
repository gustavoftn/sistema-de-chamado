using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using HelpDesk.Api.Endpoints;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace HelpDesk.Tests;

/// <summary>Sobe a API de verdade na memória, com um banco SQLite só do teste e um relógio que dá para adiantar.</summary>
public class ApiFabrica : WebApplicationFactory<Program>
{
    public const string Senha = "senha-so-dos-testes";
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly string _arquivo = Path.Combine(Path.GetTempPath(), $"helpdesk-{Guid.NewGuid():N}.db");
    public RelogioFalso Relogio { get; } = new();
    public int TentativasDeLogin { get; init; } = 1000;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Banco", $"Data Source={_arquivo}");
        builder.UseSetting("Demo:Senha", Senha);
        builder.UseSetting("Login:TentativasPorMinuto", TentativasDeLogin.ToString());
        builder.ConfigureTestServices(s => s.AddSingleton<TimeProvider>(Relogio));
    }

    public async Task<HttpClient> Entrar(string nome)
    {
        var http = CreateClient();
        var resposta = await http.PostAsJsonAsync("/api/login", new { email = $"{nome}@demo.test", senha = Senha });
        resposta.EnsureSuccessStatusCode();
        var login = await resposta.Content.ReadFromJsonAsync<LoginResposta>(Json);
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return http;
    }

    protected override void Dispose(bool descartando)
    {
        base.Dispose(descartando);
        SqliteConnection.ClearAllPools();
        File.Delete(_arquivo);
    }
}

public class RelogioFalso : TimeProvider
{
    private TimeSpan _adiantado;
    public override DateTimeOffset GetUtcNow() => DateTimeOffset.UtcNow + _adiantado;
    public void Adiantar(TimeSpan tempo) => _adiantado += tempo;
}

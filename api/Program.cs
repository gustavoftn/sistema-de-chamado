using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using HelpDesk.Api.Dados;
using HelpDesk.Api.Dominio;
using HelpDesk.Api.Endpoints;
using HelpDesk.Api.Servicos;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var servicos = builder.Services;

servicos.AddSingleton(TimeProvider.System);
servicos.AddSingleton<Tokens>();
servicos.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
servicos.AddDbContext<BancoContexto>((sp, o) =>
    o.UseSqlite(sp.GetRequiredService<IConfiguration>().GetConnectionString("Banco")));

servicos.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
servicos.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
servicos.AddValidation();
servicos.AddProblemDetails();
servicos.AddExceptionHandler<TratadorDeErros>();

servicos.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o => o.MapInboundClaims = false);
servicos.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<Tokens>((o, tokens) => o.TokenValidationParameters = tokens.Validacao);
servicos.AddAuthorizationBuilder()
    .AddPolicy("Tecnico", p => p.RequireRole(nameof(Perfil.Tecnico)))
    .AddPolicy("Gestor", p => p.RequireRole(nameof(Perfil.Gestor)));

// Freia quem tenta adivinhar senha: poucas tentativas por minuto para cada endereço.
servicos.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = http.RequestServices.GetRequiredService<IConfiguration>().GetValue("Login:TentativasPorMinuto", 10),
            Window = TimeSpan.FromMinutes(1),
        }));
});

var app = builder.Build();

app.Services.GetRequiredService<Tokens>(); // Sem a chave de produção, a API nem sobe.

await using (var escopo = app.Services.CreateAsyncScope())
{
    var banco = escopo.ServiceProvider.GetRequiredService<BancoContexto>();
    await banco.Database.MigrateAsync();

    var senhaDemo = app.Configuration["Demo:Senha"];
    if (app.Environment.IsDevelopment() && !string.IsNullOrEmpty(senhaDemo))
        await DadosDemo.CriarAsync(banco, escopo.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>(), senhaDemo, DateTime.UtcNow);
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

var api = app.MapGroup("/api").RequireAuthorization();
api.MapLogin();
api.MapChamados();
api.MapRelatorio();

app.MapFallback("/api/{**resto}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program; // Visível para os testes de integração.

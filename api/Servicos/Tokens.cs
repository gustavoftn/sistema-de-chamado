using System.Security.Cryptography;
using System.Text;
using HelpDesk.Api.Dominio;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace HelpDesk.Api.Servicos;

/// <summary>Emite o token de acesso e define como ele é validado.</summary>
public class Tokens
{
    private const string Emissor = "helpdesk";
    private static readonly TimeSpan Duracao = TimeSpan.FromHours(8);
    private readonly SymmetricSecurityKey _chave;
    private readonly TimeProvider _relogio;

    public Tokens(IConfiguration config, IHostEnvironment ambiente, TimeProvider relogio)
    {
        _relogio = relogio;
        var texto = config["Jwt:Chave"];
        if (string.IsNullOrEmpty(texto) && ambiente.IsDevelopment())
        {
            // Em desenvolvimento, uma chave aleatória por execução: reiniciar a API encerra as sessões.
            _chave = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));
            return;
        }

        var bytes = Encoding.UTF8.GetBytes(texto ?? "");
        if (bytes.Length < 32)
            throw new InvalidOperationException("Defina Jwt__Chave com pelo menos 32 caracteres aleatórios.");
        _chave = new SymmetricSecurityKey(bytes);
    }

    public string Criar(Usuario usuario)
    {
        var agora = _relogio.GetUtcNow().UtcDateTime;
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Emissor,
            Audience = Emissor,
            IssuedAt = agora,
            NotBefore = agora,
            Expires = agora + Duracao,
            Claims = new Dictionary<string, object>
            {
                ["sub"] = usuario.Id.ToString(),
                ["perfil"] = usuario.Perfil.ToString(),
            },
            SigningCredentials = new SigningCredentials(_chave, SecurityAlgorithms.HmacSha256),
        });
    }

    public TokenValidationParameters Validacao => new()
    {
        ValidIssuer = Emissor,
        ValidAudience = Emissor,
        IssuerSigningKey = _chave,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        RoleClaimType = "perfil",
        NameClaimType = "sub",
        ClockSkew = TimeSpan.FromSeconds(30),
    };
}

using HelpDesk.Api.Dominio;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Api.Dados;

/// <summary>Cria pessoas e chamados de exemplo. Só roda em desenvolvimento e com o banco vazio.</summary>
public static class DadosDemo
{
    public static async Task CriarAsync(BancoContexto banco, IPasswordHasher<Usuario> hasher, string senha, DateTime agora)
    {
        if (await banco.Usuarios.AnyAsync()) return;

        Usuario Pessoa(string nome, string email, Perfil perfil)
        {
            var u = new Usuario { Nome = nome, Email = email, Perfil = perfil };
            u.SenhaHash = hasher.HashPassword(u, senha);
            banco.Usuarios.Add(u);
            return u;
        }

        var ana = Pessoa("Ana Souza", "ana@demo.test", Perfil.Usuario);
        var bruno = Pessoa("Bruno Lima", "bruno@demo.test", Perfil.Usuario);
        var carla = Pessoa("Carla Dias", "carla@demo.test", Perfil.Tecnico);
        var diego = Pessoa("Diego Reis", "diego@demo.test", Perfil.Tecnico);
        Pessoa("Elisa Prado", "elisa@demo.test", Perfil.Gestor);
        await banco.SaveChangesAsync();

        var impressora = new Chamado("Impressora do financeiro não imprime", "A fila aceita o documento, mas nada sai. Já reiniciei a impressora.",
            Categoria.Hardware, Prioridade.Media, ana.Id, agora.AddHours(-5));

        var rede = new Chamado("Sala de reunião sem internet", "O Wi-Fi conecta, mas nenhuma página abre.",
            Categoria.Rede, Prioridade.Alta, bruno.Id, agora.AddHours(-10));
        rede.Assumir(carla.Id, agora.AddHours(-9));
        rede.Comentar(carla.Id, "O ponto de acesso não recebe endereço do DHCP.", agora.AddHours(-8));
        rede.Escalar(carla.Id, "Precisa de acesso ao switch principal, que é do N2.", agora.AddHours(-7));

        var senhaBloqueada = new Chamado("Usuário bloqueado no sistema", "Errei a senha várias vezes e o acesso travou.",
            Categoria.Acesso, Prioridade.Critica, ana.Id, agora.AddHours(-30));
        senhaBloqueada.Assumir(diego.Id, agora.AddHours(-29.5));
        senhaBloqueada.Resolver(diego.Id, "Conta desbloqueada e senha temporária entregue pessoalmente.", agora.AddHours(-29));

        var lento = new Chamado("Computador muito lento", "Demora uns dez minutos para ligar.",
            Categoria.Hardware, Prioridade.Baixa, bruno.Id, agora.AddDays(-6));
        lento.Assumir(carla.Id, agora.AddDays(-5));
        lento.Resolver(carla.Id, "Disco com defeito trocado por SSD. Sistema reinstalado.", agora.AddDays(-2));

        var planilha = new Chamado("Planilha não abre depois da atualização", "O Excel fecha sozinho ao abrir o arquivo de vendas.",
            Categoria.Software, Prioridade.Media, ana.Id, agora.AddHours(-2));
        planilha.Assumir(diego.Id, agora.AddHours(-1));

        banco.Chamados.AddRange(impressora, rede, senhaBloqueada, lento, planilha);
        await banco.SaveChangesAsync();
    }
}

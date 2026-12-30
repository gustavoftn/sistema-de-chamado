using HelpDesk.Api.Dominio;

namespace HelpDesk.Tests;

public class ChamadoTests
{
    private const int Ana = 1, Carla = 2, Diego = 3;
    private static readonly DateTime Agora = new(2026, 1, 5, 9, 0, 0, DateTimeKind.Utc);

    private static Chamado Novo(Prioridade prioridade = Prioridade.Media) =>
        new("Impressora parada", "Não imprime desde cedo.", Categoria.Hardware, prioridade, Ana, Agora);

    private static Chamado Resolvido()
    {
        var c = Novo();
        c.Assumir(Carla, Agora);
        c.Resolver(Carla, "Cabo trocado.", Agora.AddHours(1));
        return c;
    }

    [Theory]
    [InlineData(Prioridade.Critica, 4)]
    [InlineData(Prioridade.Alta, 8)]
    [InlineData(Prioridade.Media, 24)]
    [InlineData(Prioridade.Baixa, 72)]
    public void Prazo_depende_da_prioridade(Prioridade prioridade, int horas) =>
        Assert.Equal(Agora.AddHours(horas), Novo(prioridade).Prazo);

    [Fact]
    public void Novo_chamado_entra_aberto_no_N1_com_a_abertura_no_historico()
    {
        var c = Novo();
        Assert.Equal((Status.Aberto, Nivel.N1), (c.Status, c.Nivel));
        Assert.Equal(TipoEvento.Abertura, Assert.Single(c.Eventos).Tipo);
    }

    [Fact]
    public void Nao_da_para_assumir_duas_vezes()
    {
        var c = Novo();
        c.Assumir(Carla, Agora);
        Assert.Throws<RegraDeNegocioException>(() => c.Assumir(Diego, Agora));
        Assert.Equal(Carla, c.TecnicoId);
    }

    [Fact]
    public void Escalar_devolve_para_a_fila_no_N2_sem_mudar_o_prazo()
    {
        var c = Novo();
        var prazo = c.Prazo;
        c.Assumir(Carla, Agora);
        c.Escalar(Carla, "Precisa do N2.", Agora.AddHours(1));

        Assert.Equal((Status.Aberto, Nivel.N2), (c.Status, c.Nivel));
        Assert.Null(c.TecnicoId);
        Assert.Equal(prazo, c.Prazo);
    }

    [Fact]
    public void Nao_escala_acima_do_N2()
    {
        var c = Novo();
        c.Assumir(Carla, Agora);
        c.Escalar(Carla, "Precisa do N2.", Agora);
        c.Assumir(Diego, Agora);
        Assert.Throws<RegraDeNegocioException>(() => c.Escalar(Diego, "De novo.", Agora));
    }

    [Fact]
    public void So_o_responsavel_resolve()
    {
        var c = Novo();
        Assert.Throws<RegraDeNegocioException>(() => c.Resolver(Carla, "Pronto.", Agora));
        c.Assumir(Carla, Agora);
        Assert.Throws<RegraDeNegocioException>(() => c.Resolver(Diego, "Pronto.", Agora));
        Assert.Equal(Status.EmAtendimento, c.Status);
    }

    [Fact]
    public void Chamado_resolvido_nao_recebe_comentario() =>
        Assert.Throws<RegraDeNegocioException>(() => Resolvido().Comentar(Ana, "Obrigada!", Agora));

    [Fact]
    public void Reabrir_volta_para_a_fila_com_prazo_novo()
    {
        var c = Resolvido();
        var depois = Agora.AddDays(3);
        c.Reabrir(Ana, "Parou de novo.", depois);

        Assert.Equal(Status.Aberto, c.Status);
        Assert.Null(c.TecnicoId);
        Assert.Null(c.ResolvidoEm);
        Assert.Equal(depois.AddHours(24), c.Prazo);
    }

    [Fact]
    public void So_quem_abriu_reabre_e_so_depois_de_resolvido()
    {
        Assert.Throws<RegraDeNegocioException>(() => Resolvido().Reabrir(Carla, "Quero reabrir.", Agora));
        Assert.Throws<RegraDeNegocioException>(() => Novo().Reabrir(Ana, "Ainda aberto.", Agora));
    }

    [Fact]
    public void Atraso_conta_so_depois_do_prazo_e_para_quando_resolve()
    {
        var c = Novo();
        Assert.False(c.EstaAtrasado(c.Prazo));
        Assert.True(c.EstaAtrasado(c.Prazo.AddSeconds(1)));
        Assert.False(Resolvido().EstaAtrasado(Agora.AddYears(1)));
    }
}

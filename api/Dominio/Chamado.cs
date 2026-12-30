namespace HelpDesk.Api.Dominio;

/// <summary>
/// O chamado guarda as próprias regras: ninguém muda o status por fora,
/// só pelos métodos abaixo, e cada um deles registra um evento no histórico.
/// </summary>
public class Chamado
{
    private readonly List<Evento> _eventos = [];

    public int Id { get; private set; }
    public string Titulo { get; private set; } = "";
    public string Descricao { get; private set; } = "";
    public Categoria Categoria { get; private set; }
    public Prioridade Prioridade { get; private set; }
    public Nivel Nivel { get; private set; }
    public Status Status { get; private set; }
    public int SolicitanteId { get; private set; }
    public Usuario? Solicitante { get; private set; }
    public int? TecnicoId { get; private set; }
    public Usuario? Tecnico { get; private set; }
    public DateTime AbertoEm { get; private set; }
    public DateTime Prazo { get; private set; }
    public DateTime? ResolvidoEm { get; private set; }

    /// <summary>
    /// Muda a cada alteração. Se dois técnicos salvarem ao mesmo tempo,
    /// o banco recusa o segundo, porque a versão que ele leu já não existe.
    /// </summary>
    public Guid Versao { get; private set; }

    public IReadOnlyCollection<Evento> Eventos => _eventos;

    private Chamado() { }

    public Chamado(string titulo, string descricao, Categoria categoria, Prioridade prioridade, int solicitanteId, DateTime agora)
    {
        Titulo = titulo.Trim();
        Descricao = descricao.Trim();
        Categoria = categoria;
        Prioridade = prioridade;
        SolicitanteId = solicitanteId;
        AbertoEm = agora;
        Prazo = agora + Sla.Prazo(prioridade);
        Registrar(TipoEvento.Abertura, solicitanteId, "Chamado aberto.", agora);
    }

    /// <summary>Resolvido depois do prazo, ou ainda pendente com o prazo vencido.</summary>
    public bool EstaAtrasado(DateTime agora) => (ResolvidoEm ?? agora) > Prazo;

    public void Assumir(int tecnicoId, DateTime agora)
    {
        if (Status != Status.Aberto)
            throw new RegraDeNegocioException("Este chamado já foi assumido ou resolvido.");

        TecnicoId = tecnicoId;
        Status = Status.EmAtendimento;
        Registrar(TipoEvento.Assumido, tecnicoId, $"Atendimento iniciado no {Nivel}.", agora);
    }

    public void Comentar(int autorId, string texto, DateTime agora)
    {
        if (Status == Status.Resolvido)
            throw new RegraDeNegocioException("O chamado está resolvido. Reabra para continuar a conversa.");

        Registrar(TipoEvento.Comentario, autorId, texto, agora);
    }

    /// <summary>Volta para a fila, agora do N2. O prazo não muda: para quem pediu, o relógio é o mesmo.</summary>
    public void Escalar(int tecnicoId, string motivo, DateTime agora)
    {
        ExigirResponsavel(tecnicoId);
        if (Nivel == Nivel.N2)
            throw new RegraDeNegocioException("O chamado já está no N2.");

        Nivel = Nivel.N2;
        Status = Status.Aberto;
        TecnicoId = null;
        Registrar(TipoEvento.Escalado, tecnicoId, motivo, agora);
    }

    public void Resolver(int tecnicoId, string solucao, DateTime agora)
    {
        ExigirResponsavel(tecnicoId);

        Status = Status.Resolvido;
        ResolvidoEm = agora;
        Registrar(TipoEvento.Resolvido, tecnicoId, solucao, agora);
    }

    /// <summary>Volta para a fila no mesmo nível, com um prazo novo.</summary>
    public void Reabrir(int solicitanteId, string motivo, DateTime agora)
    {
        if (solicitanteId != SolicitanteId)
            throw new RegraDeNegocioException("Só quem abriu o chamado pode reabrir.");
        if (Status != Status.Resolvido)
            throw new RegraDeNegocioException("Só um chamado resolvido pode ser reaberto.");

        Status = Status.Aberto;
        TecnicoId = null;
        ResolvidoEm = null;
        Prazo = agora + Sla.Prazo(Prioridade);
        Registrar(TipoEvento.Reaberto, solicitanteId, motivo, agora);
    }

    private void ExigirResponsavel(int tecnicoId)
    {
        if (Status != Status.EmAtendimento)
            throw new RegraDeNegocioException("O chamado precisa estar em atendimento.");
        if (TecnicoId != tecnicoId)
            throw new RegraDeNegocioException("Só o técnico responsável pode fazer isso.");
    }

    private void Registrar(TipoEvento tipo, int autorId, string texto, DateTime agora)
    {
        _eventos.Add(new Evento(tipo, autorId, texto.Trim(), agora));
        Versao = Guid.NewGuid();
    }
}

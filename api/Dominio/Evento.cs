namespace HelpDesk.Api.Dominio;

public class Evento
{
    public int Id { get; private set; }
    public int ChamadoId { get; private set; }
    public int AutorId { get; private set; }
    public Usuario? Autor { get; private set; }
    public TipoEvento Tipo { get; private set; }
    public string Texto { get; private set; } = "";
    public DateTime Em { get; private set; }

    private Evento() { }

    internal Evento(TipoEvento tipo, int autorId, string texto, DateTime em)
    {
        Tipo = tipo;
        AutorId = autorId;
        Texto = texto;
        Em = em;
    }
}

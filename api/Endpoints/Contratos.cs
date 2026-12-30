using System.ComponentModel.DataAnnotations;
using HelpDesk.Api.Dominio;

namespace HelpDesk.Api.Endpoints;

public record LoginPedido(
    [Required, StringLength(200)] string Email,
    [Required, StringLength(200)] string Senha);

public record NovoChamado(
    [Required(ErrorMessage = "Informe o título."), StringLength(120, MinimumLength = 5, ErrorMessage = "O título precisa ter de 5 a 120 caracteres.")] string Titulo,
    [Required(ErrorMessage = "Descreva o problema."), StringLength(4000, MinimumLength = 10, ErrorMessage = "A descrição precisa ter de 10 a 4000 caracteres.")] string Descricao,
    [Required] Categoria? Categoria,
    [Required] Prioridade? Prioridade);

public record TextoPedido(
    [Required(ErrorMessage = "Escreva o texto."), StringLength(4000, ErrorMessage = "O texto pode ter até 4000 caracteres.")] string Texto);

public record UsuarioResposta(int Id, string Nome, Perfil Perfil);

public record LoginResposta(string Token, UsuarioResposta Usuario);

public record ChamadoResumo(int Id, string Titulo, Categoria Categoria, Prioridade Prioridade, Nivel Nivel, Status Status,
    string Solicitante, string? Tecnico, DateTime AbertoEm, DateTime Prazo, DateTime? ResolvidoEm, bool Atrasado);

public record Pagina(IReadOnlyList<ChamadoResumo> Itens, int Total, int Numero, int Tamanho);

public record EventoResposta(int Id, TipoEvento Tipo, string Autor, string Texto, DateTime Em);

public record ChamadoDetalhe(ChamadoResumo Resumo, string Descricao, int SolicitanteId, int? TecnicoId, IReadOnlyList<EventoResposta> Eventos);

public record PorCategoria(Categoria Categoria, int Total);

public record PorTecnico(string Tecnico, int EmAtendimento, int Resolvidos, double? MediaHoras);

public record Relatorio(int Abertos, int EmAtendimento, int Resolvidos, int PendentesAtrasados, double? PercentualNoPrazo,
    IReadOnlyList<PorCategoria> Categorias, IReadOnlyList<PorTecnico> Tecnicos);

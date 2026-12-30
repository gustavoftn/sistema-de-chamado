namespace HelpDesk.Api.Dominio;

public enum Perfil { Usuario, Tecnico, Gestor }

public enum Categoria { Hardware, Software, Rede, Acesso, Outro }

public enum Prioridade { Baixa, Media, Alta, Critica }

public enum Nivel { N1, N2 }

public enum Status { Aberto, EmAtendimento, Resolvido }

public enum TipoEvento { Abertura, Assumido, Comentario, Escalado, Resolvido, Reaberto }

/// <summary>A ação não combina com o estado atual do chamado. A API responde 409.</summary>
public class RegraDeNegocioException(string mensagem) : Exception(mensagem);

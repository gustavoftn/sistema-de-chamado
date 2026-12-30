namespace HelpDesk.Api.Dominio;

/// <summary>Prazo de solução de cada prioridade, em horas corridas.</summary>
public static class Sla
{
    public static TimeSpan Prazo(Prioridade prioridade) => prioridade switch
    {
        Prioridade.Critica => TimeSpan.FromHours(4),
        Prioridade.Alta => TimeSpan.FromHours(8),
        Prioridade.Media => TimeSpan.FromHours(24),
        Prioridade.Baixa => TimeSpan.FromHours(72),
        _ => throw new ArgumentOutOfRangeException(nameof(prioridade)),
    };
}

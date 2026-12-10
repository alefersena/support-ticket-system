namespace SupportTicketSystem.Core;

// Um chamado de suporte. Cada propriedade dessa classe vira uma coluna
// na tabela Tickets do SQL Server, pelo EF Core.
public class Ticket
{
    public int Id { get; set; }

    // Título curto, é o que aparece na lista de chamados.
    public string Title { get; set; } = string.Empty;

    // Descrição do problema, com o máximo de detalhe que o solicitante conseguir dar.
    public string Description { get; set; } = string.Empty;

    // Quem abriu o chamado.
    public string RequesterName { get; set; } = string.Empty;

    // Quem está cuidando do chamado. Fica vazio até alguém assumir.
    public string? AssignedTo { get; set; }

    public TicketPriority Priority { get; set; } = TicketPriority.Media;

    public TicketStatus Status { get; set; } = TicketStatus.Aberto;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

// A prioridade só muda o peso na fila, não muda o fluxo do chamado.
public enum TicketPriority
{
    Baixa = 0,
    Media = 1,
    Alta = 2,
    Critica = 3
}

// O status é o estágio do chamado. Ele só anda para frente:
// Aberto, EmAtendimento, Aguardando, Resolvido e Fechado.
public enum TicketStatus
{
    Aberto = 0,
    EmAtendimento = 1,
    Aguardando = 2,
    Resolvido = 3,
    Fechado = 4
}

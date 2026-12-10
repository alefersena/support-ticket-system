namespace SupportTicketSystem.Core;

// Registro de cada evento que o Worker processou. Serve para conferir
// no painel se a notificação de um chamado foi mesmo enviada.
public class NotificationLog
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    // TicketCreated ou TicketStatusChanged.
    public string EventType { get; set; } = string.Empty;

    // Texto pronto para mostrar na tela, ex: Chamado 3 mudou para Resolvido.
    public string Message { get; set; } = string.Empty;

    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
}

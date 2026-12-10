using System.Text.Json;

namespace SupportTicketSystem.Core.Events;

// Mensagem que viaja no RabbitMQ. É só um envelope com os dados
// mínimos do chamado, em JSON, para o Worker saber o que aconteceu.
public record TicketEvent(
    string EventType,
    int TicketId,
    string Title,
    string Status,
    DateTime OccurredAt)
{
    // Nome do evento quando o chamado é criado.
    public const string Created = "TicketCreated";

    // Nome do evento quando o status do chamado muda.
    public const string StatusChanged = "TicketStatusChanged";

    public string ToJson()
    {
        return JsonSerializer.Serialize(this);
    }

    public static TicketEvent? FromJson(string json)
    {
        return JsonSerializer.Deserialize<TicketEvent>(json);
    }
}

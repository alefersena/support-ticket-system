namespace SupportTicketSystem.Core.Messaging;

// Configuração do RabbitMQ, lida do appsettings.json. Trocar o host
// aqui muda onde a API e o Worker procuram o servidor de filas.
public class RabbitMqOptions
{
    // Nome do servidor. Localmente é localhost, no Docker é rabbitmq.
    public string HostName { get; set; } = "localhost";

    public string UserName { get; set; } = "guest";

    public string Password { get; set; } = "guest";

    // A exchange recebe a mensagem da API e decide para qual fila ela vai.
    public string Exchange { get; set; } = "tickets";

    // A fila onde o Worker espera as mensagens.
    public string Queue { get; set; } = "ticket-events";

    // A chave que liga a exchange à fila. Tudo que chega com essa
    // chave cai na fila ticket-events.
    public string RoutingKey { get; set; } = "ticket.event";
}

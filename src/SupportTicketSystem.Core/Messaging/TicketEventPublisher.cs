using System.Text;
using RabbitMQ.Client;
using SupportTicketSystem.Core.Events;

namespace SupportTicketSystem.Core.Messaging;

// Publica os eventos dos chamados no RabbitMQ. A API chama Publish
// e segue a vida: ela não espera o Worker processar nada.
public class TicketEventPublisher : IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly RabbitMqOptions _options;

    public TicketEventPublisher(RabbitMqOptions options)
    {
        _options = options;

        var factory = new ConnectionFactory
        {
            HostName = options.HostName,
            UserName = options.UserName,
            Password = options.Password,
            // Se o RabbitMQ cair e voltar, o cliente tenta reconectar sozinho.
            AutomaticRecoveryEnabled = true
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        // Cria a exchange e a fila se ainda não existirem, e liga as duas.
        // É seguro chamar toda vez que a API sobe.
        _channel.ExchangeDeclare(_options.Exchange, ExchangeType.Direct, durable: true);
        _channel.QueueDeclare(_options.Queue, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(_options.Queue, _options.Exchange, _options.RoutingKey);
    }

    public void Publish(TicketEvent ticketEvent)
    {
        var body = Encoding.UTF8.GetBytes(ticketEvent.ToJson());

        var properties = _channel.CreateBasicProperties();
        properties.Persistent = true;

        _channel.BasicPublish(
            exchange: _options.Exchange,
            routingKey: _options.RoutingKey,
            basicProperties: properties,
            body: body);
    }

    public void Dispose()
    {
        _channel.Close();
        _connection.Close();
        _channel.Dispose();
        _connection.Dispose();
    }
}

using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using SupportTicketSystem.Core;
using SupportTicketSystem.Core.Events;
using SupportTicketSystem.Core.Messaging;

namespace SupportTicketSystem.Worker;

// Consome os eventos dos chamados no RabbitMQ e registra uma
// notificação para cada um. Aqui a notificação é só um registro
// no banco e uma linha no log, simulando o envio de e-mail.
public class NotificationConsumer : BackgroundService
{
    private readonly IDbContextFactory<TicketDbContext> _dbFactory;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<NotificationConsumer> _logger;
    private IConnection? _connection;
    private IModel? _channel;

    public NotificationConsumer(
        IDbContextFactory<TicketDbContext> dbFactory,
        IOptions<RabbitMqOptions> options,
        ILogger<NotificationConsumer> logger)
    {
        _dbFactory = dbFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            UserName = _options.UserName,
            Password = _options.Password,
            AutomaticRecoveryEnabled = true
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        // Mesma exchange e fila que a API usa. Se já existirem, nada muda.
        _channel.ExchangeDeclare(_options.Exchange, ExchangeType.Direct, durable: true);
        _channel.QueueDeclare(_options.Queue, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(_options.Queue, _options.Exchange, _options.RoutingKey);

        // Um evento por vez, para não processar dois chamados ao mesmo tempo.
        _channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += async (_, eventArgs) => await HandleMessageAsync(eventArgs);

        _channel.BasicConsume(queue: _options.Queue, autoAck: false, consumer: consumer);

        _logger.LogInformation("Worker ouvindo a fila {Queue}.", _options.Queue);

        return Task.CompletedTask;
    }

    private async Task HandleMessageAsync(BasicDeliverEventArgs eventArgs)
    {
        var body = Encoding.UTF8.GetString(eventArgs.Body.ToArray());
        var ticketEvent = TicketEvent.FromJson(body);

        if (ticketEvent is null)
        {
            // Mensagem inválida: descarta para não travar a fila.
            _channel?.BasicAck(eventArgs.DeliveryTag, multiple: false);
            return;
        }

        try
        {
            var message = ticketEvent.EventType == TicketEvent.Created
                ? $"Chamado {ticketEvent.TicketId} criado: {ticketEvent.Title}"
                : $"Chamado {ticketEvent.TicketId} mudou para {ticketEvent.Status}: {ticketEvent.Title}";

            await using var db = await _dbFactory.CreateDbContextAsync();
            db.NotificationLogs.Add(new NotificationLog
            {
                TicketId = ticketEvent.TicketId,
                EventType = ticketEvent.EventType,
                Message = message,
                ProcessedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            // Simula o envio da notificação. Num projeto real, aqui
            // entraria o envio de e-mail ou de mensagem no Teams.
            _logger.LogInformation("Notificação enviada: {Message}", message);

            _channel?.BasicAck(eventArgs.DeliveryTag, multiple: false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao processar o evento do chamado {TicketId}.", ticketEvent.TicketId);

            // Devolve a mensagem para a fila tentar de novo depois.
            _channel?.BasicNack(eventArgs.DeliveryTag, multiple: false, requeue: true);
        }
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _channel?.Close();
        _connection?.Close();
        return base.StopAsync(cancellationToken);
    }
}

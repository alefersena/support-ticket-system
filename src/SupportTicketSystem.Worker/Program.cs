using Microsoft.EntityFrameworkCore;
using SupportTicketSystem.Core;
using SupportTicketSystem.Core.Messaging;
using SupportTicketSystem.Worker;

var builder = Host.CreateApplicationBuilder(args);

// O Worker vive muito tempo rodando, então ele usa uma fábrica de
// DbContext: cada mensagem abre um contexto novo e descarta no fim.
builder.Services.AddDbContextFactory<TicketDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Configuração do RabbitMQ, lida da seção RabbitMq do appsettings.json.
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));

builder.Services.AddHostedService<NotificationConsumer>();

var host = builder.Build();
host.Run();

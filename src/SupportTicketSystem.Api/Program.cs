using Microsoft.EntityFrameworkCore;
using SupportTicketSystem.Core;
using SupportTicketSystem.Core.Messaging;

var builder = WebApplication.CreateBuilder(args);

// Controllers: cada método de um controller vira um endpoint da API.
builder.Services.AddControllers();

// Swagger: gera a página de documentação e teste dos endpoints.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// DbContext: aponta para o SQL Server da connection string.
builder.Services.AddDbContext<TicketDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Configuração do RabbitMQ, lida da seção RabbitMq do appsettings.json.
var rabbitMqOptions = builder.Configuration.GetSection("RabbitMq").Get<RabbitMqOptions>() ?? new RabbitMqOptions();
builder.Services.AddSingleton(rabbitMqOptions);

// O publisher é singleton porque ele segura uma conexão aberta com
// o RabbitMQ, e reaproveitar a conexão é mais barato que abrir uma
// nova a cada chamado criado.
builder.Services.AddSingleton<TicketEventPublisher>();

var app = builder.Build();

// Cria o banco e as tabelas na primeira subida, se ainda não existirem.
// O retry existe porque, no Docker, o SQL Server pode subir depois da API.
for (var attempt = 1; attempt <= 10; attempt++)
{
    try
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TicketDbContext>();
        db.Database.EnsureCreated();
        break;
    }
    catch (Exception ex) when (attempt < 10)
    {
        app.Logger.LogWarning(ex, "Banco ainda não respondeu, tentativa {Attempt} de 10.", attempt);
        Thread.Sleep(TimeSpan.FromSeconds(5));
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "SupportTicketSystem.Api v1");
    });
}

app.MapControllers();

app.Run();

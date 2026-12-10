# support-ticket-system

Sistema de chamados de suporte em .NET 8: API com CRUD de chamados, RabbitMQ para notificar criação e mudança de status, Worker que processa os eventos e front em Blazor. Tudo sobe com `docker compose up`.

É um projeto de portfólio, feito para treinar API, mensageria e Docker. Os dados são todos fictícios.

## O problema

Um time de suporte recebe pedidos por todo lado: e-mail, chat, telefone. Sem um lugar único, chamado se perde, ninguém sabe quem está atendendo e o solicitante não tem retorno. Este projeto centraliza tudo: o chamado é aberto no front, salvo no SQL Server e cada mudança de status gera uma notificação.

## Arquitetura

```
Navegador
    |
    v
SupportTicketSystem.Web (Blazor Server, http://localhost:5002)
    | chama a API por HTTP
    v
SupportTicketSystem.Api (http://localhost:5001, Swagger em /swagger)
    | grava no banco e publica o evento
    +--------------> SQL Server (tabelas Tickets e NotificationLogs)
    |
    v
RabbitMQ (exchange tickets, fila ticket-events)
    |
    v
SupportTicketSystem.Worker
    | consome o evento e grava em NotificationLogs
    v
SQL Server (tabela NotificationLogs), que o front mostra na página Notificações
```

| Projeto | O que faz |
| --- | --- |
| `src/SupportTicketSystem.Core` | Modelo Ticket, NotificationLog, DbContext com dados de exemplo, evento TicketEvent e o publisher do RabbitMQ. |
| `src/SupportTicketSystem.Api` | API com os endpoints de chamados e notificações, Swagger e criação do banco na subida. |
| `src/SupportTicketSystem.Worker` | Serviço em segundo plano que consome a fila e registra as notificações. |
| `src/SupportTicketSystem.Web` | Front em Blazor Server: lista, filtros, criação, detalhes, troca de status e notificações. |

## Como rodar

### Com Docker (recomendado)

Na raiz do projeto:

```bash
docker compose up --build
```

Sobe SQL Server, RabbitMQ, API, Worker e front. Depois é só abrir:

| O que | Onde |
| --- | --- |
| Front | http://localhost:5002 |
| API e Swagger | http://localhost:5001/swagger |
| Painel do RabbitMQ | http://localhost:15672 (usuário guest, senha guest) |

Para parar e apagar os volumes:

```bash
docker compose down -v
```

### Sem Docker, só com o .NET

Precisa de um SQL Server e de um RabbitMQ acessíveis. O jeito mais simples é subir só a infra no Docker:

```bash
docker compose up sqlserver rabbitmq -d
```

Depois, em três terminais separados, na raiz do projeto:

```bash
dotnet run --project src/SupportTicketSystem.Api
dotnet run --project src/SupportTicketSystem.Worker
dotnet run --project src/SupportTicketSystem.Web
```

Front em http://localhost:5002, API em http://localhost:5001.

## Endpoints da API

| Método | Rota | O que faz |
| --- | --- | --- |
| GET | /api/tickets | Lista os chamados, com filtro por status e priority |
| GET | /api/tickets/{id} | Busca um chamado pelo id |
| POST | /api/tickets | Cria um chamado e publica o evento TicketCreated |
| PUT | /api/tickets/{id}/status | Troca o status e publica o evento TicketStatusChanged |
| DELETE | /api/tickets/{id} | Apaga um chamado |
| GET | /api/notifications | As 20 notificações mais recentes |

Exemplo de criação:

```bash
curl -X POST http://localhost:5001/api/tickets \
  -H "Content-Type: application/json" \
  -d '{"title":"VPN cai toda hora","description":"A VPN derruba a cada vinte minutos.","requesterName":"Rafael Souza","priority":1}'
```

## Dados de exemplo

Na primeira subida, a API cria o banco e insere 4 chamados fictícios, definidos em `TicketDbContext.OnModelCreating`. São só para o projeto já abrir com conteúdo: apague ou edite à vontade.

## Senhas

A senha do SQL Server (`SenhaForte123`) e o usuário do RabbitMQ (`guest`) estão no `appsettings.json` e no `docker-compose.yml` porque são de demonstração. Para mudar a senha no Docker, suba com `SA_PASSWORD=SuaSenhaForte docker compose up --build` e ajuste a connection string no compose.

## Tecnologias

.NET 8, ASP.NET Core, Entity Framework Core, SQL Server, RabbitMQ, Blazor Server e Docker.

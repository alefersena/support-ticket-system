# Tutorial: reconstruir o projeto do zero

Guia para refazer este projeto sozinho, numa pasta vazia. Cada passo cria uma parte e você confere antes de ir para o próximo. No fim tem exercícios para treinar.

Pré-requisitos: .NET 8 SDK instalado (`dotnet --version` mostra 8.x) e Docker Desktop para o passo do compose.

## Parte 1: solução e projetos

Crie uma pasta vazia e entre nela:

```bash
mkdir support-ticket-system
cd support-ticket-system
```

Crie a solução e os quatro projetos:

```bash
dotnet new sln -n SupportTicketSystem
dotnet new classlib -o src/SupportTicketSystem.Core
dotnet new webapi -o src/SupportTicketSystem.Api
dotnet new worker -o src/SupportTicketSystem.Worker
dotnet new blazor -o src/SupportTicketSystem.Web
```

O que cada comando cria:

- `dotnet new sln`: a solução, que só agrupa os projetos.
- `dotnet new classlib`: uma biblioteca de classes, sem programa principal. É o Core, onde ficam os modelos e o código que os outros projetos compartilham.
- `dotnet new webapi`: uma API ASP.NET Core com Swagger. É o projeto da API.
- `dotnet new worker`: um serviço em segundo plano. É o projeto do Worker.
- `dotnet new blazor`: um site Blazor Server com páginas de exemplo. É o front.

Adicione os projetos na solução:

```bash
dotnet sln add src/SupportTicketSystem.Core
dotnet sln add src/SupportTicketSystem.Api
dotnet sln add src/SupportTicketSystem.Worker
dotnet sln add src/SupportTicketSystem.Web
```

Ligue os projetos no Core, para Api, Worker e Web usarem as classes dele:

```bash
dotnet add src/SupportTicketSystem.Api reference src/SupportTicketSystem.Core
dotnet add src/SupportTicketSystem.Worker reference src/SupportTicketSystem.Core
dotnet add src/SupportTicketSystem.Web reference src/SupportTicketSystem.Core
```

Confira com `dotnet build`. Se passar, a estrutura está de pé.

## Parte 2: pacotes

Só o Core precisa de pacotes novos:

```bash
dotnet add src/SupportTicketSystem.Core package Microsoft.EntityFrameworkCore.SqlServer --version 8.0.11
dotnet add src/SupportTicketSystem.Core package RabbitMQ.Client --version 6.8.1
```

- `Microsoft.EntityFrameworkCore.SqlServer`: o EF Core falando com SQL Server.
- `RabbitMQ.Client`: o cliente oficial do RabbitMQ para .NET.

Api, Worker e Web não precisam de pacote novo porque usam o que o Core já traz.

## Parte 3: apagar os arquivos de exemplo

Apague estes arquivos, que são do template e não fazem parte do projeto:

- `src/SupportTicketSystem.Core/Class1.cs`
- `src/SupportTicketSystem.Api/Program.cs` (vamos escrever um novo no lugar)
- `src/SupportTicketSystem.Api/SupportTicketSystem.Api.http`
- `src/SupportTicketSystem.Worker/Worker.cs`
- `src/SupportTicketSystem.Web/Components/Pages/Counter.razor`
- `src/SupportTicketSystem.Web/Components/Pages/Weather.razor`
- `src/SupportTicketSystem.Web/wwwroot/favicon.png`

## Parte 4: escrever o Core

Ordem sugerida, um arquivo por vez:

1. `src/SupportTicketSystem.Core/Ticket.cs`: o modelo Ticket e os enums TicketPriority e TicketStatus.
2. `src/SupportTicketSystem.Core/NotificationLog.cs`: o registro de notificação.
3. `src/SupportTicketSystem.Core/TicketDbContext.cs`: o DbContext com os DbSets, os limites de tamanho e os 4 chamados de exemplo no `HasData`.
4. `src/SupportTicketSystem.Core/Events/TicketEvent.cs`: o envelope JSON que viaja no RabbitMQ.
5. `src/SupportTicketSystem.Core/Messaging/RabbitMqOptions.cs`: a configuração lida do appsettings.json.
6. `src/SupportTicketSystem.Core/Messaging/TicketEventPublisher.cs`: a conexão com o RabbitMQ e o método Publish.

## Parte 5: escrever a API

1. `src/SupportTicketSystem.Api/appsettings.json`: connection string do SQL Server e seção RabbitMq.
2. `src/SupportTicketSystem.Api/Program.cs`: registra os controllers, o Swagger, o DbContext, as opções do RabbitMQ e o publisher. No fim, cria o banco com EnsureCreated e um retry curto.
3. `src/SupportTicketSystem.Api/Controllers/TicketsController.cs`: os cinco endpoints de chamados e a publicação do evento.
4. `src/SupportTicketSystem.Api/Controllers/NotificationsController.cs`: o endpoint das notificações.
5. `src/SupportTicketSystem.Api/Properties/launchSettings.json`: mude o applicationUrl do perfil http para `http://localhost:5001`.

Rode `dotnet build` e corrija os erros antes de seguir.

## Parte 6: escrever o Worker

1. `src/SupportTicketSystem.Worker/appsettings.json`: mesma connection string e mesma seção RabbitMq da API.
2. `src/SupportTicketSystem.Worker/NotificationConsumer.cs`: o BackgroundService que ouve a fila, grava o NotificationLog e confirma com ack.
3. `src/SupportTicketSystem.Worker/Program.cs`: registra a fábrica de DbContext, as opções do RabbitMQ e o hosted service.

## Parte 7: escrever o front

1. `src/SupportTicketSystem.Web/appsettings.json`: adicione a seção Api com o BaseUrl `http://localhost:5001`.
2. `src/SupportTicketSystem.Web/Services/TicketApiClient.cs`: o cliente HTTP com um método por endpoint.
3. `src/SupportTicketSystem.Web/Program.cs`: registra os componentes Razor e o HttpClient do TicketApiClient.
4. `src/SupportTicketSystem.Web/Components/_Imports.razor`: adicione os usings de SupportTicketSystem.Core e SupportTicketSystem.Web.Services.
5. `src/SupportTicketSystem.Web/Components/Pages/Home.razor`: lista com filtros.
6. `src/SupportTicketSystem.Web/Components/Pages/NewTicket.razor`: formulário de criação.
7. `src/SupportTicketSystem.Web/Components/Pages/TicketDetails.razor`: detalhes, troca de status e exclusão.
8. `src/SupportTicketSystem.Web/Components/Pages/Notifications.razor`: lista de notificações.
9. `src/SupportTicketSystem.Web/Components/Layout/NavMenu.razor`: troque os links para Chamados, Novo chamado e Notificações.
10. `src/SupportTicketSystem.Web/Components/App.razor`: tire o link do favicon e mude o lang para pt-BR.
11. `src/SupportTicketSystem.Web/Properties/launchSettings.json`: mude o applicationUrl do perfil http para `http://localhost:5002`.

Rode `dotnet build` na raiz. O resultado esperado é 0 erros.

## Parte 8: Docker

1. Um Dockerfile em cada projeto que sobe em container: `src/SupportTicketSystem.Api/Dockerfile`, `src/SupportTicketSystem.Worker/Dockerfile` e `src/SupportTicketSystem.Web/Dockerfile`. Os três seguem o mesmo modelo: estágio base com o runtime, estágio build com o SDK e estágio publish.
2. `docker-compose.yml` na raiz, com os serviços sqlserver, rabbitmq, api, worker e web.
3. `.gitignore` na raiz, excluindo bin/, obj/, out/, .vs/ e *.user.

Suba tudo:

```bash
docker compose up --build
```

Front em http://localhost:5002, Swagger em http://localhost:5001/swagger, painel do RabbitMQ em http://localhost:15672.

## Parte 9: conferir o fluxo

1. Abra o front e veja os 4 chamados de exemplo.
2. Crie um chamado novo.
3. Abra o painel do RabbitMQ em http://localhost:15672, na fila ticket-events, e veja a mensagem passar.
4. Mude o status do chamado na página de detalhes.
5. Abra a página Notificações e veja as duas notificações registradas.

Se a notificação não aparecer, veja o log do Worker com `docker compose logs worker`.

## Para treinar sozinho

Depois de reconstruir o projeto, tente estas mudanças sem olhar o código original. Elas são do nível que cai em entrevista de pleno.

1. Adicione um campo Categoria no chamado (ex: Impressora, Rede, Sistema, Acesso). O campo precisa aparecer no modelo, no banco, no formulário e na lista.
2. Adicione busca por solicitante na lista de chamados: um campo de texto no front e um filtro novo no endpoint GET /api/tickets.
3. Faça o Worker notificar só os chamados de prioridade Crítica. Dica: o filtro fica no consumer, antes de gravar o log.
4. Adicione paginação no GET /api/tickets com os parâmetros page e pageSize, e use no front.
5. Crie um endpoint GET /api/tickets/por-responsavel/{nome} que lista os chamados de um responsável.
6. Troque o envio simulado do Worker por um log em arquivo: cada notificação vira uma linha num arquivo notifications.txt.

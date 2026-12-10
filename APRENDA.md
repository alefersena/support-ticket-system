# Aprenda: como este projeto funciona

Guia em linguagem simples, parte por parte. A ideia é você conseguir explicar cada peça numa entrevista.

## 1. O que é uma API

Uma API é um programa que responde pedidos por HTTP, sem tela. O front e o Swagger fazem os pedidos, a API responde com dados em JSON.

Neste projeto, a API é o projeto `SupportTicketSystem.Api`. Ela é a única que escreve na tabela de chamados. O Worker só escreve na tabela de notificações, e o front não toca no banco: ele pede tudo para a API.

Um pedido tem sempre três partes: o método (GET para ler, POST para criar, PUT para alterar, DELETE para apagar), a rota (ex: `/api/tickets`) e, quando precisa, um corpo em JSON com os dados.

## 2. Os endpoints

Todos ficam em `src/SupportTicketSystem.Api/Controllers`.

| Método e rota | O que acontece por dentro |
| --- | --- |
| GET /api/tickets | Busca no banco com `DbContext.Tickets`, aplica os filtros de status e prioridade se vierem na URL e devolve a lista. |
| GET /api/tickets/{id} | Busca um chamado pelo id com `FindAsync`. Se não achar, devolve 404. |
| POST /api/tickets | Cria o Ticket com status Aberto, salva com `SaveChangesAsync` e publica o evento `TicketCreated` no RabbitMQ. |
| PUT /api/tickets/{id}/status | Acha o chamado, troca o status e o responsável, salva e publica o evento `TicketStatusChanged`. |
| DELETE /api/tickets/{id} | Acha o chamado e remove. Não publica evento. |
| GET /api/notifications | Lê as 20 notificações mais recentes da tabela NotificationLogs. |

O `ControllerBase` com `[ApiController]` faz o ASP.NET Core entender que aquela classe responde HTTP. O `[Route("api/tickets")]` define o prefixo da rota, e o `[HttpGet]`, `[HttpPost]` e os outros dizem qual método HTTP cada ação atende.

## 3. RabbitMQ, passo a passo

O RabbitMQ é um servidor de filas. Ele guarda mensagens até alguém pegá-las. Aqui ele separa a API do Worker: a API não precisa saber quem vai processar a notificação, ela só deixa a mensagem na fila.

As peças, na ordem em que a mensagem passa por elas:

1. **Producer (produtor)**: é a API, no `TicketEventPublisher`. Quando um chamado é criado ou muda de status, o controller monta um `TicketEvent` e chama `Publish`.
2. **Exchange**: é a `tickets`, do tipo Direct. Ela recebe a mensagem e olha a routing key.
3. **Routing key**: é a `ticket.event`. É a etiqueta que liga a exchange à fila.
4. **Queue (fila)**: é a `ticket-events`. A mensagem espera aqui até o Worker pegar.
5. **Consumer (consumidor)**: é o `NotificationConsumer` no Worker. Ele fica ouvindo a fila, pega a mensagem, grava o NotificationLog no banco e confirma com `BasicAck`.

O fluxo completo quando você cria um chamado:

1. O front manda um POST para `/api/tickets`.
2. A API salva o chamado no SQL Server.
3. A API publica o `TicketEvent` na exchange `tickets` com a routing key `ticket.event`.
4. O RabbitMQ coloca a mensagem na fila `ticket-events`.
5. O Worker pega a mensagem, grava o NotificationLog e dá o ack.
6. A fila fica vazia de novo e a notificação aparece na página Notificações.

Dois detalhes que valem para entrevista: a mensagem é marcada como persistente (`Persistent = true`), então ela sobrevive se o RabbitMQ reiniciar. E o ack só vai depois que o Worker salvou no banco, então se o Worker cair no meio, a mensagem volta para a fila e é processada de novo.

## 4. Docker e docker-compose

O Docker empacota cada parte do projeto num container, que é um ambiente isolado com tudo que a parte precisa para rodar. O `docker-compose.yml` sobe os cinco containers juntos e liga um no outro.

| Serviço | Imagem | O que faz |
| --- | --- | --- |
| sqlserver | mcr.microsoft.com/mssql/server:2022-latest | Banco de dados. A senha vem da variável SA_PASSWORD e os dados ficam no volume sqlserver-data. |
| rabbitmq | rabbitmq:3-management | Servidor de filas. A porta 5672 é a da fila e a 15672 é o painel web. |
| api | Dockerfile da Api | A API, compilada e rodada no container. Fala com o banco pelo nome `sqlserver` e com a fila pelo nome `rabbitmq`. |
| worker | Dockerfile do Worker | O Worker, no mesmo esquema da API. |
| web | Dockerfile do Web | O front Blazor. Fala com a API pelo nome `api`. |

Três coisas para entender no compose:

- **depends_on com healthcheck**: a API só sobe depois que o SQL Server e o RabbitMQ responderem ao healthcheck. Sem isso, a API subiria antes do banco e cairia.
- **Nomes como endereço**: dentro da rede do compose, cada serviço é achado pelo nome. Por isso a connection string usa `Server=sqlserver,1433` e o front usa `Api:BaseUrl` igual a `http://api:8080`. Fora do Docker, os mesmos endereços são `localhost`.
- **Variáveis de ambiente com `__`**: no compose, `ConnectionStrings__DefaultConnection` vira a configuração `ConnectionStrings:DefaultConnection`. O `__` é o jeito de representar os dois pontos do JSON numa variável de ambiente.

Cada Dockerfile tem três estágios: `base` (só o runtime), `build` (compila com o SDK) e `publish` (publica). No fim, o container final só leva o que foi publicado, sem o SDK.

## 5. Como o Blazor fala com a API

O front é Blazor Server. As páginas são componentes `.razor` e o C# roda no servidor, não no navegador. Quando você clica em um botão, o clique viaja pelo SignalR até o servidor, o código roda lá e só o pedaço da tela que mudou volta para o navegador.

A conversa com a API passa pelo `TicketApiClient`, em `src/SupportTicketSystem.Web/Services`. Ele usa um `HttpClient` que já nasce com o endereço base da API, lido de `Api:BaseUrl` no appsettings.json. Cada método dele é um endpoint: `GetTicketsAsync` faz o GET, `CreateTicketAsync` faz o POST e assim por diante.

As páginas:

| Página | Rota | O que faz |
| --- | --- | --- |
| Home | / | Lista os chamados, com filtros de status e prioridade. |
| NewTicket | /novo | Formulário para abrir um chamado. |
| TicketDetails | /chamado/{id} | Detalhes, troca de status e exclusão. |
| Notifications | /notificacoes | As notificações processadas pelo Worker. |

O `@rendermode InteractiveServer` no topo de cada página liga a interatividade: sem ele, os botões não responderiam a cliques.

## 6. EF Core: da classe para a tabela

O EF Core transforma classes em tabelas. A classe `Ticket` vira a tabela `Tickets`, e cada propriedade vira uma coluna. O `DbContext` é quem faz essa ponte: o `TicketDbContext` tem um `DbSet<Ticket>` para os chamados e um `DbSet<NotificationLog>` para as notificações.

O `OnModelCreating` ajusta detalhes, como o tamanho máximo dos campos, e insere os dados de exemplo com `HasData`. Na subida, a API chama `EnsureCreated`, que cria o banco e as tabelas se ainda não existirem.

Os enums viram números no banco: `Aberto` vale 0, `EmAtendimento` vale 1 e assim por diante. O EF Core grava o número e converte de volta para o enum quando lê.

## 7. O que olhar primeiro

Se você abrir o projeto agora, leia nesta ordem:

1. `src/SupportTicketSystem.Core/Ticket.cs`: o modelo, é o coração do projeto.
2. `src/SupportTicketSystem.Api/Controllers/TicketsController.cs`: os endpoints e o momento em que o evento é publicado.
3. `src/SupportTicketSystem.Core/Messaging/TicketEventPublisher.cs`: como a mensagem entra no RabbitMQ.
4. `src/SupportTicketSystem.Worker/NotificationConsumer.cs`: como a mensagem sai da fila e vira notificação.
5. `docker-compose.yml`: como tudo se liga.

Para rodar, veja o README. O caminho mais rápido é `docker compose up --build` na raiz.

## 8. Perguntas para treinar para entrevista

1. Por que a API publica o evento no RabbitMQ em vez de chamar o Worker direto?
2. O que acontece se o Worker cair no meio do processamento de uma mensagem?
3. Como o front encontra a API quando tudo roda no Docker, e por que o endereço é diferente do `dotnet run` local?

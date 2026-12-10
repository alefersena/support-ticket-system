using Microsoft.EntityFrameworkCore;

namespace SupportTicketSystem.Core;

// O DbContext é a ponte entre as classes e o banco. Cada DbSet vira
// uma tabela, e o EF Core cria as tabelas com base nestas classes.
public class TicketDbContext : DbContext
{
    public TicketDbContext(DbContextOptions<TicketDbContext> options)
        : base(options)
    {
    }

    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Limite de tamanho para não deixar o campo crescer sem controle.
        modelBuilder.Entity<Ticket>(ticket =>
        {
            ticket.Property(t => t.Title).HasMaxLength(200);
            ticket.Property(t => t.RequesterName).HasMaxLength(100);
            ticket.Property(t => t.AssignedTo).HasMaxLength(100);
        });

        modelBuilder.Entity<NotificationLog>(log =>
        {
            log.Property(l => l.EventType).HasMaxLength(50);
            log.Property(l => l.Message).HasMaxLength(500);
        });

        // Chamados de exemplo, com nomes inventados. Eles só existem
        // para o projeto já abrir com alguma coisa na tela.
        modelBuilder.Entity<Ticket>().HasData(
            new Ticket
            {
                Id = 1,
                Title = "Impressora do financeiro não imprime",
                Description = "A impressora compartilhada do setor financeiro parou de responder. Já foi reiniciada duas vezes e continua offline.",
                RequesterName = "Mariana Lopes",
                AssignedTo = "Carlos Mendes",
                Priority = TicketPriority.Alta,
                Status = TicketStatus.EmAtendimento,
                CreatedAt = new DateTime(2026, 12, 1, 9, 15, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 12, 2, 10, 40, 0, DateTimeKind.Utc)
            },
            new Ticket
            {
                Id = 2,
                Title = "VPN cai toda hora no home office",
                Description = "A conexão VPN derruba a cada vinte minutos. O usuário trabalha de casa e precisa da VPN para acessar o sistema interno.",
                RequesterName = "Rafael Souza",
                AssignedTo = null,
                Priority = TicketPriority.Media,
                Status = TicketStatus.Aberto,
                CreatedAt = new DateTime(2026, 12, 3, 8, 5, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 12, 3, 8, 5, 0, DateTimeKind.Utc)
            },
            new Ticket
            {
                Id = 3,
                Title = "Acesso ao sistema de vendas bloqueado",
                Description = "Usuária nova não consegue entrar no sistema de vendas. A conta foi criada, mas o login devolve usuário ou senha inválidos.",
                RequesterName = "Juliana Ferreira",
                AssignedTo = "Ana Paula Ribeiro",
                Priority = TicketPriority.Critica,
                Status = TicketStatus.Aguardando,
                CreatedAt = new DateTime(2026, 12, 4, 14, 20, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 12, 5, 11, 10, 0, DateTimeKind.Utc)
            },
            new Ticket
            {
                Id = 4,
                Title = "Atualizar o Office no notebook novo",
                Description = "Notebook novo chegou sem o pacote Office instalado. Precisa instalar e ativar com a licença da empresa.",
                RequesterName = "Pedro Almeida",
                AssignedTo = "Carlos Mendes",
                Priority = TicketPriority.Baixa,
                Status = TicketStatus.Resolvido,
                CreatedAt = new DateTime(2026, 11, 28, 16, 45, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 12, 1, 13, 30, 0, DateTimeKind.Utc)
            });
    }
}

using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace SmartHelpdesk.Api.Data;

public class HelpdeskDbContext(DbContextOptions<HelpdeskDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketComment> TicketComments => Set<TicketComment>();
    public DbSet<TicketHistory> TicketHistory => Set<TicketHistory>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<Team>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Team>().Property(x => x.Name).HasMaxLength(100);
        b.Entity<Category>().HasIndex(x => x.Code).IsUnique();
        b.Entity<Category>().Property(x => x.Code).HasMaxLength(80);
        b.Entity<Ticket>().HasIndex(x => x.TicketNumber).IsUnique();
        b.Entity<Ticket>().HasIndex(x => new { x.CustomerId, x.CreatedAtUtc });
        b.Entity<Ticket>().HasIndex(x => new { x.AssignedTeamId, x.Status });
        b.Entity<Ticket>().HasIndex(x => x.NeedsReview);
        b.Entity<Ticket>().Property(x => x.Title).HasMaxLength(160);
        b.Entity<Ticket>().Property(x => x.Description).HasMaxLength(6000);
        b.Entity<Ticket>().Property(x => x.Version).IsConcurrencyToken();
        b.Entity<Ticket>().HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Ticket>().HasOne(x => x.AssignedAgent).WithMany().HasForeignKey(x => x.AssignedAgentId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Ticket>().HasOne(x => x.PredictedCategory).WithMany().HasForeignKey(x => x.PredictedCategoryId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Ticket>().HasOne(x => x.CurrentCategory).WithMany().HasForeignKey(x => x.CurrentCategoryId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Ticket>().HasOne<AppUser>().WithMany().HasForeignKey(x => x.ClassificationReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<TicketComment>().Property(x => x.Message).HasMaxLength(4000);
        b.Entity<TicketComment>().HasIndex(x => new { x.TicketId, x.CreatedAtUtc });
        b.Entity<TicketHistory>().HasIndex(x => new { x.TicketId, x.CreatedAtUtc });
    }
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var e in ChangeTracker.Entries<Ticket>().Where(e => e.State == EntityState.Modified))
        {
            e.Entity.UpdatedAtUtc = DateTime.UtcNow;
            e.Entity.Version = Guid.NewGuid();
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}

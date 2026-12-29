using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using global::WichtelApp.Data.WichtelApp.Data;

namespace WichtelApp.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Group> Groups { get; set; }
        public DbSet<GroupMember> GroupMembers { get; set; }
        public DbSet<DrawResult> DrawResults { get; set; }
        public DbSet<DrawArchive> DrawArchives { get; set; }
        public DbSet<DrawArchiveEntry> DrawArchiveEntries { get; set; }
        public DbSet<GroupExclusion> GroupExclusions { get; set; }
        public DbSet<Wish> Wishes { get; set; }
        public DbSet<LoginHistory> LoginHistories { get; set; }
        public DbSet<ChatThread> ChatThreads { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ChatThread>().HasIndex(t => t.DrawResultId).IsUnique();
            builder.Entity<ChatThread>().HasIndex(t => t.GroupId);
            builder.Entity<ChatThread>().HasOne(t => t.Group).WithMany()
                .HasForeignKey(t => t.GroupId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<ChatMessage>().Property(m => m.Body).HasMaxLength(2000).IsRequired();
            builder.Entity<ChatMessage>().HasIndex(m => new { m.ThreadId, m.Id });
            builder.Entity<ChatMessage>().HasOne(m => m.Thread).WithMany(t => t.Messages)
                .HasForeignKey(m => m.ThreadId).OnDelete(DeleteBehavior.Cascade);

            builder.Entity<DrawArchive>().HasMany(a => a.Entries).WithOne()
                .HasForeignKey(e => e.DrawArchiveId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<DrawArchive>().HasIndex(a => a.GroupId);
            builder.Entity<DrawArchive>().HasIndex(a => a.CapturedAtUtc);
            builder.Entity<LoginHistory>().HasIndex(l => new { l.LoginAt, l.Id });

            // Optional: zusammengesetzte Keys oder Beziehungen konfigurieren, falls n�tig

            // Giver/Receiver Beziehungen
            builder.Entity<DrawResult>()
                .HasOne(dr => dr.GiverUser)
                .WithMany(u => u.GivenDraws)
                .HasForeignKey(dr => dr.GiverUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<DrawResult>()
                .HasOne(dr => dr.ReceiverUser)
                .WithMany(u => u.ReceivedDraws)
                .HasForeignKey(dr => dr.ReceiverUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Wish>()
                .HasOne(w => w.Group)
                .WithMany(g => g.Wishes)
                .HasForeignKey(w => w.GroupId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Group>()
                .HasIndex(group => group.InviteCode)
                .IsUnique();

            builder.Entity<GroupExclusion>().HasKey(e =>
                new { e.GroupId, e.FirstUserId, e.SecondUserId, e.IsPreviousDraw });
            builder.Entity<GroupExclusion>()
                .HasOne<Group>().WithMany().HasForeignKey(e => e.GroupId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}

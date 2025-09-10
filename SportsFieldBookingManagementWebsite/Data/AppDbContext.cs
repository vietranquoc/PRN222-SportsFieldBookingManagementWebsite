using Microsoft.EntityFrameworkCore;
using SportsFieldBookingManagementWebsite.Models;

namespace SportsFieldBookingManagementWebsite.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        #region DBSets
        public DbSet<User> Users { get; set; }
        public DbSet<Field> Fields { get; set; }
        public DbSet<Accessory> Accessories { get; set; }
        public DbSet<FieldAccessory> FieldAccessories { get; set; }
        public DbSet<Promotion> Promotions { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<BookingDetail> BookingDetails { get; set; }
        public DbSet<MonthlySubscription> MonthlySubscriptions { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<CommunityPost> CommunityPosts { get; set; }
        public DbSet<CommunityComment> CommunityComments { get; set; }
        public DbSet<FieldTimeSlot> FieldTimeSlots { get; set; }
        public DbSet<FieldTimeSlotDate> FieldTimeSlotDates { get; set; }
        #endregion

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            // Configure entity properties and relationships here
            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Field)
                .WithMany(f => f.Bookings)
                .HasForeignKey(b => b.FieldId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Booking>()
                .HasOne(b => b.User)
                .WithMany(u => u.Bookings)
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Payment>()
                .HasOne(p => p.Booking)
                .WithMany(b => b.Payments)
                .HasForeignKey(p => p.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<BookingDetail>()
                .HasOne(bd => bd.Booking)
                .WithMany(b => b.BookingDetails)
                .HasForeignKey(bd => bd.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<BookingDetail>()
                .HasOne(bd => bd.Accessory)
                .WithMany()
                .HasForeignKey(bd => bd.AccessoryId)
                .OnDelete(DeleteBehavior.NoAction); // Tránh cascade cycle

            modelBuilder.Entity<MonthlySubscription>()
                .HasOne(ms => ms.User)
                .WithMany(u => u.MonthlySubscriptions)
                .HasForeignKey(ms => ms.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<MonthlySubscription>()
                .HasOne(ms => ms.Field)
                .WithMany(f => f.MonthlySubscriptions)
                .HasForeignKey(ms => ms.FieldId)
                .OnDelete(DeleteBehavior.Cascade);

            // Explicitly configure Field.Owner to avoid cascade cycles via User -> Field -> (Bookings/MonthlySubscriptions)
            modelBuilder.Entity<Field>()
                .HasOne(f => f.Owner)
                .WithMany(u => u.Fields)
                .HasForeignKey(f => f.OwnerId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Review>()
                .HasOne(r => r.Booking)
                .WithMany(b => b.Reviews)
                .HasForeignKey(r => r.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Review>()
                .HasOne(r => r.User)
                .WithMany(u => u.Reviews)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Review>()
                .HasOne(r => r.Field)
                .WithMany(f => f.Reviews)
                .HasForeignKey(r => r.FieldId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<CommunityPost>()
                .HasOne(cp => cp.User)
                .WithMany(u => u.CommunityPosts)
                .HasForeignKey(cp => cp.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CommunityComment>()
                .HasOne(cc => cc.Post)
                .WithMany(cp => cp.CommunityComments)
                .HasForeignKey(cc => cc.PostId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CommunityComment>()
                .HasOne(cc => cc.User)
                .WithMany(u => u.CommunityComments)
                .HasForeignKey(cc => cc.UserId)
                .OnDelete(DeleteBehavior.NoAction);



            // Configure Promotion.Owner relationship
            modelBuilder.Entity<Promotion>()
                .HasOne(p => p.Owner)
                .WithMany(u => u.Promotions)
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);

            // FieldTimeSlot configuration
            modelBuilder.Entity<FieldTimeSlot>()
                .Property(fts => fts.Price)
                .HasPrecision(18, 2);

            // Field configuration - Price đã được chuyển xuống FieldTimeSlot
            // modelBuilder.Entity<Field>()
            //     .Property(f => f.Price)
            //     .HasPrecision(18, 2);

            modelBuilder.Entity<Accessory>()
                .Property(a => a.RentalPrice)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Booking>()
                .Property(b => b.TotalPrice)
                .HasPrecision(18, 2);

            modelBuilder.Entity<BookingDetail>()
                .Property(bd => bd.SubTotal)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Payment>()
                .Property(p => p.Amount)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Promotion>()
                .Property(p => p.DiscountPercentage)
                .HasPrecision(5, 2);

            modelBuilder.Entity<MonthlySubscription>()
                .Property(ms => ms.DiscountRate)
                .HasPrecision(5, 2);



            modelBuilder.Entity<Booking>()
                .HasIndex(b => b.StartTime);

            modelBuilder.Entity<Booking>()
                .HasIndex(b => b.FieldId);

            modelBuilder.Entity<Review>()
                .HasIndex(r => r.FieldId);

            modelBuilder.Entity<CommunityPost>()
                .HasIndex(cp => cp.Location);

            // Composite index for efficient overlap checking
            modelBuilder.Entity<Booking>()
                .HasIndex(b => new { b.FieldId, b.StartTime, b.EndTime })
                .HasDatabaseName("IX_Bookings_FieldId_StartTime_EndTime");

            // FieldAccessory configuration - Many-to-Many relationship
            modelBuilder.Entity<FieldAccessory>()
                .HasOne(fa => fa.Field)
                .WithMany(f => f.FieldAccessories)
                .HasForeignKey(fa => fa.FieldId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<FieldAccessory>()
                .HasOne(fa => fa.Accessory)
                .WithMany(a => a.FieldAccessories)
                .HasForeignKey(fa => fa.AccessoryId)
                .OnDelete(DeleteBehavior.Cascade);

            // Composite index for FieldAccessory
            modelBuilder.Entity<FieldAccessory>()
                .HasIndex(fa => new { fa.FieldId, fa.AccessoryId })
                .IsUnique();
        }
    }
}

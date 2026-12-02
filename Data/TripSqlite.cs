using Microsoft.EntityFrameworkCore;
using TravelSplitAPI.Models;

namespace TravelSplitAPI.Data
{
    public class TripSqlite : DbContext
    {
        public TripSqlite(DbContextOptions<TripSqlite> options)
            : base(options)
        {
        }

        public DbSet<Trip> Trips => Set<Trip>();

        // 新增：提供讀寫旅伴資料的入口。
        public DbSet<Participant> Participants => Set<Participant>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Trip>().HasData(TripStore.Trips);

            // 新增：旅程編號與旅伴編號共同組成主鍵。
            modelBuilder.Entity<Participant>()
                .HasKey(p => new { p.TripId, p.Id });

            // 新增：旅伴編號由程式分配。
            modelBuilder.Entity<Participant>()
                .Property(p => p.Id)
                .ValueGeneratedNever();

            // 新增：每位旅伴屬於一趟旅程。
            // 刪除旅程時，一併刪除資料庫裡的所屬旅伴。
            modelBuilder.Entity<Participant>()
                .HasOne<Trip>()
                .WithMany()
                .HasForeignKey(p => p.TripId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
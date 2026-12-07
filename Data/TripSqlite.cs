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

        #region 資料表操作入口

        public DbSet<Trip> Trips => Set<Trip>();

        // 新增：提供讀寫旅伴資料的入口。
        public DbSet<Participant> Participants => Set<Participant>();

        // 提供讀寫支出資料的入口
        
        public DbSet<Expense> Expenses => Set<Expense>();

        #endregion

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Trip>().HasData(TripStore.Trips);

            #region 旅伴設定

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

            #endregion

            #region 支出設定

            // 支出使用 Id 作為主鍵。
            modelBuilder.Entity<Expense>()
                .HasKey(e => e.Id);

            //付款人必須是同一趟旅程的旅伴
            modelBuilder.Entity<Expense>()
                .HasOne<Participant>()
                .WithMany()
                .HasForeignKey(e => new
                {
                    e.TripId,
                    e.PaidByParticipantId
                })
                .OnDelete(DeleteBehavior.Restrict);

            #endregion

        }
    }
}
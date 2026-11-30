using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;              // 新增：提供 Task 型別。
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;       // 新增：提供 AnyAsync 等方法。
using TravelSplitAPI.Data;
using TravelSplitAPI.Models;

namespace TravelSplitAPI.Controllers
{
    [ApiController]
    [Route("api/trips/{tripId:int}/expenses")]
    public class ExpensesController : ControllerBase
    {
        private static readonly List<Expense> Expenses = new List<Expense>
        {
            new Expense
            {
                Id = 1,
                TripId = 2,
                PaidByParticipantId = 3,
                Description = "午餐",
                Amount = 120m
            }
        };

        // 新增：宣告欄位，用來保存資料庫操作物件。
        private readonly TripSqlite _db;

        // 新增：透過建構函式接收資料庫操作物件。
        public ExpensesController(TripSqlite db)
        {
            _db = db;
        }

        [HttpGet]
        // 修改：加上 async，並用 Task 包住原本的回傳型別。
        public async Task<ActionResult<List<Expense>>> GetExpenses(int tripId)
        {
            // 修改：改成向 SQLite 確認旅程是否存在。
            if (!await _db.Trips.AnyAsync(t => t.Id == tripId))
            {
                return NotFound(new
                {
                    message = $"找不到編號為 {tripId} 的旅程"
                });
            }

            var expenses = Expenses
                .Where(e => e.TripId == tripId)
                .ToList();

            return Ok(expenses);
        }
    }
}
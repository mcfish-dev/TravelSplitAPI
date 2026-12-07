using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TravelSplitAPI.Data;
using TravelSplitAPI.Models;

namespace TravelSplitAPI.Controllers
{
    [ApiController]
    [Route("api/trips/{tripId:int}/expenses")]
    public class ExpensesController : ControllerBase
    {
        // 用這個物件操作資料庫。
        private readonly TripSqlite _db;

        // 接收 Program.cs 已經設定好的資料庫操作物件。
        public ExpensesController(TripSqlite db)
        {
            _db = db;
        }

        #region 查詢支出

        [HttpGet]
        public async Task<ActionResult<List<Expense>>> GetExpenses(int tripId)
        {
            // 1. 確認有這趟旅程。
            if (!await _db.Trips.AnyAsync(t => t.Id == tripId))
            {
                return NotFound(new
                {
                    message = $"找不到編號為 {tripId} 的旅程"
                });
            }

            // 2. 找出這趟旅程的支出。
            var expenses = await _db.Expenses
                .Where(e => e.TripId == tripId)
                .ToListAsync();

            // 3. 把支出清單交回去。
            return Ok(expenses);
        }

        #endregion

        #region 新增支出

        [HttpPost]
        public async Task<ActionResult<Expense>> CreateExpense(
            int tripId,
            [FromBody] Expense expense)
        {
            // 1. 確認有這趟旅程。
            if (!await _db.Trips.AnyAsync(t => t.Id == tripId))
            {
                return NotFound(new
                {
                    message = $"找不到編號為 {tripId} 的旅程"
                });
            }

            // 2. 檢查支出說明有沒有填。
            if (string.IsNullOrWhiteSpace(expense.Description))
            {
                return BadRequest(new
                {
                    message = "支出說明不能空白"
                });
            }

            // 3. 檢查金額是不是大於 0。
            if (expense.Amount <= 0)
            {
                return BadRequest(new
                {
                    message = "支出金額必須大於 0"
                });
            }

            // 4. 確認付款人是這趟旅程的旅伴。
            bool payerExists = await _db.Participants.AnyAsync(
                p => p.TripId == tripId
                    && p.Id == expense.PaidByParticipantId);

            if (!payerExists)
            {
                return BadRequest(new
                {
                    message = "付款人必須是這趟旅程中存在的旅伴"
                });
            }

            // 5. 支出編號交給資料庫分配。
            expense.Id = 0;

            // 6. 使用網址傳入的旅程編號。
            expense.TripId = tripId;

            // 7. 告訴 EF Core，這筆資料要新增。
            _db.Expenses.Add(expense);

            // 8. 真正存進資料庫。
            await _db.SaveChangesAsync();

            // 9. 回傳新增成功，以及存好的資料。
            return StatusCode(201, expense);
        }

        #endregion

        #region 修改支出

        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateExpense(
            int tripId,
            int id,
            [FromBody] Expense updatedExpense)
        {
            // 1. 確認有這趟旅程。
            if (!await _db.Trips.AnyAsync(t => t.Id == tripId))
            {
                return NotFound(new
                {
                    message = $"找不到編號為 {tripId} 的旅程"
                });
            }

            // 2. 找出原本那筆支出。
            var expense = await _db.Expenses.FirstOrDefaultAsync(
                e => e.TripId == tripId && e.Id == id);

            if (expense == null)
            {
                return NotFound(new
                {
                    message = $"在旅程 {tripId} 中找不到編號 {id} 的支出"
                });
            }

            // 3. 檢查新的支出說明。
            if (string.IsNullOrWhiteSpace(updatedExpense.Description))
            {
                return BadRequest(new
                {
                    message = "支出說明不能空白"
                });
            }

            // 4. 檢查新的金額。
            if (updatedExpense.Amount <= 0)
            {
                return BadRequest(new
                {
                    message = "支出金額必須大於 0"
                });
            }

            // 5. 確認新的付款人是這趟旅程的旅伴。
            bool payerExists = await _db.Participants.AnyAsync(
                p => p.TripId == tripId
                    && p.Id == updatedExpense.PaidByParticipantId);

            if (!payerExists)
            {
                return BadRequest(new
                {
                    message = "付款人必須是這趟旅程中存在的旅伴"
                });
            }

            // 6. 把新資料填進原本的物件。
            expense.Description = updatedExpense.Description;
            expense.Amount = updatedExpense.Amount;
            expense.PaidByParticipantId = updatedExpense.PaidByParticipantId;

            // 7. 把修改存進資料庫。
            await _db.SaveChangesAsync();

            // 8. 回傳修改成功，沒有附帶資料。
            return NoContent();
        }

        #endregion

        #region 刪除支出

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteExpense(int tripId, int id)
        {
            // 1. 確認有這趟旅程。
            if (!await _db.Trips.AnyAsync(t => t.Id == tripId))
            {
                return NotFound(new
                {
                    message = $"找不到編號為 {tripId} 的旅程"
                });
            }

            // 2. 找出要刪除的支出。
            var expense = await _db.Expenses.FirstOrDefaultAsync(
                e => e.TripId == tripId && e.Id == id);

            if (expense == null)
            {
                return NotFound(new
                {
                    message = $"在旅程 {tripId} 中找不到編號 {id} 的支出"
                });
            }

            // 3. 告訴 EF Core，這筆資料要刪除。
            _db.Expenses.Remove(expense);

            // 4. 真正從資料庫刪除。
            await _db.SaveChangesAsync();

            // 5. 回傳刪除成功，沒有附帶資料。
            return NoContent();
        }

        #endregion
    }
}
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TravelSplitAPI.Data;
using TravelSplitAPI.Models; // 新增：使用 SplitBalance 類別

namespace TravelSplitAPI.Controllers
{
    [ApiController]
    [Route("api/trips/{tripId:int}/split")]
    public class SplitController : ControllerBase
    {
        private readonly TripSqlite _db;

        public SplitController(TripSqlite db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> GetSplit(int tripId)
        {
            var tripExists = await _db.Trips
                .AnyAsync(t => t.Id == tripId);

            if (!tripExists)
            {
                return NotFound(new
                {
                    message = $"找不到編號為 {tripId} 的旅程"
                });
            }

            var participants = await _db.Participants
                .Where(p => p.TripId == tripId)
                .ToListAsync();

            var expenses = await _db.Expenses
                .Where(e => e.TripId == tripId)
                .ToListAsync();

            if (participants.Count == 0)
            {
                return BadRequest(new
                {
                    message = "這趟旅程沒有旅伴，無法計算分帳"
                });
            }

            var totalAmount = expenses.Sum(e => e.Amount);
            var shareAmount = totalAmount / participants.Count;

            var payments = new List<object>();

            // 新增：記錄每個人尚未配對的餘額
            var balances = new List<SplitBalance>();

            foreach (var participant in participants)
            {
                var paidAmount = expenses
                    .Where(e => e.PaidByParticipantId == participant.Id)
                    .Sum(e => e.Amount);

                var balance = paidAmount - shareAmount;

                payments.Add(new
                {
                    participantId = participant.Id,
                    name = participant.Name,
                    paidAmount,
                    shareAmount,
                    balance
                });

                // 新增：將旅伴和餘額加入配對用的清單
                balances.Add(new SplitBalance
                {
                    ParticipantId = participant.Id,
                    Name = participant.Name,
                    Balance = balance
                });
            }

            // 新增：儲存「誰付給誰」的結果
            var transfers = new List<object>();

            // 新增：依序處理需要付錢的人
            foreach (var payer in balances.Where(b => b.Balance < 0))
            {
                // 只要付款人還有應付餘額，就繼續找收款人
                while (payer.Balance < 0)
                {
                    // 找一位還有應收餘額的旅伴
                    var receiver = balances
                        .FirstOrDefault(b => b.Balance > 0);

                    if (receiver == null)
                    {
                        break;
                    }

                    // 本次配對的原始金額，不能超過雙方剩餘餘額
                    var originalAmount = Math.Min(
                        -payer.Balance,
                        receiver.Balance
                    );

                    // 依你的規則，每筆付款金額無條件進位到整數元
                    var amount = Math.Ceiling(originalAmount);

                    transfers.Add(new
                    {
                        fromParticipantId = payer.ParticipantId,
                        fromName = payer.Name,
                        toParticipantId = receiver.ParticipantId,
                        toName = receiver.Name,
                        originalAmount,
                        amount
                    });

                    // 用原始金額更新餘額，繼續處理下一筆配對
                    payer.Balance += originalAmount;
                    receiver.Balance -= originalAmount;
                }
            }

            return Ok(new
            {
                tripId,
                totalAmount,
                payments,

                // 新增：回傳付款清單
                transfers
            });
        }
    }
}
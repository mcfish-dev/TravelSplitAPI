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
    [Route("api/trips/{tripId:int}/participants")]
    public class ParticipantsController : ControllerBase
    {
        private static readonly List<Participant> Participants =
            new List<Participant>
            {
                new Participant
                {
                    Id = 1,
                    TripId = 1,
                    Name = "小明"
                },
                new Participant
                {
                    Id = 2,
                    TripId = 1,
                    Name = "小華"
                },
                new Participant
                {
                    Id = 3,
                    TripId = 2,
                    Name = "小美"
                }
            };

        private readonly TripSqlite _db;

        // 接收 Program.cs 已註冊的 TripSqlite，供各方法查詢旅程。
        public ParticipantsController(TripSqlite db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<ActionResult<List<Participant>>> GetParticipants(int tripId)
        {
            // 等待 SQLite 確認旅程是否存在，再查詢該旅程的旅伴清單。
            if (!await _db.Trips.AnyAsync(t => t.Id == tripId))
            {
                return NotFound(new
                {
                    message = $"找不到編號為 {tripId} 的旅程"
                });
            }

            // 從 SQLite 查詢這趟旅程的旅伴。
            var participants = await _db.Participants
                .Where(p => p.TripId == tripId)
                .ToListAsync();

            return Ok(participants);
        }

        [HttpPost]
        public async Task<ActionResult<Participant>> CreateParticipant(
            int tripId,
            [FromBody] Participant participant)
        {
            // 把查詢編號與新增資料放在同一個交易中處理
            await using var transaction =
                await _db.Database.BeginTransactionAsync();

            if (!await _db.Trips.AnyAsync(t => t.Id == tripId))
            {
                return NotFound(new
                {
                    message = $"找不到編號為 {tripId} 的旅程"
                });
            }

            if (string.IsNullOrWhiteSpace(participant.Name))
            {
                return BadRequest(new
                {
                    message = "旅伴名稱不能空白"
                });
            }

            // 從資料庫查詢這趟旅程目前最大的旅伴編號
            var maxId = await _db.Participants
                .Where (p => p.TripId == tripId)
                .Select(p => (int?)p.Id)
                .MaxAsync();

            // 沒有旅伴時從 1 開始，否則使用最大編號 +1。
            participant.Id = (maxId ?? 0) + 1;

            // 所屬旅程以網址傳入的編號為準。
            participant.TripId = tripId;

            // 標記為待新增，再寫入資料庫。
            _db.Participants.Add(participant);
            await _db.SaveChangesAsync();

            // 確認這次交易完成。
            await transaction.CommitAsync();

            return CreatedAtAction(
                nameof(GetParticipant),
                new { tripId, id = participant.Id },
                participant);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<Participant>> GetParticipant(int tripId, int id)
        {
            // 單筆查詢也先檢查旅程，旅程刪除後就會回傳 404。
            if (!await _db.Trips.AnyAsync(t => t.Id == tripId))
            {
                return NotFound(new
                {
                    message = $"找不到編號為 {tripId} 的旅程"
                });
            }

            // 同時比對旅程編號與旅伴編號。
            var participant = Participants.FirstOrDefault(
                p => p.TripId == tripId && p.Id == id);

            if (participant == null)
            {
                return NotFound(new
                {
                    message = $"在旅程 {tripId} 中找不到編號 {id} 的旅伴"
                });
            }

            return Ok(participant);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> updateParticipant(
            int tripId,
            int id,
            [FromBody] Participant updatedParticipant)
        {
            if (!await _db.Trips.AnyAsync(t => t.Id == tripId))
            {
                return NotFound(new
                {
                    message = $"找不到編號為 {tripId} 的旅程"
                });
            }

            // 從 SQLite 找出這趟旅程中的指定旅伴。
            var participant = await _db.Participants.FirstOrDefaultAsync(
                p => p.TripId == tripId && p.Id == id);

            if (participant == null)
            {
                return NotFound(new
                {
                    message = $"在旅程 {tripId} 中找不到編號 {id} 的旅伴"
                });
            }

            if (string.IsNullOrWhiteSpace(updatedParticipant.Name))
            {
                return BadRequest(new
                {
                    message = "旅伴名稱不能空白"
                });
            }

            participant.Name = updatedParticipant.Name;

            // 將變更寫入 SQLite
            await _db.SaveChangesAsync();

            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteParticipant(int tripId, int id)
        {
            if (!await _db.Trips.AnyAsync(t => t.Id == tripId))
            {
                return NotFound(new
                {
                    message = $"找不到編號為 {tripId} 的旅程"
                });
            }

            // 同時比對旅程編號與旅伴編號。
            var participant = await _db.Participants.FirstOrDefaultAsync(
                p => p.TripId == tripId && p.Id == id);

            if (participant == null)
            {
                return NotFound(new
                {
                    message = $"在旅程 {tripId} 中找不到編號 {id} 的旅伴"
                });
            }

            // 標記為待刪除。
            _db.Participants.Remove(participant);

            // 實際從 SQLite 刪除。
            await _db.SaveChangesAsync();

            return NoContent();
        }
    }
}
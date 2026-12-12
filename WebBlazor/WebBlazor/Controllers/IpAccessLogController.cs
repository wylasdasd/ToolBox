using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;
using Tools.Models;

namespace WebBlazor.Controllers
{
    [Authorize(Roles = "Admin")]
    public class IpAccessLogController : ApiControllerBase
    {
        private readonly SqlSugarClient _db;

        public IpAccessLogController(SqlSugarClient db)
        {
            _db = db;
        }

        [HttpGet("/api/ip-access-log/top")]
        public ActionResult<List<IpAccessLog>> Top([FromQuery] int take = 50)
        {
            var logs = _db.Queryable<IpAccessLog>()
                .OrderByDescending(it => it.LogId)
                .Take(Math.Clamp(take, 1, 200))
                .ToList();
            return Ok(logs);
        }

        [HttpGet("/api/ip-access-log/page")]
        public ActionResult<List<IpAccessLog>> Page([FromQuery] int pageIndex = 1, [FromQuery] int pageSize = 10)
        {
            var logs = _db.Queryable<IpAccessLog>()
                .OrderByDescending(it => it.LogId)
                .ToPageList(Math.Max(pageIndex, 1), Math.Clamp(pageSize, 1, 100));
            return Ok(logs);
        }

        [HttpGet("/api/ip-access-log/today")]
        public ActionResult<List<IpAccessLog>> Today()
        {
            var today = DateTime.UtcNow.Date;
            var logs = _db.Queryable<IpAccessLog>()
                .Where(it => it.AccessTime.Date == today)
                .OrderByDescending(it => it.LogId)
                .ToList();
            return Ok(logs);
        }

        [HttpPost("/api/ip-access-log/delete-all")]
        public ActionResult<int> DeleteAll()
        {
            return Ok(_db.Deleteable<IpAccessLog>().ExecuteCommand());
        }
    }
}

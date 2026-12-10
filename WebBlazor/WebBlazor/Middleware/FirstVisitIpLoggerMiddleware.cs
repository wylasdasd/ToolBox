using Microsoft.AspNetCore.Components.Server.Circuits;
using SqlSugar;
using System.Net;
using Tools.Models;

namespace WebBlazor.Middleware
{
    public class FirstVisitIpLoggerMiddleware : IMiddleware
    {
        private const string SessionKey_IpLogged = "HasIpBeenLogged"; // Session 键，用于标记IP是否已记录
        private SqlSugarClient SqlSugarClient;

        public FirstVisitIpLoggerMiddleware(SqlSugarClient SqlSugarClient)
        {
            this.SqlSugarClient = SqlSugarClient;
        }

        public async Task InvokeAsync(HttpContext context, RequestDelegate next)
        {
            try
            {
                // 只有当请求是 Blazor SignalR 连接的起始请求时才检查
                // Blazor SignalR 的初始连接通常是形如 /_blazor 的请求
                // 或者更通用的做法是，检查是否是首次会话访问，而不仅仅是Blazor Hub
                // SignalR 连接路径通常以 "_blazor" 开头，但更可靠的判断是检查会话标记

                // 检查当前会话是否已经记录过IP
                // UseSession 确保了 HttpContext.Session 是可用的
                //if (context.se == null)
                {
                    // 这是当前会话的第一次请求 (或 Session 已过期)，尝试记录IP
                    string clientIp = GetClientIpAddress(context);

                    if (!string.IsNullOrEmpty(clientIp))
                    {
                        //// TODO: 在这里将 IP 地址存入数据库或日志文件
                        //SqlSugarClient SqlSugarClient = new SqlSugarClient(SqliteConfig.ConnectionSqliteConfig);
                        //// 例如：MyDatabaseService.LogIpAddress(clientIp, DateTime.UtcNow);
                        ////var _clientIp = HttpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
                        //var _userAgent = context.Request.Headers["User-Agent"].ToString();
                        //SqlSugarClient.Insertable<IpAccessLog>(new IpAccessLog { ClientIp = clientIp, UserAgent = _userAgent }).ExecuteCommand();
                        //// 设置 Session 标记，表示本次会话的IP已记录
                        ////context.Session.SetString(SessionKey_IpLogged, "true");
                    }
                }

                // 继续处理请求管道
                await next(context);
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        // 辅助方法：获取客户端IP地址
        private string GetClientIpAddress(HttpContext context)
        {
            var remoteIpAddress = context.Connection.RemoteIpAddress;

            // 检查 X-Forwarded-For 头，如果有反向代理
            if (context.Request.Headers.ContainsKey("X-Forwarded-For"))
            {
                var forwardedFor = context.Request.Headers["X-Forwarded-For"].ToString().Split(',').FirstOrDefault()?.Trim();
                if (!string.IsNullOrEmpty(forwardedFor) && IPAddress.TryParse(forwardedFor, out var parsedIp))
                {
                    remoteIpAddress = parsedIp;
                }
            }
            return remoteIpAddress?.ToString();
        }
    }

    public class MyCircuitHandler : CircuitHandler
    {
        private SqlSugarClient sqlSugarClient;
        private IHttpContextAccessor httpContextAccessor;

        public MyCircuitHandler(SqlSugarClient sqlSugarClient, IHttpContextAccessor _httpContextAccessor)
        {
            this.sqlSugarClient = sqlSugarClient; httpContextAccessor = _httpContextAccessor;
        }

        // 用于跟踪活动连接，如果你需要统计或管理所有连接
        private static HashSet<Circuit> _activeCircuits = new HashSet<Circuit>();

        // 电路连接建立时
        public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
        {
            var _clientIp = httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
            var _userAgent = httpContextAccessor.HttpContext.Request.Headers["User-Agent"].ToString();
            //sqlSugarClient.Insertable<IpAccessLog>(new IpAccessLog { ClientIp = _clientIp, UserAgent = _userAgent }).ExecuteCommand();

            Console.WriteLine($"Circuit opened: {circuit.Id}");
            _activeCircuits.Add(circuit);
            return Task.CompletedTask;
        }

        public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken)
        {
            // 电路连接关闭时（用户关闭浏览器、网络中断等）
            Console.WriteLine($"Circuit closed: {circuit.Id}");
            _activeCircuits.Remove(circuit);
            return Task.CompletedTask;
        }

        public override Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
        {
            // 连接恢复（从中断状态重新连接成功）
            Console.WriteLine($"Connection UP for circuit: {circuit.Id}");
            return Task.CompletedTask;
        }

        public override Task OnConnectionDownAsync(Circuit circuit, CancellationToken cancellationToken)
        {
            // 连接中断（短暂断开，可能正在尝试重新连接）
            Console.WriteLine($"Connection DOWN for circuit: {circuit.Id}");
            return Task.CompletedTask;
        }

        // 你可以添加其他方法来获取当前活动连接的数量等
        public static int GetActiveCircuitCount() => _activeCircuits.Count;
    }
}
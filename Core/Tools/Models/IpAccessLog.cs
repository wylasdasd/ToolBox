using SqlSugar; // 用于数据库映射（可选，但推荐用于ORM）
using System.ComponentModel.DataAnnotations; // 用于数据注解（可选，但推荐用于ORM）
using System.Net; // 用于 IPAddress 类

namespace Tools.Models
{
    // 建议将这个类放在一个单独的 "Models" 或 "Entities" 文件夹中

    public class IpAccessLog
    {
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public int LogId { get; set; }

        [Required]
        public string ClientIp { get; set; }

        // 记录访问时间
        public DateTime AccessTime { get; set; } = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Shanghai")); // 默认使用 UTC 时间

        // 用户代理字符串（例如浏览器信息）
        [MaxLength(255)]
        [SugarColumn(IsNullable = true)]
        public string? UserAgent { get; set; } // Nullable string in C# 8+

        // 请求的路径
        [MaxLength(255)]
        [SugarColumn(IsNullable = true)]
        public string? RequestPath { get; set; } = "";

        // 如果您的应用程序有用户系统，可以记录关联的用户ID
        public int? UserId { get; set; } = 0; // 可空类型

        // 构造函数（可选，但方便初始化）
        public IpAccessLog(string clientIp, string? userAgent = null, string? requestPath = null, int? userId = null)
        {
            ClientIp = clientIp;
            UserAgent = userAgent;
            RequestPath = requestPath;
            UserId = userId;
        }

        // 无参构造函数，为了兼容某些 ORM（如 Entity Framework Core）
        public IpAccessLog()
        { }

        // 辅助方法：将 IPAddress 对象转换为字符串，方便赋值
        public void SetClientIp(IPAddress ipAddress)
        {
            ClientIp = ipAddress.ToString();
        }
    }
}
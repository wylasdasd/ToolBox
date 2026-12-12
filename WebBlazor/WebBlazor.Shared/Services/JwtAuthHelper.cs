using System.Text;
using System.Text.Json;

namespace WebBlazor.Shared.Services
{
    /// <summary>
    /// 客户端 JWT 校验（不验证签名，仅读 exp 判断本地会话是否过期）。
    /// </summary>
    public static class JwtAuthHelper
    {
        public static bool IsTokenValid(string? token)
        {
            var exp = TryGetExpirationUtc(token);
            return exp.HasValue && exp.Value > DateTime.UtcNow;
        }

        public static TimeSpan GetRemainingLifetime(string? token, TimeSpan fallback)
        {
            var exp = TryGetExpirationUtc(token);
            if (!exp.HasValue)
                return fallback;

            var remaining = exp.Value - DateTime.UtcNow;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        private static DateTime? TryGetExpirationUtc(string? token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return null;

            var parts = token.Split('.');
            if (parts.Length < 2)
                return null;

            try
            {
                var payload = parts[1]
                    .Replace('-', '+')
                    .Replace('_', '/');
                payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');

                using var doc = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload)));
                if (!doc.RootElement.TryGetProperty("exp", out var expElement))
                    return null;

                return DateTimeOffset.FromUnixTimeSeconds(expElement.GetInt64()).UtcDateTime;
            }
            catch
            {
                return null;
            }
        }
    }
}

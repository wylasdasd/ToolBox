using Serilog;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace WebBlazor.Shared.Services
{
    public abstract class Request
    {
        protected HttpClient client;

        /// <summary>401 时触发（由 RequestService 注入）。</summary>
        protected Func<Task>? OnUnauthorizedAsync { get; set; }

        public Request(HttpClient client)
        {
            this.client = client;
        }

        protected async Task NotifyUnauthorizedIfNeededAsync(HttpStatusCode statusCode)
        {
            if (statusCode == HttpStatusCode.Unauthorized && OnUnauthorizedAsync != null)
                await OnUnauthorizedAsync();
        }

        public async Task<RetResponse<M>> NewPostAsJsonAsync<T, M>(string path, T para) where M : class
        {
            await AddHeader();
            HttpResponseMessage res;
            try
            {
                res = await client.PostAsJsonAsync(BuildRequestPath(path), para);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "POST {Path} 请求异常", path);
                return new RetResponse<M>() { StatusCode = 0, Message = ex.Message };
            }

            if (!res.IsSuccessStatusCode)
            {
                var body = await res.Content.ReadAsStringAsync();
                Log.Error("POST {Path} 失败 {StatusCode}: {Body}", path, res.StatusCode, body);
                await NotifyUnauthorizedIfNeededAsync(res.StatusCode);
                return new RetResponse<M>() { StatusCode = res.StatusCode, Message = body };
            }

            return await ReadJsonRetResponseAsync<M>(res, path, "POST");
        }

        public async Task<RetResponse<string>> NewPost<T>(string path, T para)
        {
            await AddHeader();
            HttpResponseMessage res;
            try
            {
                res = await client.PostAsJsonAsync(BuildRequestPath(path), para);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "POST {Path} 请求异常", path);
                return new RetResponse<string>() { StatusCode = 0, Message = ex.Message };
            }

            if (!res.IsSuccessStatusCode)
            {
                var body = await res.Content.ReadAsStringAsync();
                Log.Error("POST {Path} 失败 {StatusCode}: {Body}", path, res.StatusCode, body);
                await NotifyUnauthorizedIfNeededAsync(res.StatusCode);
                return new RetResponse<string>() { StatusCode = res.StatusCode, Message = body };
            }

            var ret = await ReadStringResponseAsync(res);
            return new RetResponse<string>() { StatusCode = res.StatusCode, Data = ret };
        }

        public async Task<RetResponse<M>> NewGetAsync<M>(string path) where M : class
        {
            await AddHeader();
            HttpResponseMessage res;
            try
            {
                res = await client.GetAsync(BuildRequestPath(path));
            }
            catch (Exception ex)
            {
                Log.Error(ex, "GET {Path} 请求异常", path);
                return new RetResponse<M>() { StatusCode = 0, Message = ex.Message };
            }

            if (!res.IsSuccessStatusCode)
            {
                var body = await res.Content.ReadAsStringAsync();
                Log.Error("GET {Path} 失败 {StatusCode}: {Body}", path, res.StatusCode, body);
                await NotifyUnauthorizedIfNeededAsync(res.StatusCode);
                return new RetResponse<M>() { StatusCode = res.StatusCode, Message = body };
            }

            return await ReadJsonRetResponseAsync<M>(res, path, "GET");
        }

        public async Task<RetResponse<string>> NewGetAsync(string path)
        {
            await AddHeader();
            HttpResponseMessage res;
            try
            {
                res = await client.GetAsync(BuildRequestPath(path));
            }
            catch (Exception ex)
            {
                Log.Error(ex, "GET {Path} 请求异常", path);
                return new RetResponse<string>() { StatusCode = 0, Message = ex.Message };
            }

            if (!res.IsSuccessStatusCode)
            {
                var body = await res.Content.ReadAsStringAsync();
                Log.Error("GET {Path} 失败 {StatusCode}: {Body}", path, res.StatusCode, body);
                await NotifyUnauthorizedIfNeededAsync(res.StatusCode);
                return new RetResponse<string>() { StatusCode = res.StatusCode, Message = body };
            }

            var ret = await ReadStringResponseAsync(res);
            return new RetResponse<string>() { StatusCode = res.StatusCode, Data = ret };
        }

        /// <summary>
        /// 返回 HttpClient 可用的请求路径。以 / 开头的 API 路径在 Windows 上不能被 Uri.TryCreate 当作绝对 URL 解析（会误判为 file:///）。
        /// </summary>
        protected string BuildRequestPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("API path 不能为空", nameof(path));

            path = path.Trim();

            if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return path;

            if (client.BaseAddress == null)
                throw new InvalidOperationException("HttpClient BaseAddress 未配置，无法请求 " + path);

            var scheme = client.BaseAddress.Scheme;
            if (scheme != Uri.UriSchemeHttp && scheme != Uri.UriSchemeHttps)
                throw new InvalidOperationException(
                    $"HttpClient BaseAddress 无效 ({client.BaseAddress})，请通过 http(s) 访问应用。");

            return path.TrimStart('/');
        }

        private static readonly JsonSerializerOptions JsonReadOptions = new()
        {
            PropertyNameCaseInsensitive = true,
        };

        protected static async Task<RetResponse<M>> ReadJsonRetResponseAsync<M>(
            HttpResponseMessage res, string path, string method) where M : class
        {
            if (res.StatusCode == HttpStatusCode.NoContent)
            {
                Log.Warning("{Method} {Path} 响应无内容 (204)", method, path);
                return new RetResponse<M> { StatusCode = HttpStatusCode.NotFound, Message = "响应体为空" };
            }

            var body = await res.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(body))
            {
                Log.Warning("{Method} {Path} 响应体为空", method, path);
                return new RetResponse<M> { StatusCode = HttpStatusCode.NotFound, Message = "响应体为空" };
            }

            try
            {
                var ret = JsonSerializer.Deserialize<M>(body, JsonReadOptions);
                return new RetResponse<M> { StatusCode = res.StatusCode, Data = ret };
            }
            catch (JsonException ex)
            {
                var preview = body.Length > 256 ? body[..256] : body;
                Log.Error(ex, "{Method} {Path} JSON 解析失败: {BodyPreview}", method, path, preview);
                return new RetResponse<M> { StatusCode = HttpStatusCode.UnprocessableEntity, Message = ex.Message };
            }
        }

        protected static async Task<string?> ReadStringResponseAsync(HttpResponseMessage res)
        {
            var contentType = res.Content.Headers.ContentType?.MediaType;
            if (contentType != null && contentType.Contains("json", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    return await res.Content.ReadFromJsonAsync<string>();
                }
                catch (Exception ex)
                {
                    Log.Warning(ex, "JSON 字符串响应解析失败，尝试按纯文本读取");
                }
            }

            var text = (await res.Content.ReadAsStringAsync()).Trim();
            if (text.Length >= 2 && text.StartsWith('"') && text.EndsWith('"'))
                text = text[1..^1];

            return text;
        }

        public virtual async Task AddHeader()
        {
        }
    }

    public class RetResponse<T>
    {
        public HttpStatusCode StatusCode { get; set; }

        private string message;

        public string Message
        {
            get
            {
                if (string.IsNullOrEmpty(message))
                {
                    switch (StatusCode)
                    {
                        // 1xx Informational (信息)
                        case HttpStatusCode.Continue: return "继续";
                        case HttpStatusCode.SwitchingProtocols: return "协议切换";
                        case HttpStatusCode.Processing: return "处理中"; // WebDAV

                        // 2xx Success (成功)
                        case HttpStatusCode.OK: return "请求成功";
                        case HttpStatusCode.Created: return "已创建";
                        case HttpStatusCode.Accepted: return "已接受";
                        case HttpStatusCode.NonAuthoritativeInformation: return "非授权信息";
                        case HttpStatusCode.NoContent: return "无内容";
                        case HttpStatusCode.ResetContent: return "重置内容";
                        case HttpStatusCode.PartialContent: return "部分内容";
                        case HttpStatusCode.MultiStatus: return "多状态"; // WebDAV
                        case HttpStatusCode.AlreadyReported: return "已报告"; // WebDAV
                        case HttpStatusCode.IMUsed: return "IM 已使用"; // HTTP Delta encoding

                        // 3xx Redirection (重定向)
                        case HttpStatusCode.MultipleChoices: return "多种选择";
                        case HttpStatusCode.MovedPermanently: return "永久移动";
                        case HttpStatusCode.Found: return "已找到"; // 以前叫 Moved Temporarily
                        case HttpStatusCode.SeeOther: return "参见其他";
                        case HttpStatusCode.NotModified: return "未修改";
                        case HttpStatusCode.UseProxy: return "使用代理";
                        // case HttpStatusCode.Unused: return "未使用"; // HTTP/1.0 废弃
                        case HttpStatusCode.TemporaryRedirect: return "临时重定向";
                        case HttpStatusCode.PermanentRedirect: return "永久重定向";

                        // 4xx Client Error (客户端错误)
                        case HttpStatusCode.BadRequest: return "请求无效"; // 客户端发送的请求有语法错误或无效参数
                        case HttpStatusCode.Unauthorized: return "未授权"; // 需要身份验证
                        case HttpStatusCode.PaymentRequired: return "需要付款"; // 支付相关，不常用
                        case HttpStatusCode.Forbidden: return "禁止访问"; // 服务器拒绝请求，可能权限不足
                        case HttpStatusCode.NotFound: return "未找到资源"; // 请求的资源不存在
                        case HttpStatusCode.MethodNotAllowed: return "方法不允许"; // 请求方法不允许
                        case HttpStatusCode.NotAcceptable: return "不可接受";
                        case HttpStatusCode.ProxyAuthenticationRequired: return "需要代理身份验证";
                        case HttpStatusCode.RequestTimeout: return "请求超时";
                        case HttpStatusCode.Conflict: return "冲突"; // 请求与当前资源状态冲突
                        case HttpStatusCode.Gone: return "已失效"; // 资源已永久删除
                        case HttpStatusCode.LengthRequired: return "需要内容长度";
                        case HttpStatusCode.PreconditionFailed: return "先决条件失败";
                        case HttpStatusCode.RequestEntityTooLarge: return "请求实体过大";
                        case HttpStatusCode.RequestUriTooLong: return "请求URI过长";
                        case HttpStatusCode.UnsupportedMediaType: return "不支持的媒体类型";
                        case HttpStatusCode.RequestedRangeNotSatisfiable: return "请求范围不满足";
                        case HttpStatusCode.ExpectationFailed: return "期望失败";
                        case HttpStatusCode.MisdirectedRequest: return "请求重定向"; // HTTP/2
                        case HttpStatusCode.UnprocessableEntity: return "不可处理的实体"; // WebDAV，通常用于验证错误
                        case HttpStatusCode.Locked: return "已锁定"; // WebDAV
                        case HttpStatusCode.FailedDependency: return "依赖失败"; // WebDAV
                        case HttpStatusCode.UpgradeRequired: return "需要升级";
                        case HttpStatusCode.PreconditionRequired: return "需要先决条件";
                        case HttpStatusCode.TooManyRequests: return "请求过多"; // 超出速率限制
                        case HttpStatusCode.RequestHeaderFieldsTooLarge: return "请求头字段过大";
                        case HttpStatusCode.UnavailableForLegalReasons: return "因法律原因不可用";

                        // 5xx Server Error (服务器错误)
                        case HttpStatusCode.InternalServerError: return "服务器内部错误"; // 最常见的服务器错误
                        case HttpStatusCode.NotImplemented: return "未实现"; // 服务器不支持请求的功能
                        case HttpStatusCode.BadGateway: return "网关错误"; // 网关或代理服务器从上游服务器收到无效响应
                        case HttpStatusCode.ServiceUnavailable: return "服务不可用"; // 服务器当前无法处理请求，通常是过载或维护
                        case HttpStatusCode.GatewayTimeout: return "网关超时"; // 网关或代理服务器没有及时从上游服务器收到响应
                        case HttpStatusCode.HttpVersionNotSupported: return "HTTP 版本不支持";
                        case HttpStatusCode.VariantAlsoNegotiates: return "变体也协商";
                        case HttpStatusCode.InsufficientStorage: return "存储空间不足"; // WebDAV
                        case HttpStatusCode.LoopDetected: return "检测到循环"; // WebDAV
                        case HttpStatusCode.NotExtended: return "未扩展"; // HTTP Delta encoding
                        case HttpStatusCode.NetworkAuthenticationRequired: return "需要网络认证";

                        default:
                            return "未知状态码"; // 对于未列出的状态码
                    }
                }

                return message;
            }

            set { message = value; }
        }

        public T Data { get; set; }
        public bool IsSuccess => (int)StatusCode >= 200 && (int)StatusCode < 300;

        public string ToString()
        {
            return $"Code: {StatusCode}, Message: {Message}, Data: {Data}";
        }
    }

    public class RequestPara<T>
    {
        public T Data { get; set; }

        public string Token { get; set; }
    }
}
using System.Net.Http.Headers; // 用于 AuthorizationHeaderValue
using System.Text; // 用于 Basic 认证 base64 编码

namespace Tools.Web
{
    public class WebDav
    {
        private readonly HttpClient _httpClient;
        private readonly string _baseWebDavUrl; // WebDAV 服务器的基地址 (例如: "http://your-webdav-server.com/webdav/")
        private readonly string? _username; // 可选的用户名
        private readonly string? _password; // 可选的密码

        // 构造函数，传入 HttpClient 实例和 WebDAV 基地址，以及可选的认证信息
        public WebDav(HttpClient httpClient, string baseWebDavUrl, string? username = null, string? password = null)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _baseWebDavUrl = baseWebDavUrl?.TrimEnd('/') + "/" ?? throw new ArgumentNullException(nameof(baseWebDavUrl));

            _username = username;
            _password = password;

            // 设置默认的认证头，如果提供了用户名和密码
            if (!string.IsNullOrEmpty(_username) && !string.IsNullOrEmpty(_password))
            {
                // Basic 认证示例
                var byteArray = Encoding.ASCII.GetBytes($"{_username}:{_password}");
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));
            }
        }

        /// <summary>
        /// 上传文件到 WebDAV 服务器
        /// </summary>
        /// <param name="localFilePath">本地文件的完整路径</param>
        /// <param name="remoteRelativePath">WebDAV 上的目标相对路径及文件名 (例如: "documents/my_file.txt")</param>
        /// <param name="mimeType">文件的 MIME 类型 (例如: "text/plain", "application/pdf")</param>
        /// <returns>上传是否成功</returns>
        public async Task<bool> UploadFileAsync(string localFilePath, string remoteRelativePath, string mimeType)
        {
            if (!File.Exists(localFilePath))
            {
                Console.WriteLine($"错误: 本地文件不存在 -> {localFilePath}");
                return false;
            }

            // 构建完整的 WebDAV 目标 URL
            var remoteFullUrl = new Uri(_baseWebDavUrl + remoteRelativePath);

            // 使用 using 确保 FileStream 在完成后被释放
            using (var fileStream = new FileStream(localFilePath, FileMode.Open, FileAccess.Read))
            {
                // 创建 HttpContent 来包装文件流
                using (var streamContent = new StreamContent(fileStream))
                {
                    // 设置 Content-Type 头
                    streamContent.Headers.ContentType = new MediaTypeHeaderValue(mimeType);

                    // 创建 PUT 请求消息
                    using (var request = new HttpRequestMessage(HttpMethod.Put, remoteFullUrl))
                    {
                        request.Content = streamContent;

                        try
                        {
                            // 发送请求
                            using (var response = await _httpClient.SendAsync(request))
                            {
                                // 检查响应状态码
                                if (response.IsSuccessStatusCode)
                                {
                                    Console.WriteLine($"成功上传文件: {localFilePath} -> {remoteFullUrl}");
                                    return true;
                                }
                                else
                                {
                                    Console.WriteLine($"上传文件失败: {localFilePath} -> {remoteFullUrl}");
                                    Console.WriteLine($"状态码: {(int)response.StatusCode} {response.ReasonPhrase}");
                                    // 可以读取响应体获取更详细的错误信息
                                    // string errorBody = await response.Content.ReadAsStringAsync();
                                    // Console.WriteLine($"响应体: {errorBody}");
                                    return false;
                                }
                            }
                        }
                        catch (HttpRequestException ex)
                        {
                            Console.WriteLine($"HTTP 请求异常: {ex.Message}");
                            return false;
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"发生未知错误: {ex.Message}");
                            return false;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 创建 WebDAV 目录 (使用 MKCOL 方法)
        /// </summary>
        /// <param name="remoteDirectoryPath">WebDAV 上的目标目录相对路径 (例如: "documents/subdir/")</param>
        /// <returns>创建是否成功或已存在</returns>
        public async Task<bool> CreateDirectoryAsync(string remoteDirectoryPath)
        {
            // 确保路径以 '/' 结尾，表示目录
            if (!remoteDirectoryPath.EndsWith("/"))
            {
                remoteDirectoryPath += "/";
            }

            var remoteFullUrl = new Uri(_baseWebDavUrl + remoteDirectoryPath);

            // WebDAV MKCOL 方法通常没有请求体
            var request = new HttpRequestMessage(new HttpMethod("MKCOL"), remoteFullUrl);

            try
            {
                using (var response = await _httpClient.SendAsync(request))
                {
                    if (response.IsSuccessStatusCode || response.StatusCode == System.Net.HttpStatusCode.MethodNotAllowed)
                    {
                        // 2xx 表示成功创建
                        // 405 MethodNotAllowed 经常表示目录已经存在 (WebDAV 服务器行为不同)
                        if (response.StatusCode != System.Net.HttpStatusCode.MethodNotAllowed)
                            Console.WriteLine($"成功创建或目录已存在: {remoteFullUrl}");
                        else
                            Console.WriteLine($"目录已存在 (收到 405): {remoteFullUrl}");

                        return true;
                    }
                    else if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
                    {
                        // 409 Conflict 也可能表示父目录不存在，或者目录已存在（取决于服务器）
                        Console.WriteLine($"创建目录失败 (可能父目录不存在或目录已存在): {remoteFullUrl}");
                        return false; // 需要进一步处理或先创建父目录
                    }
                    else
                    {
                        Console.WriteLine($"创建目录失败: {remoteFullUrl}");
                        Console.WriteLine($"状态码: {(int)response.StatusCode} {response.ReasonPhrase}");
                        // string errorBody = await response.Content.ReadAsStringAsync();
                        // Console.WriteLine($"响应体: {errorBody}");
                        return false;
                    }
                }
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"HTTP 请求异常 (MKCOL): {ex.Message}");
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"发生未知错误 (MKCOL): {ex.Message}");
                return false;
            }
        }
    }
}
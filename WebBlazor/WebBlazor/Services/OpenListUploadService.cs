using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace WebBlazor.Services
{
    public class OpenListUploadService
    {
        private const int MaxVerifyAttempts = 5;

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly OpenListSettingsService _settings;

        public OpenListUploadService(IHttpClientFactory httpClientFactory, OpenListSettingsService settings)
        {
            _httpClientFactory = httpClientFactory;
            _settings = settings;
        }

        private OpenListOptions Options => _settings.GetOptions();

        public async Task<string> UploadFileAsync(
            string localFilePath,
            string? remoteFileName = null,
            CancellationToken cancellationToken = default)
        {
            if (!Options.IsConfigured)
                throw new InvalidOperationException("OpenList 未配置，请设置 OpenList:BaseUrl、Token、RemoteDirectory。");

            if (string.IsNullOrWhiteSpace(localFilePath) || !File.Exists(localFilePath))
                throw new FileNotFoundException("本地文件不存在。", localFilePath);

            var fileInfo = new FileInfo(localFilePath);
            if (fileInfo.Length <= 0)
                throw new InvalidOperationException("本地文件为空。");

            var fileName = string.IsNullOrWhiteSpace(remoteFileName)
                ? fileInfo.Name
                : remoteFileName.Trim();

            var remoteDirectory = Options.NormalizedRemoteDirectory;
            await CreateDirectoryAsync(remoteDirectory, cancellationToken);

            var remoteFilePath = OpenListOptions.CombineRemotePath(remoteDirectory, fileName);
            await UploadFileToPathAsync(localFilePath, remoteFilePath, cancellationToken);
            await VerifyRemoteFileSizeWithRetryAsync(remoteFilePath, fileInfo.Length, cancellationToken);

            return remoteFilePath;
        }

        public Task<IReadOnlyList<OpenListRemoteItem>> ListRemoteItemsAsync(
            string? remotePath = null,
            CancellationToken cancellationToken = default)
        {
            if (!Options.IsConfigured)
                throw new InvalidOperationException("OpenList 未配置，请设置 OpenList:BaseUrl、Token、RemoteDirectory。");

            var targetPath = string.IsNullOrWhiteSpace(remotePath)
                ? Options.NormalizedRemoteDirectory
                : OpenListOptions.NormalizeDirectory(remotePath);

            return ListDirectoryItemsAsync(targetPath, cancellationToken);
        }

        public async Task<string> ResolveRemoteDatabasePathAsync(
            string? remotePath,
            string? fileName,
            bool latest,
            CancellationToken cancellationToken = default)
        {
            if (!string.IsNullOrWhiteSpace(remotePath))
                return OpenListOptions.NormalizeDirectory(remotePath.Trim());

            if (!string.IsNullOrWhiteSpace(fileName))
            {
                return OpenListOptions.CombineRemotePath(
                    Options.NormalizedRemoteDirectory,
                    fileName.Trim());
            }

            if (!latest)
                throw new InvalidOperationException("请指定 remotePath、fileName，或设置 latest=true 自动选择最新备份。");

            var items = await ListRemoteItemsAsync(cancellationToken: cancellationToken);
            var latestDb = items
                .Where(item => !item.IsDir && item.Name.EndsWith(".db", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();

            if (latestDb == null)
                throw new InvalidOperationException("远端备份目录中未找到 .db 文件。");

            return latestDb.Path;
        }

        public async Task<long> DownloadFileToPathAsync(
            string remotePath,
            string localFilePath,
            CancellationToken cancellationToken = default)
        {
            if (!Options.IsConfigured)
                throw new InvalidOperationException("OpenList 未配置，请设置 OpenList:BaseUrl、Token、RemoteDirectory。");

            if (string.IsNullOrWhiteSpace(remotePath))
                throw new InvalidOperationException("远端文件路径不能为空。");

            if (string.IsNullOrWhiteSpace(localFilePath))
                throw new InvalidOperationException("本地文件路径不能为空。");

            var localDirectory = Path.GetDirectoryName(localFilePath);
            if (!string.IsNullOrWhiteSpace(localDirectory))
                Directory.CreateDirectory(localDirectory);

            using var metadataRequest = new HttpRequestMessage(HttpMethod.Post, $"{Options.NormalizedBaseUrl}/api/fs/get");
            metadataRequest.Headers.TryAddWithoutValidation("Authorization", Options.Token);
            metadataRequest.Content = JsonContent.Create(new { path = remotePath });

            using var metadataResponse = await CreateApiClient().SendAsync(metadataRequest, cancellationToken);
            var metadataBody = await metadataResponse.Content.ReadAsStringAsync(cancellationToken);
            if (!metadataResponse.IsSuccessStatusCode)
                throw new InvalidOperationException(GetErrorMessage(metadataBody, $"获取远端文件信息失败，HTTP {(int)metadataResponse.StatusCode}。"));

            using var metadataDocument = JsonDocument.Parse(metadataBody);
            var downloadUrl = GetDownloadUrl(metadataDocument);
            if (string.IsNullOrWhiteSpace(downloadUrl))
                throw new InvalidOperationException("OpenList 未返回可下载地址。");

            using var response = await SendDownloadRequestAsync(downloadUrl, cancellationToken);
            await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using var fileStream = File.Create(localFilePath);

            var buffer = new byte[81_920];
            long totalRead = 0;
            int read;
            while ((read = await responseStream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken)) > 0)
            {
                await fileStream.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                totalRead += read;
            }

            if (totalRead <= 0)
                throw new InvalidOperationException("下载的文件为空。");

            return totalRead;
        }

        private async Task CreateDirectoryAsync(string remoteDirectoryPath, CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{Options.NormalizedBaseUrl}/api/fs/mkdir");
            request.Headers.TryAddWithoutValidation("Authorization", Options.Token);
            request.Content = JsonContent.Create(new { path = remoteDirectoryPath });

            using var response = await CreateApiClient().SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException(GetErrorMessage(body, $"创建远端目录失败，HTTP {(int)response.StatusCode}。"));

            var apiMessage = GetApiMessage(body);
            if (!string.IsNullOrWhiteSpace(apiMessage) &&
                !apiMessage.Equals("success", StringComparison.OrdinalIgnoreCase) &&
                !apiMessage.Equals("ok", StringComparison.OrdinalIgnoreCase) &&
                !apiMessage.Contains("exist", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(apiMessage);
            }
        }

        private async Task UploadFileToPathAsync(string localFilePath, string remoteFilePath, CancellationToken cancellationToken)
        {
            const int maxAttempts = 3;
            Exception? lastError = null;
            var expectedSize = new FileInfo(localFilePath).Length;

            for (var attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    await using var sourceStream = File.OpenRead(localFilePath);
                    var encodedRemoteFilePath = EncodeRemotePath(remoteFilePath);

                    using var request = new HttpRequestMessage(HttpMethod.Put, $"{Options.NormalizedBaseUrl}/api/fs/put");
                    request.Headers.TryAddWithoutValidation("Authorization", Options.Token);
                    request.Headers.TryAddWithoutValidation("File-Path", encodedRemoteFilePath);

                    var streamContent = new StreamContent(sourceStream);
                    streamContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                    streamContent.Headers.ContentLength = expectedSize;
                    request.Content = streamContent;

                    using var response = await CreateUploadClient().SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                    var body = await response.Content.ReadAsStringAsync(cancellationToken);

                    if (!response.IsSuccessStatusCode)
                        throw new InvalidOperationException(GetErrorMessage(body, $"上传失败，HTTP {(int)response.StatusCode}。"));

                    var apiMessage = GetApiMessage(body);
                    if (!string.IsNullOrWhiteSpace(apiMessage) &&
                        !apiMessage.Equals("success", StringComparison.OrdinalIgnoreCase) &&
                        !apiMessage.Equals("ok", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException(apiMessage);
                    }

                    return;
                }
                catch (Exception ex) when (attempt < maxAttempts && IsRetryableUploadException(ex))
                {
                    lastError = ex;
                    await Task.Delay(TimeSpan.FromMilliseconds(400 * attempt), cancellationToken);
                }
            }

            throw lastError ?? new InvalidOperationException("上传失败。");
        }

        private async Task VerifyRemoteFileSizeWithRetryAsync(string remoteFilePath, long expectedSize, CancellationToken cancellationToken)
        {
            Exception? lastError = null;

            for (var attempt = 1; attempt <= MaxVerifyAttempts; attempt++)
            {
                try
                {
                    await VerifyRemoteFileSizeAsync(remoteFilePath, expectedSize, cancellationToken);
                    return;
                }
                catch (InvalidOperationException ex)
                {
                    lastError = ex;
                    if (attempt >= MaxVerifyAttempts)
                        break;

                    await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
                }
            }

            throw lastError ?? new InvalidOperationException("上传校验失败。");
        }

        private async Task VerifyRemoteFileSizeAsync(string remoteFilePath, long expectedSize, CancellationToken cancellationToken)
        {
            var parentPath = GetRemoteParentPath(remoteFilePath);
            var fileName = GetRemoteFileName(remoteFilePath);
            var items = await ListDirectoryItemsAsync(parentPath, cancellationToken);
            var remoteItem = items.FirstOrDefault(item =>
                !item.IsDir && item.Name.Equals(fileName, StringComparison.OrdinalIgnoreCase));

            if (remoteItem == null)
                throw new InvalidOperationException("上传完成，但远端未找到文件。");

            if (remoteItem.Size != expectedSize)
            {
                throw new InvalidOperationException(
                    $"上传大小不一致。本地 {expectedSize} 字节，远端 {remoteItem.Size} 字节。");
            }
        }

        private async Task<IReadOnlyList<OpenListRemoteItem>> ListDirectoryItemsAsync(string remotePath, CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{Options.NormalizedBaseUrl}/api/fs/list");
            request.Headers.TryAddWithoutValidation("Authorization", Options.Token);
            request.Content = JsonContent.Create(new
            {
                path = remotePath,
                password = string.Empty,
                page = 1,
                per_page = 0,
                refresh = false
            });

            using var response = await CreateApiClient().SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException(GetErrorMessage(body, $"列出远端目录失败，HTTP {(int)response.StatusCode}。"));

            using var document = JsonDocument.Parse(body);
            if (!document.RootElement.TryGetProperty("data", out var dataElement) ||
                !dataElement.TryGetProperty("content", out var contentElement) ||
                contentElement.ValueKind != JsonValueKind.Array)
            {
                return Array.Empty<OpenListRemoteItem>();
            }

            var items = new List<OpenListRemoteItem>();
            foreach (var itemElement in contentElement.EnumerateArray())
            {
                var name = itemElement.TryGetProperty("name", out var nameElement)
                    ? nameElement.GetString() ?? string.Empty
                    : string.Empty;
                if (string.IsNullOrWhiteSpace(name))
                    continue;

                var isDir = itemElement.TryGetProperty("is_dir", out var isDirElement) && isDirElement.GetBoolean();
                var size = itemElement.TryGetProperty("size", out var sizeElement) ? sizeElement.GetInt64() : 0L;
                items.Add(new OpenListRemoteItem
                {
                    Name = name,
                    Path = OpenListOptions.CombineRemotePath(remotePath, name),
                    Size = size,
                    IsDir = isDir
                });
            }

            return items;
        }

        private HttpClient CreateApiClient() => _httpClientFactory.CreateClient("OpenList");

        private HttpClient CreateUploadClient() => _httpClientFactory.CreateClient("OpenListUpload");

        private static string EncodeRemotePath(string remotePath)
        {
            return string.Join("/", remotePath
                .Split('/', StringSplitOptions.None)
                .Select(WebUtility.UrlEncode));
        }

        private static string GetRemoteParentPath(string remotePath)
        {
            var normalized = remotePath.Replace('\\', '/').TrimEnd('/');
            var lastSlash = normalized.LastIndexOf('/');
            return lastSlash <= 0 ? "/" : normalized[..lastSlash];
        }

        private static string GetRemoteFileName(string remotePath)
        {
            var normalized = remotePath.Replace('\\', '/').TrimEnd('/');
            var lastSlash = normalized.LastIndexOf('/');
            return lastSlash < 0 ? normalized : normalized[(lastSlash + 1)..];
        }

        private static string? GetDownloadUrl(JsonDocument document)
        {
            if (document.RootElement.TryGetProperty("message", out var messageElement))
            {
                var apiMessage = messageElement.GetString();
                if (!string.IsNullOrWhiteSpace(apiMessage) &&
                    !apiMessage.Equals("success", StringComparison.OrdinalIgnoreCase) &&
                    !apiMessage.Equals("ok", StringComparison.OrdinalIgnoreCase) &&
                    !apiMessage.Equals("file", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(apiMessage);
                }
            }

            if (!document.RootElement.TryGetProperty("data", out var dataElement))
                return null;

            if (dataElement.TryGetProperty("raw_url", out var rawUrlElement))
            {
                var rawUrl = rawUrlElement.GetString();
                if (!string.IsNullOrWhiteSpace(rawUrl))
                    return rawUrl;
            }

            if (dataElement.TryGetProperty("url", out var urlElement))
            {
                var url = urlElement.GetString();
                if (!string.IsNullOrWhiteSpace(url))
                    return url;
            }

            return null;
        }

        private async Task<HttpResponseMessage> SendDownloadRequestAsync(string downloadUrl, CancellationToken cancellationToken)
        {
            using var firstRequest = new HttpRequestMessage(HttpMethod.Get, downloadUrl);
            var response = await CreateUploadClient().SendAsync(firstRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (response.IsSuccessStatusCode)
                return response;

            if (response.StatusCode != HttpStatusCode.Unauthorized && response.StatusCode != HttpStatusCode.Forbidden)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                response.Dispose();
                throw new InvalidOperationException(GetErrorMessage(body, $"下载失败，HTTP {(int)response.StatusCode}。"));
            }

            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            response.Dispose();

            using var secondRequest = new HttpRequestMessage(HttpMethod.Get, downloadUrl);
            secondRequest.Headers.TryAddWithoutValidation("Authorization", Options.Token);

            var retryResponse = await CreateUploadClient().SendAsync(secondRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (retryResponse.IsSuccessStatusCode)
                return retryResponse;

            var retryBody = await retryResponse.Content.ReadAsStringAsync(cancellationToken);
            retryResponse.Dispose();
            throw new InvalidOperationException(GetErrorMessage(retryBody, GetErrorMessage(responseBody, "下载失败，HTTP 401/403。")));
        }

        private static string? GetApiMessage(string responseBody)
        {
            if (string.IsNullOrWhiteSpace(responseBody))
                return null;

            try
            {
                using var document = JsonDocument.Parse(responseBody);
                if (document.RootElement.TryGetProperty("message", out var messageElement))
                    return messageElement.GetString();
            }
            catch (JsonException)
            {
            }

            return null;
        }

        private static string GetErrorMessage(string responseBody, string fallback)
            => GetApiMessage(responseBody) ?? fallback;

        private static bool IsRetryableUploadException(Exception ex)
        {
            if (ex is InvalidOperationException invalidOperationException)
            {
                var message = invalidOperationException.Message;
                if (message.Contains("HTTP 502", StringComparison.Ordinal) ||
                    message.Contains("HTTP 503", StringComparison.Ordinal) ||
                    message.Contains("HTTP 504", StringComparison.Ordinal) ||
                    message.Contains("HTTP 429", StringComparison.Ordinal) ||
                    message.Contains("上传大小不一致", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return ex is IOException or HttpRequestException;
        }
    }

    public class OpenListRemoteItem
    {
        public string Name { get; init; } = string.Empty;
        public string Path { get; init; } = string.Empty;
        public long Size { get; init; }
        public bool IsDir { get; init; }
    }
}

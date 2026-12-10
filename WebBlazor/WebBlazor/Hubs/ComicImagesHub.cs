// Hubs/ComicImagesHub.cs
using BLL.BLLModels;
using Microsoft.AspNetCore.SignalR;
using Serilog;

namespace WebBlazor.Hubs
{
    public class ComicImagesHub : Hub
    {
        private readonly IHttpClientFactory _httpClientFactory;
        // 如果您希望Hub也能访问本地文件，注入 IWebHostEnvironment
        // private readonly IWebHostEnvironment _hostingEnvironment;

        public ComicImagesHub(ILogger<ComicImagesHub> logger, IHttpClientFactory httpClientFactory /*, IWebHostEnvironment hostingEnvironment*/)
        {
            _httpClientFactory = httpClientFactory;
            // _hostingEnvironment = hostingEnvironment;
        }

        /// <summary>
        /// 客户端调用此方法来请求远程图片列表。
        /// </summary>
        /// <param name="imgData">包含图片路径和文件名的对象。</param>
        public async Task RequestComicImages(ImgData imgData)
        {
            if (string.IsNullOrEmpty(imgData.path) || !imgData.files.Any())
            {
                await Clients.Caller.SendAsync("ReceiveError", "path 和 files 参数是必需的。");
                return;
            }

            Uri baseUri = new Uri("https://eu2.hamreus.com");
            Uri currentBaseImgHref = new(baseUri, imgData.path);

            var httpClient = _httpClientFactory.CreateClient();
            if (!httpClient.DefaultRequestHeaders.Any(it => it.Key == "Referer"))
                httpClient.DefaultRequestHeaders.Add("Referer", "https://tw.manhuagui.com/");

            int imageCount = 0;
            foreach (var fileName in imgData.files)
            {
                // 检查客户端是否已断开连接，及时停止推送
                if (Context.ConnectionAborted.IsCancellationRequested)
                {
                    Log.Information($"客户端 {Context.ConnectionId} 已断开，停止推送图片。");
                    break;
                }

                Uri fullImgUri = new Uri(currentBaseImgHref, fileName);
                Log.Information($"正在代理和推送文件: {fullImgUri}");

                try
                {
                    // 1. 从远程下载图片
                    var imgResponse = await httpClient.GetAsync(fullImgUri, HttpCompletionOption.ResponseHeadersRead, Context.ConnectionAborted);
                    imgResponse.EnsureSuccessStatusCode();

                    var imageStream = await imgResponse.Content.ReadAsStreamAsync(Context.ConnectionAborted);
                    var contentType = imgResponse.Content.Headers.ContentType?.MediaType ?? "image/webp";
                    var fileSize = imgResponse.Content.Headers.ContentLength ?? -1;

                    // 2. 将图片转换为 Base64 字符串 (对于小图片或需要嵌入的情况)
                    // 注意：对于大图片，这会消耗内存。
                    // 更好的方法是只发送图片 URL，让客户端自行下载。
                    using var ms = new MemoryStream();
                    await imageStream.CopyToAsync(ms, Context.ConnectionAborted);
                    var imageBytes = ms.ToArray();
                    var base64String = Convert.ToBase64String(imageBytes);

                    // 3. 构建发送给客户端的数据
                    var imageData = new
                    {
                        type = "image_data",
                        fileName = fileName,
                        contentType = contentType,
                        fileSize = fileSize,
                        data = base64String // Base64 编码的图片数据
                    };

                    // 4. 将图片数据推送给客户端 (仅推送给调用者)
                    // Clients.Caller.SendAsync("ReceiveImage", imageData);
                    // 或者更细粒度的控制，发送文件开始、进度、结束事件
                    await Clients.Caller.SendAsync("ReceiveFileStart", new { fileName = fileName, contentType = contentType, fileSize = fileSize });

                    // 注意：SignalR 不支持原生二进制流式传输，每次 SendAsync 都是完整消息。
                    // 因此，无法像 WebSocket 那样发送分块的二进制数据。
                    // 只能一次性发送 Base64 字符串，或者发送图片 URL。
                    // 这里我们一次性发送 Base64 数据
                    await Clients.Caller.SendAsync("ReceiveImageData", imageData);

                    await Clients.Caller.SendAsync("ReceiveFileEnd", new { fileName = fileName });

                    imageCount++;
                    // 模拟延迟，让客户端有时间处理
                    await Task.Delay(100, Context.ConnectionAborted);
                }
                catch (HttpRequestException ex)
                {
                    Log.Error(ex, $"从远程获取文件 {fileName} 失败: {ex.Message}");
                    await Clients.Caller.SendAsync("ReceiveError", $"无法获取文件 '{fileName}': {ex.Message}");
                }
                catch (OperationCanceledException)
                {
                    Log.Warning($"客户端 {Context.ConnectionId} 在处理文件 {fileName} 时取消了操作。");
                    // 客户端断开连接或请求取消，无需进一步处理
                    break;
                }
                catch (Exception ex)
                {
                    Log.Error(ex, $"传输文件 {fileName} 时发生未知错误: {ex.Message}");
                    await Clients.Caller.SendAsync("ReceiveError", $"传输文件 '{fileName}' 时发生错误: {ex.Message}");
                }
            }

            // 所有文件传输完毕通知
            await Clients.Caller.SendAsync("ReceiveAllFilesComplete", $"所有 {imageCount} 个文件已传输完毕。");
            Log.Information($"所有文件已推送完毕到客户端 {Context.ConnectionId}。");
        }

        // 可以覆盖 OnConnectedAsync 和 OnDisconnectedAsync 来处理连接事件
        public override async Task OnConnectedAsync()
        {
            Log.Information($"客户端 {Context.ConnectionId} 已连接到 ComicImagesHub。");
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            Log.Information($"客户端 {Context.ConnectionId} 已断开连接，错误: {exception?.Message}");
            await base.OnDisconnectedAsync(exception);
        }
    }
}
using BlazorHelps.Layout;
using BLL.BLLModels;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using ViewModel.CoreViewModels;

namespace WebBlazor.Components.Pages.BLL
{
    public partial class SeeComicImages : MyReactiveComponentBase<BaseViewModel>
    {
        private HubConnection? hubConnection;
        private string connectionStatus = "未连接";
        private Dictionary<string, string> receivedImages = new Dictionary<string, string>(); // Key: FileName, Value: Data URL

        // 假设您的SignalR Hub URL配置在 appsettings.json 或类似的配置中
        // "SignalRHubUrl": "https://localhost:7000/comicHub"
        private string hubUrl = "";

        protected override void OnInitialized()
        {
            // 在 Blazor WASM 中，可以通过 HttpClientFactory 来获取配置
            // 如果是 Blazor Server，Configuration 会直接注入
            //hubUrl = Configuration["SignalRHubUrl"];
            //if (string.IsNullOrEmpty(hubUrl))
            //{
            //    connectionStatus = "错误: SignalRHubUrl 未配置。";
            //    Console.Error.WriteLine("SignalRHubUrl is not configured in appsettings.json or appsettings.Development.json.");
            //}
        }

        private async Task ConnectToHub()
        {
            if (string.IsNullOrEmpty(hubUrl))
            {
                connectionStatus = "错误: SignalRHubUrl 未配置。无法连接。";
                return;
            }

            connectionStatus = "连接中...";
            StateHasChanged(); // 更新 UI 状态

            hubConnection = new HubConnectionBuilder()
                .WithUrl(hubUrl)
                .WithAutomaticReconnect(new[] { TimeSpan.FromSeconds(0), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30) }) // 自动重连策略

                .Build();

            // 注册服务器端推送的方法
            hubConnection.On<ReceivedImageData>("ReceiveFileStart", (fileInfo) =>
            {
                Console.WriteLine($"开始接收文件: {fileInfo.FileName} ({fileInfo.FileSize} bytes)");
                connectionStatus = $"开始接收文件: {fileInfo.FileName}";
                InvokeAsync(StateHasChanged); // 在UI线程上更新状态
            });

            hubConnection.On<ReceivedImageData>("ReceiveImageData", (imageData) =>
             {
                 Console.WriteLine($"收到图片数据: {imageData.FileName}");
                 // 构建 Data URL
                 string dataUrl = $"data:{imageData.ContentType};base64,{imageData.Data}";
                 receivedImages[imageData.FileName] = dataUrl; // 更新或添加图片
                 connectionStatus = $"已接收 {imageData.FileName}";
                 InvokeAsync(StateHasChanged); // 在UI线程上更新状态
             });

            hubConnection.On<ReceivedImageData>("ReceiveFileEnd", (fileInfo) =>
             {
                 Console.WriteLine($"文件 {fileInfo.FileName} 接收完成。");
                 InvokeAsync(StateHasChanged);
             });

            hubConnection.On<ReceivedImageData>("ReceiveAllFilesComplete", (data) =>
             {
                 connectionStatus = data.Message;
                 Console.WriteLine(data.Message);
                 InvokeAsync(StateHasChanged);
             });

            hubConnection.On<ReceivedImageData>("ReceiveError", (error) =>
             {
                 connectionStatus = $"错误: {error.Message}";
                 Console.Error.WriteLine($"SignalR 错误: {error.Message}");
                 InvokeAsync(StateHasChanged);
             });

            // 注册连接状态变化事件
            hubConnection.Closed += async (error) =>
             {
                 connectionStatus = $"连接已关闭: {error?.Message}";
                 Console.WriteLine($"SignalR 连接已关闭: {error?.Message}");
                 await InvokeAsync(StateHasChanged);
             };
            hubConnection.Reconnecting += async (error) =>
             {
                 connectionStatus = "连接丢失，正在重连...";
                 Console.WriteLine($"SignalR 正在重连: {error?.Message}");
                 await InvokeAsync(StateHasChanged);
             };
            hubConnection.Reconnected += async (connectionId) =>
             {
                 connectionStatus = $"连接已恢复。ConnectionId: {connectionId}";
                 Console.WriteLine($"SignalR 连接已恢复，ID: {connectionId}");
                 await InvokeAsync(StateHasChanged);
             };

            try
            {
                await hubConnection.StartAsync();
                connectionStatus = "已连接";
                Console.WriteLine("SignalR 连接已打开。");
            }
            catch (Exception ex)
            {
                connectionStatus = $"连接失败: {ex.Message}";
                Console.Error.WriteLine($"SignalR 连接失败: {ex.Message}");
            }
            StateHasChanged(); // 确保UI在连接尝试后更新
        }

        private async Task RequestImages()
        {
            if (hubConnection is not null && hubConnection.State == HubConnectionState.Connected)
            {
                var requestData = new ImgData
                {
                    path = "/i/dm/", // 示例路径，根据实际情况修改
                    files = new List<string>
                {
                    "1/33423/885603/001_s.jpg", // 示例文件名
                    "1/33423/885603/002_s.jpg",
                    "1/33423/885603/003_s.jpg"
                    // 添加更多文件名
                }
                };

                try
                {
                    // 调用服务器 Hub 上的 RequestComicImages 方法
                    await hubConnection.InvokeAsync("RequestComicImages", requestData);
                    connectionStatus = "已发送图片请求...";
                }
                catch (Exception ex)
                {
                    connectionStatus = $"发送请求失败: {ex.Message}";
                    Console.Error.WriteLine($"调用 Hub 方法失败: {ex.Message}");
                }
            }
            else
            {
                connectionStatus = "SignalR 未连接。";
                Console.Error.WriteLine("SignalR 未连接。请先连接 Hub。");
            }
        }

        private async Task DisconnectFromHub()
        {
            if (hubConnection is not null)
            {
                await hubConnection.StopAsync();
                hubConnection = null;
                connectionStatus = "已断开连接";
                receivedImages.Clear(); // 清空已接收的图片
                StateHasChanged();
            }
        }

        // 在组件被销毁时，确保 SignalR 连接关闭
        public async ValueTask DisposeAsync()
        {
            if (hubConnection is not null)
            {
                await hubConnection.DisposeAsync();
            }
        }
    }
}
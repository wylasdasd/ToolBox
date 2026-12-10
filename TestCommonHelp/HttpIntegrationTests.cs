using System.Net;
using System.Text;
using CommonHelp;
using Xunit;

namespace TestCommonHelp;

[Trait("Category", "Integration")]
public class HttpIntegrationTests : IAsyncLifetime
{
    private readonly LocalHttpServer _server = new();

    public Task InitializeAsync() => _server.StartAsync();

    public Task DisposeAsync() => _server.DisposeAsync().AsTask();

    [Fact]
    public async Task RequestHelp_GetAsync_WorksOverRealHttp()
    {
        var service = new RequestHelp(new HttpClient());

        var result = await service.GetAsync<SampleModel>($"{_server.Root}model");

        Assert.True(result.IsSuccess);
        Assert.Equal("工具箱", result.Value!.Name);
        Assert.Equal(2, result.Value.Count);
    }

    [Fact]
    public async Task RequestHelp_PostJsonAsync_SendsBodyOverRealHttp()
    {
        var service = new RequestHelp(new HttpClient());

        var result = await service.PostJsonAsync<SampleModel, EchoModel>(
            $"{_server.Root}echo", new SampleModel { Name = "集成", Count = 9 });

        Assert.True(result.IsSuccess);
        Assert.Equal("POST", result.Value!.Method);
        Assert.Contains("集成", result.Value.Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RequestHelp_NonSuccess_ExtractsErrorFromRealResponse()
    {
        var service = new RequestHelp(new HttpClient());

        var result = await service.GetAsync<SampleModel>($"{_server.Root}status/418");

        Assert.False(result.IsSuccess);
        Assert.Equal(418, result.Code);
        Assert.Equal("teapot", result.Error);
    }

    [Fact]
    public async Task RequestHelp_SendStatusAsyncAndSendRawAsync_OverRealHttp()
    {
        var service = new RequestHelp(new HttpClient());

        Assert.Equal(418, await service.SendStatusAsync(HttpMethod.Get, $"{_server.Root}status/418"));

        using var response = await service.SendRawAsync(HttpMethod.Get, $"{_server.Root}text");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("hello", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task RequestHelp_Timeout_OverRealHttp_Returns408()
    {
        var service = new RequestHelp(new HttpClient());

        var result = await service.GetAsync<string>($"{_server.Root}slow", timeout: TimeSpan.FromMilliseconds(20));

        Assert.False(result.IsSuccess);
        Assert.Equal(408, result.Code);
    }

    [Fact]
    public async Task WebPageClient_FetchAsync_ExtractsTitleAndTextFromRealHttp()
    {
        var client = new WebPageClient();

        var page = await client.FetchAsync($"{_server.Root}page");

        Assert.Equal("测试页", page.Title);
        Assert.Contains("正文", page.Text, StringComparison.Ordinal);
    }

    private sealed class LocalHttpServer : IAsyncDisposable
    {
        private readonly HttpListener _listener = new();
        private readonly CancellationTokenSource _cts = new();
        private int _flakyCalls;

        public string Root { get; }

        public LocalHttpServer()
        {
            var port = FindFreePort();
            Root = $"http://127.0.0.1:{port}/";
            _listener.Prefixes.Add(Root);
        }

        public Task StartAsync()
        {
            _listener.Start();
            _ = Task.Run(LoopAsync);
            return Task.CompletedTask;
        }

        private async Task LoopAsync()
        {
            while (!_cts.IsCancellationRequested)
            {
                HttpListenerContext context;
                try
                {
                    context = await _listener.GetContextAsync();
                }
                catch
                {
                    return;
                }

                _ = Task.Run(() => Handle(context));
            }
        }

        private void Handle(HttpListenerContext context)
        {
            try
            {
                var path = context.Request.Url?.AbsolutePath ?? "/";
                switch (path)
                {
                    case "/model":
                        Respond(context, 200, "{\"name\":\"工具箱\",\"count\":2}", "application/json");
                        break;
                    case "/echo":
                        using (var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8))
                        {
                            var body = reader.ReadToEnd();
                            Respond(context, 200, $"{{\"method\":\"{context.Request.HttpMethod}\",\"body\":{System.Text.Json.JsonSerializer.Serialize(body)}}}", "application/json");
                        }
                        break;
                    case "/text":
                        Respond(context, 200, "hello from integration server", "text/plain");
                        break;
                    case "/status/418":
                        Respond(context, 418, "{\"error\":{\"message\":\"teapot\"}}", "application/json");
                        break;
                    case "/slow":
                        Thread.Sleep(300);
                        Respond(context, 200, "done", "text/plain");
                        break;
                    case "/page":
                        Respond(context, 200, "<html><head><title>测试页</title></head><body><p>正文内容</p></body></html>", "text/html");
                        break;
                    case "/flaky":
                        var attempt = Interlocked.Increment(ref _flakyCalls);
                        if (attempt == 1)
                            Respond(context, 500, "{\"message\":\"first failure\"}", "application/json");
                        else
                            Respond(context, 200, "{\"ok\":true}", "application/json");
                        break;
                    default:
                        Respond(context, 404, "{\"message\":\"not found\"}", "application/json");
                        break;
                }
            }
            catch
            {
                // 测试结束关闭监听时忽略
            }
        }

        private static void Respond(HttpListenerContext context, int status, string body, string contentType)
        {
            var bytes = Encoding.UTF8.GetBytes(body);
            context.Response.StatusCode = status;
            context.Response.ContentType = contentType;
            context.Response.ContentLength64 = bytes.Length;
            context.Response.OutputStream.Write(bytes, 0, bytes.Length);
            context.Response.Close();
        }

        private static int FindFreePort()
        {
            var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        public ValueTask DisposeAsync()
        {
            _cts.Cancel();
            _listener.Stop();
            _listener.Close();
            _cts.Dispose();
            return ValueTask.CompletedTask;
        }
    }

    private sealed class SampleModel
    {
        public string Name { get; set; } = string.Empty;

        public int Count { get; set; }
    }

    private sealed class EchoModel
    {
        public string Method { get; set; } = string.Empty;

        public string Body { get; set; } = string.Empty;
    }
}

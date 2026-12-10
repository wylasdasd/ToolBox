using System.Net;
using System.Net.Http.Headers;
using System.Text;
using CommonHelp;

namespace TestCommonHelp;

public class HttpUnitTests
{
    [Fact]
    public async Task GetAsync_DeserializesJsonSuccessResponse()
    {
        var handler = new StubHandler(_ => Task.FromResult(Json(HttpStatusCode.OK, "{\"name\":\"工具箱\",\"count\":2}")));
        var service = new RequestHelp(new HttpClient(handler));

        var result = await service.GetAsync<SampleModel>("https://example.com/api/model");

        Assert.True(result.IsSuccess);
        Assert.Equal(200, result.Code);
        Assert.Equal("工具箱", result.Value!.Name);
        Assert.Equal(2, result.Value.Count);
    }

    [Fact]
    public async Task GetAsync_StringResponse_ReturnsRawBody()
    {
        var handler = new StubHandler(_ => Task.FromResult(Text(HttpStatusCode.OK, "plain body")));
        var service = new RequestHelp(new HttpClient(handler));

        var result = await service.GetAsync<string>("https://example.com/text", configure: r =>
            r.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token"));

        Assert.Equal("plain body", result.Value);
        Assert.Equal("Bearer", handler.LastRequest!.Headers.Authorization!.Scheme);
    }

    [Fact]
    public async Task NonSuccessResponse_FailsWithStatusCodeAndExtractedMessage()
    {
        var handler = new StubHandler(_ => Task.FromResult(Json(HttpStatusCode.TooManyRequests, "{\"error\":{\"message\":\"限流\"}}")));
        var service = new RequestHelp(new HttpClient(handler));

        var result = await service.GetAsync<SampleModel>("https://example.com/api/model");

        Assert.False(result.IsSuccess);
        Assert.Equal(429, result.Code);
        Assert.Equal("限流", result.Error);
    }

    [Fact]
    public async Task PostJsonAsync_SerializesBodyAndSetsJsonContentType()
    {
        var handler = new StubHandler(_ => Task.FromResult(Json(HttpStatusCode.Created, "{\"name\":\"ok\",\"count\":1}")));
        var service = new RequestHelp(new HttpClient(handler));

        var result = await service.PostJsonAsync<SampleModel, SampleModel>(
            "https://example.com/api/model", new SampleModel { Name = "新", Count = 1 });

        Assert.True(result.IsSuccess);
        Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
        Assert.Equal("application/json", handler.LastRequest.Content!.Headers.ContentType!.MediaType);
        Assert.Contains("\"Name\":\"新\"", handler.LastBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PutJsonAsync_OnTimeout_ReturnsFailedResult()
    {
        var handler = new StubHandler(async cancellationToken =>
        {
            await Task.Delay(TimeSpan.FromMilliseconds(300), cancellationToken);
            return Json(HttpStatusCode.OK, "{}");
        });
        var service = new RequestHelp(new HttpClient(handler));

        var result = await service.PutJsonAsync<SampleModel, SampleModel>(
            "https://example.com/api/model", new SampleModel(), timeout: TimeSpan.FromMilliseconds(1));

        Assert.False(result.IsSuccess);
        Assert.Equal(408, result.Code);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task SendAsync_CallerCancellation_IsRethrown()
    {
        var handler = new StubHandler(async cancellationToken =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return Json(HttpStatusCode.OK, "{}");
        });
        var service = new RequestHelp(new HttpClient(handler));
        using var cts = new CancellationTokenSource(20);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.GetAsync<SampleModel>("https://example.com/api/model", cancellationToken: cts.Token));
    }

    [Fact]
    public async Task SendStatusAsync_And_SendRawAsync_ExposeRawResults()
    {
        var handler = new StubHandler(_ => Task.FromResult(Text(HttpStatusCode.BadGateway, "raw body")));
        var service = new RequestHelp(new HttpClient(handler));

        var status = await service.SendStatusAsync(HttpMethod.Post, "https://example.com/x");
        Assert.Equal(502, status);

        using var response = await service.SendRawAsync(
            HttpMethod.Post, "https://example.com/x", new StringContent("{}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal("raw body", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task HttpErrorHelp_FormatsFailuresAndExtractsMessages()
    {
        Assert.Equal("Rate limit exceeded", HttpErrorHelp.TryExtractMessage("{\"error\":{\"message\":\"Rate limit exceeded\"}}"));
        Assert.Null(HttpErrorHelp.TryExtractMessage("<html>502</html>"));
        Assert.Equal("调用失败：HTTP 429，额度不足",
            HttpErrorHelp.FormatFailure("调用失败", HttpStatusCode.TooManyRequests, "{\"message\":\"额度不足\"}"));
        Assert.Equal("调用失败：HTTP 502。",
            HttpErrorHelp.FormatFailure("调用失败", HttpStatusCode.BadGateway, "oops"));
        await Task.CompletedTask;
    }

    [Fact]
    public void UriHelp_NormalizesRootAndCombinesPaths()
    {
        Assert.Equal("https://example.com/api", UriHelp.NormalizeRoot(" https://example.com/api/ "));
        Assert.Equal("https://example.com/api/model", UriHelp.Combine("https://example.com/api/", "model").ToString());
        Assert.Equal("https://example.com/api/model", UriHelp.Combine("https://example.com/api", "/model").ToString());
    }

    [Fact]
    public async Task HttpExtensions_ToCurlStringAsync_IncludesMethodUrlHeadersAndBody()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://example.com/api?x=1")
        {
            Content = new StringContent("{\"a\":1}", Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "t");

        var curl = await request.ToCurlStringAsync();

        Assert.StartsWith("curl -X POST", curl, StringComparison.Ordinal);
        Assert.Contains("'https://example.com/api?x=1'", curl, StringComparison.Ordinal);
        Assert.Contains("Bearer t", curl, StringComparison.Ordinal);
        Assert.Contains("-d '{\"a\":1}'", curl, StringComparison.Ordinal);
    }

    private static HttpResponseMessage Json(HttpStatusCode code, string body) =>
        new(code) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static HttpResponseMessage Text(HttpStatusCode code, string body) =>
        new(code) { Content = new StringContent(body, Encoding.UTF8, "text/plain") };

    private sealed class StubHandler(Func<CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        public string? LastBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            if (request.Content is not null)
                LastBody = await request.Content.ReadAsStringAsync(cancellationToken);
            return await respond(cancellationToken);
        }
    }

    private sealed class SampleModel
    {
        public string Name { get; set; } = string.Empty;

        public int Count { get; set; }
    }
}

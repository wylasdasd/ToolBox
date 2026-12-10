using AngleSharp;
using AngleSharp.Dom;
using PuppeteerSharp; // 引入 Puppeteer-Sharp 命名空间
using Serilog;
using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using Tools.Framework.Exceptions;

namespace Tools.Web
{
    public class WebSpider
    {
        public const string HttpClientName = "ManhuaguiSpider";

        private static readonly IBrowsingContext HtmlBrowsingContext = BrowsingContext.New(Configuration.Default);
        private static readonly SemaphoreSlim HtmlParseLock = new(1, 1);

        private readonly HttpClient _httpClient;

        public WebSpider(HttpClient httpClient)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        }

        /// <summary>
        /// 下载页面 HTML 并解析为 AngleSharp 元素集合。
        /// </summary>
        public async Task<IHtmlCollection<IElement>> ExtractBookDetailContent(string address, string cellSelector = "body")
        {
            try
            {
                if (!Uri.TryCreate(address, UriKind.Absolute, out var targetUri))
                {
                    throw new NotFoundDataException($"无效地址: {address}");
                }

                string htmlContent;
                HttpStatusCode statusCode;
                using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20)))
                {
                    using var request = new HttpRequestMessage(HttpMethod.Get, targetUri);
                    request.Headers.Referrer = new Uri($"{targetUri.Scheme}://{targetUri.Host}/");

                    using var response = await _httpClient.SendAsync(
                        request, HttpCompletionOption.ResponseContentRead, cts.Token);
                    statusCode = response.StatusCode;
                    htmlContent = await response.Content.ReadAsStringAsync(cts.Token);
                }

                if ((int)statusCode >= 400)
                {
                    throw new NotFoundDataException($"请求失败: {(int)statusCode} {statusCode}, URL: {targetUri}");
                }

                await HtmlParseLock.WaitAsync();
                try
                {
                    IDocument document = await HtmlBrowsingContext.OpenAsync(
                        req => req.Address(targetUri).Content(htmlContent));

                    var bookDetailElements = document.QuerySelectorAll(cellSelector);
                    if (bookDetailElements != null && bookDetailElements.Length > 0)
                    {
                        return bookDetailElements;
                    }

                    throw new NotFoundDataException($"章节数据没获取到。");
                }
                finally
                {
                    HtmlParseLock.Release();
                }
            }
            catch (OperationCanceledException ex)
            {
                throw new NotFoundDataException($"已超时，自动中断", ex);
            }
            catch (NotFoundDataException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new NotFoundDataException($"解析失败, URL: {address}, 错误: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 获取get请求的html
        /// </summary>
        /// <param name="websiteUrl"></param>
        /// <returns></returns>
        public static async Task<string> WebSpiderGetHtmlContentAsync(string websiteUrl)
        {
            using (var client = new HttpClient())
            {
                try
                {
                    // 设置一些常见的请求头，模拟浏览器访问
                    //client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/58.0.3029.110 Safari/537.36");
                    // 1. 下载网页内容
                    Log.Information($"正在下载{websiteUrl}网页内容...");
                    HttpResponseMessage response = await client.GetAsync(websiteUrl);
                    response.EnsureSuccessStatusCode(); // 确保HTTP状态码表示成功 (2xx)
                    string htmlContent = await response.Content.ReadAsStringAsync();
                    Log.Information($"完成下载{websiteUrl}网页内容...");
                    return htmlContent;
                }
                catch (Exception)
                {
                    Log.Information($"失败下载{websiteUrl}网页内容...");
                    throw;
                }
            }
        }

        public static List<string>? HtmlPatter(string htmlContent, string pattern)
        {
            if (string.IsNullOrEmpty(pattern))
                return null;

            bool isMatchStatic = Regex.IsMatch(htmlContent, pattern);
            //Match Match = Regex.Match(htmlContent, pattern);
            MatchCollection allMatches = Regex.Matches(htmlContent, pattern);
            return allMatches.Select(it => it.Value).ToList();
        }

        /// <summary>
        /// 借用无头浏览器下载网页内容
        /// </summary>
        /// <param name="url"></param>
        /// <returns></returns>
        public static async Task<string> GetDynamicHtml(string url, string chromePath = @"C:\Program Files\Google\Chrome\Application\chrome.exe")
        {
            string browserExecutablePath = chromePath;

            // 1. 启动无头浏览器 (Chromium)
            // 首次运行可能需要下载 Chromium
            Console.WriteLine("Launching headless browser...");
            var options = new LaunchOptions
            {
                Headless = true,
                ExecutablePath = browserExecutablePath,
            }; // 设置为无头模式
            using var browser = await Puppeteer.LaunchAsync(options);
            Console.WriteLine("Browser launched.");

            // 2. 打开新页面
            using var page = await browser.NewPageAsync();
            Console.WriteLine($"Navigating to {url}...");

            // 3. 导航到 URL 并等待页面加载完成 (包括 JavaScript 执行)
            // WaitUntil.Networkidle2 表示等待网络连接在至少 500ms 内少于等于 2 个时视为加载完成
            // 您可能需要根据目标网站调整等待策略
            await page.GoToAsync(url, WaitUntilNavigation.Networkidle2);
            Console.WriteLine("Page loaded (including JS execution).");
            // ★ 关键步骤：等待特定的动态内容出现（如果需要）★
            // 如果您知道是某个特定的元素是 JS 添加的，可以等待它出现
            // try
            // {
            //    await page.WaitForSelectorAsync(".dynamic-content-selector", new WaitForSelectorOptions { Timeout = 5000 }); // 等待选择器出现，最多等5秒
            //    Console.WriteLine("Dynamic content selector found.");
            // }
            // catch (TimeoutException)
            // {
            //    Console.WriteLine("Timeout waiting for dynamic content selector.");
            //    // 可以选择继续或抛出异常
            // }
            // 4. 获取页面的最终 HTML 内容 (JS 执行后的 DOM 状态)
            Console.WriteLine("Getting final HTML content...");
            string dynamicHtmlContent = await page.GetContentAsync();
            Console.WriteLine("Final HTML content obtained.");

            // 5. 关闭浏览器
            await browser.CloseAsync();
            Console.WriteLine("Browser closed.");

            return dynamicHtmlContent;
        }

        /// <summary>
        /// 借用无头浏览器下载网页内容,然后操作页面
        /// </summary>
        /// <param name="url"></param>
        /// <returns></returns>
        public static async Task<string> GetDynamicHtml(
            Func<IPage, Task> func,
            string url,
            string chromePath = @"C:\Program Files\Google\Chrome\Application\chrome.exe"
        )
        {
            string browserExecutablePath = chromePath;

            // 1. 启动无头浏览器 (Chromium)
            // 首次运行可能需要下载 Chromium
            Console.WriteLine("Launching headless browser...");
            var options = new LaunchOptions
            {
                Headless = true,
                ExecutablePath = browserExecutablePath,
            }; // 设置为无头模式
            using var browser = await Puppeteer.LaunchAsync(options);
            Console.WriteLine("Browser launched.");

            // 2. 打开新页面
            using var page = await browser.NewPageAsync();
            Console.WriteLine($"Navigating to {url}...");

            // 3. 导航到 URL 并等待页面加载完成 (包括 JavaScript 执行)
            // WaitUntil.Networkidle2 表示等待网络连接在至少 500ms 内少于等于 2 个时视为加载完成
            // 您可能需要根据目标网站调整等待策略
            await page.GoToAsync(url, WaitUntilNavigation.Networkidle2);
            await func.Invoke(page);
            Console.WriteLine("Page loaded (including JS execution).");
            // ★ 关键步骤：等待特定的动态内容出现（如果需要）★
            // 如果您知道是某个特定的元素是 JS 添加的，可以等待它出现
            // try
            // {
            //    await page.WaitForSelectorAsync(".dynamic-content-selector", new WaitForSelectorOptions { Timeout = 5000 }); // 等待选择器出现，最多等5秒
            //    Console.WriteLine("Dynamic content selector found.");
            // }
            // catch (TimeoutException)
            // {
            //    Console.WriteLine("Timeout waiting for dynamic content selector.");
            //    // 可以选择继续或抛出异常
            // }
            // 4. 获取页面的最终 HTML 内容 (JS 执行后的 DOM 状态)
            Console.WriteLine("Getting final HTML content...");
            string dynamicHtmlContent = await page.GetContentAsync();
            Console.WriteLine("Final HTML content obtained.");

            // 5. 关闭浏览器
            await browser.CloseAsync();
            Console.WriteLine("Browser closed.");

            return dynamicHtmlContent;
        }
    }
}

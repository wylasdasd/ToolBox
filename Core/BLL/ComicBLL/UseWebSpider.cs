using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using BLL.BLLModels;
using Jint;
using PuppeteerSharp; // 引入 Puppeteer-Sharp 命名空间
using System.Globalization;
using System.Text.RegularExpressions;
using Tools.Framework.Exceptions;
using Tools.Web;

namespace BLL.ComicBLL
{
    /// <summary>
    /// 适用网站 https://tw.manhuagui.com （看漫画）
    /// </summary>
    public partial class UseWebSpider
    {
        /// <summary>
        /// 下载爬取网站的图片
        /// </summary>
        /// <param name="websiteUrl"></param>
        /// <param name="asyncOperation"></param>
        /// <returns></returns>
        public async Task WebSpiderByWebAsync(string websiteUrl, Func<string, byte[], Task> asyncOperation)
        {
            Console.WriteLine($"开始爬取网站: {websiteUrl}");
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("referer", "https://m.manhuagui.com/");
                try
                {
                    // 设置一些常见的请求头，模拟浏览器访问
                    client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Linux; Android 6.0; Nexus 5 Build/MRA58N) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/135.0.0.0 Mobile Safari/537.36"); client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Linux; Android 6.0; Nexus 5 Build/MRA58N) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/135.0.0.0 Mobile Safari/537.36");
                    client.DefaultRequestHeaders.Add("sec-ch-ua-platform", "Android");
                    client.DefaultRequestHeaders.Add("cookie", "_ga=GA1.1.897549222.1744092439; country=US; ISMD5VERSION=1; CFFPCKUUID=9857-LdRWkKLKUCaWebyduUq0AybrhYqf8FjJ; CFFPCKUUIDMAIN=6896-2Fo8WBlxXmCP2rhlJicxcEzdT2E7lg65; FPUUID=6896-1c379475f7a05961764fd13a51278835; __htid=39c03e78-8d00-4bbf-bebc-27fa375a7dd5; panel=1; _ga_H5F270PE29=GS1.1.1745902309.14.1.1745904942.0.0.0; viewed=%5B%7B%22bn%22%3A%22%E6%81%8B%E5%96%B0%E5%B0%91%E5%A5%B3%22%2C%22bid%22%3A52112%2C%22cn%22%3A%22%E7%AC%AC17%E8%AF%9D%E8%AF%95%E7%9C%8B%22%2C%22cid%22%3A800822%2C%22p%22%3A22%2C%22t%22%3A1744097742%7D%2C%7B%22bn%22%3A%22%E5%A1%94%E4%B9%8B%E8%BF%B7%E5%AE%AB%22%2C%22bid%22%3A50190%2C%22cn%22%3A%22%E7%AC%AC16%E8%AF%9D%22%2C%22cid%22%3A808013%2C%22p%22%3A40%2C%22t%22%3A1744643795%7D%2C%7B%22bn%22%3A%22LOVE%C2%B7BULLET%22%2C%22bid%22%3A50020%2C%22cn%22%3A%22%E7%AC%AC09%E8%AF%9D%22%2C%22cid%22%3A802341%2C%22p%22%3A21%2C%22t%22%3A1745390644%7D%2C%7B%22bn%22%3A%22%E5%A5%87%E5%A6%99%E6%97%85%E5%BA%97%22%2C%22bid%22%3A9039%2C%22cn%22%3A%22%E7%AC%AC03%E5%8D%B7%22%2C%22cid%22%3A194333%2C%22p%22%3A200%2C%22t%22%3A1745401960%7D%2C%7B%22bn%22%3A%22%E4%BA%94%E5%88%86%E9%92%B1%E7%94%B5%E5%BD%B1%E9%99%A2%E3%80%90%E7%BA%A2%E3%80%91%22%2C%22bid%22%3A9966%2C%22cn%22%3A%22%E7%AC%AC01%E5%8D%B7%22%2C%22cid%22%3A100922%2C%22p%22%3A1%2C%22t%22%3A1745402211%7D%2C%7B%22bn%22%3A%22%E5%BE%A1%E9%99%B5%E5%B0%8F%E5%AD%A6%E6%A0%A1%E6%88%98%E4%BA%89%22%2C%22bid%22%3A15200%2C%22cn%22%3A%22%E5%85%A8%E4%B8%80%E5%9B%9E%22%2C%22cid%22%3A152165%2C%22p%22%3A10%2C%22t%22%3A1745402456%7D%2C%7B%22bn%22%3A%22%E7%94%9F%E6%80%81%E7%AE%B1%E4%B8%AD%E5%90%83%E6%97%A9%E9%A4%90%22%2C%22bid%22%3A39482%2C%22cn%22%3A%22%E7%AC%AC04%E8%AF%9D%22%2C%22cid%22%3A564589%2C%22p%22%3A1%2C%22t%22%3A1745402539%7D%2C%7B%22bn%22%3A%22%E5%BF%A7%E9%83%81%E7%97%87%22%2C%22bid%22%3A22777%2C%22cn%22%3A%22%E7%AC%AC08%E5%9B%9E%22%2C%22cid%22%3A311707%2C%22p%22%3A14%2C%22t%22%3A1745403315%7D%2C%7B%22bn%22%3A%22%E7%A1%AC%E6%B1%89%E2%87%94%E8%90%9D%E8%8E%89%22%2C%22bid%22%3A48339%2C%22cn%22%3A%22%E7%AC%AC20%E8%AF%9D%22%2C%22cid%22%3A808242%2C%22p%22%3A1%2C%22t%22%3A1745416474%7D%2C%7B%22bn%22%3A%22%E9%9B%B7%E9%9B%B7%E9%9B%B7%22%2C%22bid%22%3A49505%2C%22cn%22%3A%22%E7%AC%AC01%E8%AF%9D%22%2C%22cid%22%3A711135%2C%22p%22%3A6%2C%22t%22%3A1745645974%7D%2C%7B%22bn%22%3A%22%E5%9C%B0%E4%B8%8B%E5%BF%8D%E8%80%85%22%2C%22bid%22%3A33223%2C%22cn%22%3A%22%E7%AC%AC139%E8%AF%9D%22%2C%22cid%22%3A813158%2C%22p%22%3A1%2C%22t%22%3A1745905427%7D%5D");
                    // 1. 下载网页内容
                    Console.WriteLine("正在下载网页内容...");
                    //HttpResponseMessage response = await client.GetAsync(websiteUrl);
                    //response.EnsureSuccessStatusCode(); // 确保HTTP状态码表示成功 (2xx)

                    string htmlContent = await WebSpider.GetDynamicHtml(websiteUrl);
                    Console.WriteLine("网页内容下载完成。");

                    // 2. 解析 HTML 内容
                    Console.WriteLine("正在解析HTML...");
                    var parser = new HtmlParser();
                    IDocument document = await parser.ParseDocumentAsync(htmlContent);
                    Console.WriteLine("HTML解析完成。");

                    // 3. 查找所有的 <img> 标签
                    var imgElements = document.QuerySelectorAll("img");

                    Console.WriteLine($"找到 {imgElements.Length} 个 <img> 标签。");

                    // 4. 提取图片的 src 属性并下载
                    var downloadedCount = 0;
                    var uniqueImageUrls = new HashSet<string>(); // 使用HashSet存储已处理的URL，避免重复下载

                    foreach (var img in imgElements)
                    {
                        string src = img.GetAttribute("src");

                        if (string.IsNullOrEmpty(src))
                            src = img.GetAttribute("data-src"); //这个网站data-src 是封面
                        // 检查 src 属性是否存在且不为空
                        if (!string.IsNullOrEmpty(src))
                        {
                            Uri imageUrl = null;
                            // 尝试解析图片的绝对 URL
                            if (Uri.TryCreate(new Uri(websiteUrl), src, out Uri relativeUriResolved))
                            {
                                imageUrl = relativeUriResolved;
                            }
                            else if (Uri.TryCreate(src, UriKind.Absolute, out Uri absoluteUri))
                            {
                                imageUrl = absoluteUri;
                            }
                            else
                            {
                                Console.WriteLine($"跳过无效的图片 src: {src}");
                                continue;
                            }

                            // 检查是否已经处理过这个URL
                            if (uniqueImageUrls.Contains(imageUrl.ToString()))
                            {
                                //Console.WriteLine($"跳过重复图片 URL: {imageUrl}");
                                continue;
                            }
                            // 添加到已处理集合
                            uniqueImageUrls.Add(imageUrl.ToString());
                            // 过滤掉一些非图片链接（可选）
                            string lowerCaseUrl = imageUrl.ToString().ToLower();
                            if (!(lowerCaseUrl.EndsWith(".jpg") || lowerCaseUrl.EndsWith(".jpeg") ||
                                    lowerCaseUrl.EndsWith(".png") || lowerCaseUrl.EndsWith(".gif") ||
                                    lowerCaseUrl.EndsWith(".bmp") || lowerCaseUrl.Contains("format=")))
                            {
                                //Console.WriteLine($"跳过看起来不是图片的 URL: {imageUrl}");
                                // continue; // 如果你想严格过滤，可以取消这行注释
                            }
                            // 5. 下载图片文件
                            Console.WriteLine($"正在下载图片: {imageUrl}");
                            byte[] imageBytes = await client.GetByteArrayAsync(imageUrl);
                            // 生成文件名
                            string fileName = Path.GetFileName(imageUrl.LocalPath);
                            if (string.IsNullOrEmpty(fileName) || !Path.HasExtension(fileName))
                            {
                                string extension = Path.GetExtension(imageUrl.LocalPath);
                                if (string.IsNullOrEmpty(extension))
                                {
                                    extension = ".jpg"; // 默认
                                }
                                fileName = $"{Guid.NewGuid().ToString()}{extension}";
                            }

                            foreach (char invalidChar in Path.GetInvalidFileNameChars())
                            {
                                fileName = fileName.Replace(invalidChar, '_');
                            }
                            //string filePath = Path.Combine(downloadDirectory, fileName);
                            //int count = 1;
                            //string fileNameOnly = Path.GetFileNameWithoutExtension(filePath);
                            //string extensionOnly = Path.GetExtension(filePath);
                            //while (File.Exists(filePath))
                            //{
                            //    filePath = Path.Combine(downloadDirectory, $"{fileNameOnly}_{count}{extensionOnly}");
                            //    count++;
                            //}
                            // 6. 保存图片文件
                            //await File.WriteAllBytesAsync(filePath, imageBytes);
                            if (asyncOperation != null)
                                await asyncOperation.Invoke(fileName, imageBytes);
                            Console.WriteLine($"成功保存图片到: {fileName}");
                            downloadedCount++;
                        }
                    }

                    Console.WriteLine($"\n爬取完成。共找到 {imgElements.Length} 个图片标签，下载了 {downloadedCount} 张图片到下载目录。");
                }
                catch (Exception ex)
                {
                    throw ex;
                }
            }
        }

        /// <summary>
        /// 下载爬取网站的图片
        /// </summary>
        /// <param name="websiteUrl"></param>
        /// <param name="asyncOperation"></param>
        /// <returns></returns>
        public async Task WebSpiderGetPagesByWebAsync(string websiteUrl, Func<string, byte[], Task> asyncOperation)
        {
            Console.WriteLine($"开始爬取网站: {websiteUrl}");
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("referer", "https://m.manhuagui.com/");
                try
                {
                    // 设置一些常见的请求头，模拟浏览器访问
                    client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Linux; Android 6.0; Nexus 5 Build/MRA58N) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/135.0.0.0 Mobile Safari/537.36"); client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Linux; Android 6.0; Nexus 5 Build/MRA58N) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/135.0.0.0 Mobile Safari/537.36");
                    client.DefaultRequestHeaders.Add("sec-ch-ua-platform", "Android");
                    client.DefaultRequestHeaders.Add("cookie", "_ga=GA1.1.897549222.1744092439; country=US; ISMD5VERSION=1; CFFPCKUUID=9857-LdRWkKLKUCaWebyduUq0AybrhYqf8FjJ; CFFPCKUUIDMAIN=6896-2Fo8WBlxXmCP2rhlJicxcEzdT2E7lg65; FPUUID=6896-1c379475f7a05961764fd13a51278835; __htid=39c03e78-8d00-4bbf-bebc-27fa375a7dd5; panel=1; _ga_H5F270PE29=GS1.1.1745902309.14.1.1745904942.0.0.0; viewed=%5B%7B%22bn%22%3A%22%E6%81%8B%E5%96%B0%E5%B0%91%E5%A5%B3%22%2C%22bid%22%3A52112%2C%22cn%22%3A%22%E7%AC%AC17%E8%AF%9D%E8%AF%95%E7%9C%8B%22%2C%22cid%22%3A800822%2C%22p%22%3A22%2C%22t%22%3A1744097742%7D%2C%7B%22bn%22%3A%22%E5%A1%94%E4%B9%8B%E8%BF%B7%E5%AE%AB%22%2C%22bid%22%3A50190%2C%22cn%22%3A%22%E7%AC%AC16%E8%AF%9D%22%2C%22cid%22%3A808013%2C%22p%22%3A40%2C%22t%22%3A1744643795%7D%2C%7B%22bn%22%3A%22LOVE%C2%B7BULLET%22%2C%22bid%22%3A50020%2C%22cn%22%3A%22%E7%AC%AC09%E8%AF%9D%22%2C%22cid%22%3A802341%2C%22p%22%3A21%2C%22t%22%3A1745390644%7D%2C%7B%22bn%22%3A%22%E5%A5%87%E5%A6%99%E6%97%85%E5%BA%97%22%2C%22bid%22%3A9039%2C%22cn%22%3A%22%E7%AC%AC03%E5%8D%B7%22%2C%22cid%22%3A194333%2C%22p%22%3A200%2C%22t%22%3A1745401960%7D%2C%7B%22bn%22%3A%22%E4%BA%94%E5%88%86%E9%92%B1%E7%94%B5%E5%BD%B1%E9%99%A2%E3%80%90%E7%BA%A2%E3%80%91%22%2C%22bid%22%3A9966%2C%22cn%22%3A%22%E7%AC%AC01%E5%8D%B7%22%2C%22cid%22%3A100922%2C%22p%22%3A1%2C%22t%22%3A1745402211%7D%2C%7B%22bn%22%3A%22%E5%BE%A1%E9%99%B5%E5%B0%8F%E5%AD%A6%E6%A0%A1%E6%88%98%E4%BA%89%22%2C%22bid%22%3A15200%2C%22cn%22%3A%22%E5%85%A8%E4%B8%80%E5%9B%9E%22%2C%22cid%22%3A152165%2C%22p%22%3A10%2C%22t%22%3A1745402456%7D%2C%7B%22bn%22%3A%22%E7%94%9F%E6%80%81%E7%AE%B1%E4%B8%AD%E5%90%83%E6%97%A9%E9%A4%90%22%2C%22bid%22%3A39482%2C%22cn%22%3A%22%E7%AC%AC04%E8%AF%9D%22%2C%22cid%22%3A564589%2C%22p%22%3A1%2C%22t%22%3A1745402539%7D%2C%7B%22bn%22%3A%22%E5%BF%A7%E9%83%81%E7%97%87%22%2C%22bid%22%3A22777%2C%22cn%22%3A%22%E7%AC%AC08%E5%9B%9E%22%2C%22cid%22%3A311707%2C%22p%22%3A14%2C%22t%22%3A1745403315%7D%2C%7B%22bn%22%3A%22%E7%A1%AC%E6%B1%89%E2%87%94%E8%90%9D%E8%8E%89%22%2C%22bid%22%3A48339%2C%22cn%22%3A%22%E7%AC%AC20%E8%AF%9D%22%2C%22cid%22%3A808242%2C%22p%22%3A1%2C%22t%22%3A1745416474%7D%2C%7B%22bn%22%3A%22%E9%9B%B7%E9%9B%B7%E9%9B%B7%22%2C%22bid%22%3A49505%2C%22cn%22%3A%22%E7%AC%AC01%E8%AF%9D%22%2C%22cid%22%3A711135%2C%22p%22%3A6%2C%22t%22%3A1745645974%7D%2C%7B%22bn%22%3A%22%E5%9C%B0%E4%B8%8B%E5%BF%8D%E8%80%85%22%2C%22bid%22%3A33223%2C%22cn%22%3A%22%E7%AC%AC139%E8%AF%9D%22%2C%22cid%22%3A813158%2C%22p%22%3A1%2C%22t%22%3A1745905427%7D%5D");
                    // 1. 下载网页内容
                    Console.WriteLine("正在下载网页内容...");
                    //HttpResponseMessage response = await client.GetAsync(websiteUrl);
                    //response.EnsureSuccessStatusCode(); // 确保HTTP状态码表示成功 (2xx)
                    Func<IPage, Task> func = async (page) =>
                    {
                        //没有碧瑶模拟手动勒，找到特征勒
                        //await page.ClickAsync("a[onclick='SMH.setFunc(3)']");
                        // 执行 JavaScript 将页面滚动到最底部
                        try
                        {
                            //await Task.Delay(5000); // 延迟2秒
                            // 滚动要检测有没有加载完全部页面，有点麻烦
                            //await page.EvaluateExpressionAsync("window.scrollTo(0,100000000)");
                            //await Task.Delay(2000); // 延迟2秒
                            //await page.EvaluateExpressionAsync("window.scrollTo(0,100000000)");
                            //await Task.Delay(2000); // 延迟2秒
                            //Console.WriteLine("页面已滚动到最底部。");
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine(ex);
                        }
                        // 可以在这里添加一个短暂的延迟，以便观察滚动效果（如果 Headless=false）
                        //await Task.Delay(2000); // 延迟2秒
                    };
                    string htmlContent = await WebSpider.GetDynamicHtml(func, websiteUrl);
                    Console.WriteLine("网页内容下载完成。");

                    // 2. 解析 HTML 内容
                    Console.WriteLine("正在解析HTML...");
                    var parser = new HtmlParser();
                    IDocument document = await parser.ParseDocumentAsync(htmlContent);
                    Console.WriteLine("HTML解析完成。");

                    // 3. 查找所有的 <img> 标签
                    var imgElements = document.QuerySelectorAll("img");

                    Console.WriteLine($"找到 {imgElements.Length} 个 <img> 标签。");

                    // 4. 提取图片的 src 属性并下载
                    var downloadedCount = 0;
                    var uniqueImageUrls = new HashSet<string>(); // 使用HashSet存储已处理的URL，避免重复下载

                    foreach (var img in imgElements)
                    {
                        string src = img.GetAttribute("src");

                        //if (string.IsNullOrEmpty(src))
                        //    src = img.GetAttribute("data-src"); //这个网站data-src 是封面
                        // 检查 src 属性是否存在且不为空
                        if (!string.IsNullOrEmpty(src))
                        {
                            Uri imageUrl = null;
                            // 尝试解析图片的绝对 URL
                            if (Uri.TryCreate(new Uri(websiteUrl), src, out Uri relativeUriResolved))
                            {
                                imageUrl = relativeUriResolved;
                            }
                            else if (Uri.TryCreate(src, UriKind.Absolute, out Uri absoluteUri))
                            {
                                imageUrl = absoluteUri;
                            }
                            else
                            {
                                Console.WriteLine($"跳过无效的图片 src: {src}");
                                continue;
                            }

                            // 检查是否已经处理过这个URL
                            if (uniqueImageUrls.Contains(imageUrl.ToString()))
                            {
                                //Console.WriteLine($"跳过重复图片 URL: {imageUrl}");
                                continue;
                            }
                            // 添加到已处理集合
                            uniqueImageUrls.Add(imageUrl.ToString());
                            // 过滤掉一些非图片链接（可选）
                            string lowerCaseUrl = imageUrl.ToString().ToLower();
                            if (!(lowerCaseUrl.Contains(".jpg") || lowerCaseUrl.Contains(".png")))
                            {
                                //Console.WriteLine($"跳过看起来不是图片的 URL: {imageUrl}");
                                continue; // 如果你想严格过滤，可以取消这行注释
                            }

                            // 5. 下载图片文件
                            Console.WriteLine($"正在下载图片: {imageUrl}");
                            byte[] imageBytes = await client.GetByteArrayAsync(imageUrl);
                            // 生成文件名
                            string fileName = Path.GetFileName(imageUrl.LocalPath);
                            if (string.IsNullOrEmpty(fileName) || !Path.HasExtension(fileName))
                            {
                                string extension = Path.GetExtension(imageUrl.LocalPath);
                                if (string.IsNullOrEmpty(extension))
                                {
                                    extension = ".jpg"; // 默认
                                }
                                fileName = $"{Guid.NewGuid().ToString()}{extension}";
                            }

                            foreach (char invalidChar in Path.GetInvalidFileNameChars())
                            {
                                fileName = fileName.Replace(invalidChar, '_');
                            }
                            if (asyncOperation != null)
                                await asyncOperation.Invoke(fileName, imageBytes);
                            Console.WriteLine($"成功保存图片到: {fileName}");
                            downloadedCount++;
                        }
                    }

                    Console.WriteLine($"\n爬取完成。共找到 {imgElements.Length} 个图片标签，下载了 {downloadedCount} 张图片到下载目录。");
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.StackTrace);
                }
            }
        }
    }

    /// <summary>
    /// 这里是实际用的，上面是折腾过程弄出的案例，包括无头浏览器的内容
    /// </summary>
    public partial class UseWebSpider
    {
        private readonly WebSpider _webSpider;

        public UseWebSpider(WebSpider webSpider)
        {
            _webSpider = webSpider;
        }

        public async Task<ShowSearchPage?> SearchComic(string geturl, int pageIndex)
        {
            ShowSearchPage showSearchPage = new ShowSearchPage();
            List<MangaData> mangas = new List<MangaData>();
            string url = geturl + "_p" + pageIndex + ".html";
            var bodyElement = await _webSpider.ExtractBookDetailContent(url);
            var comicsEles = bodyElement[0].QuerySelectorAll("li.cf");
            string pattern = @"_p(\d+)\.html";
            Regex regex = new Regex(pattern);
            var pagesEles = bodyElement[0].QuerySelectorAll("div.pager a, div.pager span");

            if (pagesEles.Length > 0 && pagesEles.Last().TextContent.Equals("尾頁"))
            {
                //var str = pagesEles.Last().GetAttribute("href");
                var match = regex.Match(pagesEles.Last().OuterHtml);

                if (match.Success)
                {
                    // 如果匹配成功，捕获组 1 (即括号中的 \d+ 匹配到的部分) 包含了我们需要的数字字符串
                    showSearchPage.pageCount = Convert.ToInt32(match.Groups[1].Value);
                }
            }
            else if (pagesEles.Length > 0)
            {
                showSearchPage.pageCount = Convert.ToInt32(pagesEles.Last().TextContent);
            }

            foreach (var item in comicsEles)
            {
                MangaData mangaData = new MangaData();
                SearchComicGetMangaDataCover(item, mangaData);
                SearchComicGetMangaData(item, mangaData);
                mangas.Add(mangaData);
            }

            showSearchPage.mangaDatas = mangas;
            return showSearchPage;
        }

        private void SearchComicGetMangaData(IElement comic, MangaData manga)
        {
            string html = comic.InnerHtml;
            string pattern = @"<dt><a title=""([^""]+)"" href=""/comic/(\d+)/""";
            Match match = Regex.Match(html, pattern);
            manga.Title = match.Success ? match.Groups[1].Value : "N/A";
            manga.ComicId = match.Success ? match.Groups[2].Value : "N/A";
            ApplyUpdateInfoFromHtml(html, manga);

            // Year
            match = Regex.Match(html, @"<strong>年份：</strong><a[^>]+>([^<]+)年</a>");
            if (int.TryParse(match.Success ? match.Groups[1].Value : "N/A", out int parsedYear))
            {
                manga.Year = parsedYear;
            }
            else
            {
                manga.Year = 0; // Or handle the error as appropriate.
            }

            // Region
            match = Regex.Match(html, @"<strong>地區：</strong><a title=""[^""]+""[^>]+>([^<]+)</a>");
            manga.Region = match.Success ? match.Groups[1].Value : "N/A";

            // Genre (multiple values)
            match = Regex.Match(html, @"<strong>類型：</strong>(?:<a[^>]+>[^<]+</a><em>,</em>)*(<a[^>]+>([^<]+)</a>)");
            if (match.Success)
            {
                pattern = @"(?<=<a[^>]*>)([^<]+)(?=</a>)";

                MatchCollection matches = Regex.Matches(match.Value, pattern);

                List<string> types = new List<string>();
                foreach (Match item in matches)
                {
                    manga.Genre += item.Groups[1].Value + ",";
                }
            }

            // Author
            match = Regex.Match(html, @"<a href=""/author/\d+/"" title=""[^""]+"">([^<]+)</a>");
            manga.Author = match.Success ? match.Groups[1].Value : "N/A";

            // Aliases (multiple values)
            MatchCollection aliasMatches = Regex.Matches(html, @"<strong>別名：</strong>(?:<a[^>]+>[^<]+</a><em>,</em>)*(<a[^>]+>([^<]+)</a>)");

            if (aliasMatches.Count > 0)
            {
                // This is a more robust regex for aliases, assuming the structure is consistent:
                match = Regex.Match(html, @"<strong>別名：</strong>(.*?)</span></dd>");
                if (match.Success)
                {
                    string aliasSectionContent = match.Groups[1].Value;
                    MatchCollection specificAliasMatches = Regex.Matches(aliasSectionContent, @"<a[^>]+>([^<]+)</a>");
                    foreach (Match m in specificAliasMatches)
                    {
                        manga.AlternativeTitles += (m.Groups[1].Value) + ",";
                    }
                }
            }

            // Introduction (Synopsis)
            match = Regex.Match(html, @"<strong>簡介：</strong>([^<]+(?:<a[^>]+>[^<]+</a>)?(?:[^<]+)*)\[<a href=""/comic/\d+/"">詳情</a>\]</span>");
            manga.Synopsis = match.Success ? match.Groups[1].Value.Trim() : "N/A";

            match = Regex.Match(html, @"<a href=""([^""]+)"" class=""btn-read"" title=""開始閱讀"">開始閱讀</a>");
            manga.ReadLink = match.Success ? match.Groups[1].Value : "N/A";
        }

        /// <summary>
        /// 匹配漫画状态 更新时间 更新章节
        /// </summary>
        /// <param name="html"></param>
        /// <param name="manga"></param>
        private static void ApplyUpdateInfoFromHtml(string html, MangaData manga)
        {
         
            var match1 = Regex.Match(html, @"最近於\s*\[\s*<span class=""[^""]*"">([^<]+)</span>\s*\]\s*更新至");

            if (match1.Success)
            {
                string dateString = match1.Groups[1].Value.Trim(); // 提取到 "2026-05-14"

                // 2. 解析：格式应为 "yyyy-MM-dd"
                if (DateTime.TryParseExact(dateString, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate1))
                {
                    manga.LastUpdated = parsedDate1;
                }
            }


            var match2 = Regex.Match(html, @"最近於\s*\[\s*<span class=""[^""]*"">([^<]+)</span>\s*\]\s*更新至");

            // 匹配：<strong>漫畫狀態：</strong><span 后面不管带什么属性>(提取内容)</span>
            var statusMatch = Regex.Match(html, @"<strong>漫畫狀態：</strong><span[^>]*>([^<]+)</span>");
            manga.Status = statusMatch.Success ? statusMatch.Groups[1].Value : "未知";


            var chapterMatch = Regex.Match(html, @"更新至\s*\[\s*<a[^>]+>([^<]+)</a>\s*\]");
            manga.LatestChapter = chapterMatch.Success ? chapterMatch.Groups[1].Value : "未知";



        }

        public static void RefreshLatestChapterFromChapters(MangaData manga, List<ChapterData>? chapters)
        {
            if (manga == null || chapters.Count == 0)
                return;

            var latest = chapters
                .Where(c => !string.Equals(c.Type, "番外篇", StringComparison.Ordinal))
                .OrderByDescending(c => c.Index)
                .FirstOrDefault()
                ?? chapters.OrderByDescending(c => c.Index).First();

            if (!string.IsNullOrWhiteSpace(latest.Title))
                manga.LatestChapter = latest.Title.Trim();
        }

        private void SearchComicGetMangaDataCover(IElement comicCover, MangaData manga)
        {
            string htmlSnippet = comicCover.InnerHtml;
            // Regex to extract the image source URL
            string imageSrcPattern = @"<img src=""([^""]*)""";
            Match imageSrcMatch = Regex.Match(htmlSnippet, imageSrcPattern);
            manga.CoverImageUrl = imageSrcMatch.Success ? imageSrcMatch.Groups[1].Value : "";

            // Regex to extract the bcover href link
            string bcoverHrefPattern = @"<a class=""bcover"" href=""([^""]*)""";
            Match bcoverHrefMatch = Regex.Match(htmlSnippet, bcoverHrefPattern);
            manga.ReadLink = bcoverHrefMatch.Success ? bcoverHrefMatch.Groups[1].Value : "";
        }

        public async Task<ComicChapterPageResult?> GetChapters(string href)
        {
            var bodyElement = await _webSpider.ExtractBookDetailContent(href);
            var comicsEles = bodyElement[0].QuerySelectorAll("div.chapter-list");

            if (bodyElement?.Length != 0 && comicsEles.Length == 0)
            {
                try
                {
                    var ele = bodyElement[0].QuerySelector("#__VIEWSTATE");
                    if (ele == null)
                    {
                        throw new NotFoundDataException($"获取__VIEWSTATE错误: {bodyElement[0].TextContent}");
                    }
                    string LzStringJsCode = """
                var LZString=(function(){var f=String.fromCharCode;var keyStrBase64="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/=";var baseReverseDic={};function getBaseValue(alphabet,character){if(!baseReverseDic[alphabet]){baseReverseDic[alphabet]={};for(var i=0;i<alphabet.length;i++){baseReverseDic[alphabet][alphabet.charAt(i)]=i}}return baseReverseDic[alphabet][character]}var LZString={decompressFromBase64:function(input){if(input==null)return"";if(input=="")return null;return LZString._0(input.length,32,function(index){return getBaseValue(keyStrBase64,input.charAt(index))})},_0:function(length,resetValue,getNextValue){var dictionary=[],next,enlargeIn=4,dictSize=4,numBits=3,entry="",result=[],i,w,bits,resb,maxpower,power,c,data={val:getNextValue(0),position:resetValue,index:1};for(i=0;i<3;i+=1){dictionary[i]=i}bits=0;maxpower=Math.pow(2,2);power=1;while(power!=maxpower){resb=data.val&data.position;data.position>>=1;if(data.position==0){data.position=resetValue;data.val=getNextValue(data.index++)}bits|=(resb>0?1:0)*power;power<<=1}switch((next=bits)){case 0:bits=0;maxpower=Math.pow(2,8);power=1;while(power!=maxpower){resb=data.val&data.position;data.position>>=1;if(data.position==0){data.position=resetValue;data.val=getNextValue(data.index++)}bits|=(resb>0?1:0)*power;power<<=1}c=f(bits);break;case 1:bits=0;maxpower=Math.pow(2,16);power=1;while(power!=maxpower){resb=data.val&data.position;data.position>>=1;if(data.position==0){data.position=resetValue;data.val=getNextValue(data.index++)}bits|=(resb>0?1:0)*power;power<<=1}c=f(bits);break;case 2:return""}dictionary[3]=c;w=c;result.push(c);while(true){if(data.index>length){return""}bits=0;maxpower=Math.pow(2,numBits);power=1;while(power!=maxpower){resb=data.val&data.position;data.position>>=1;if(data.position==0){data.position=resetValue;data.val=getNextValue(data.index++)}bits|=(resb>0?1:0)*power;power<<=1}switch((c=bits)){case 0:bits=0;maxpower=Math.pow(2,8);power=1;while(power!=maxpower){resb=data.val&data.position;data.position>>=1;if(data.position==0){data.position=resetValue;data.val=getNextValue(data.index++)}bits|=(resb>0?1:0)*power;power<<=1}dictionary[dictSize++]=f(bits);c=dictSize-1;enlargeIn--;break;case 1:bits=0;maxpower=Math.pow(2,16);power=1;while(power!=maxpower){resb=data.val&data.position;data.position>>=1;if(data.position==0){data.position=resetValue;data.val=getNextValue(data.index++)}bits|=(resb>0?1:0)*power;power<<=1}dictionary[dictSize++]=f(bits);c=dictSize-1;enlargeIn--;break;case 2:return result.join("")}if(enlargeIn==0){enlargeIn=Math.pow(2,numBits);numBits++}if(dictionary[c]){entry=dictionary[c]}else{if(c===dictSize){entry=w+w.charAt(0)}else{return null}}result.push(entry);dictionary[dictSize++]=w+entry.charAt(0);enlargeIn--;w=entry;if(enlargeIn==0){enlargeIn=Math.pow(2,numBits);numBits++}}},};return LZString})();
                """;

                    string code = ele.GetAttribute("value");
                    var LzStringJsCode2 = $$"""var all = LZString.decompressFromBase64("{{code}}")""";
                    var engine = new Engine();
                    engine.Execute(LzStringJsCode);
                    engine.Execute(LzStringJsCode2);
                    string all = engine.GetValue("all").AsString();
                    //var jsResult = engine.Invoke("LZString.decompressFromBase64",code );
                    string htmlContent = all;
                    var config = Configuration.Default.WithDefaultLoader();
                    var context = BrowsingContext.New(config);
                    IDocument document = await context.OpenAsync(req => req.Content(htmlContent));
                    comicsEles = document.QuerySelectorAll("div.chapter-list");
                    //var strrr = jsResult.AsString();
                }
                catch (Jint.Runtime.JavaScriptException jsEx)
                {
                    throw new NotFoundDataException($"JavaScript 错误发生在 LZ-String 解压: {jsEx.Message}", jsEx);
                }
                catch (Exception ex)
                {
                    throw new NotFoundDataException($"获取章节错误: {ex.Message}", ex);
                }
            }
            else if (bodyElement == null || comicsEles.Length == 0)
            {
                return null;
            }
            List<ChapterData> chapters = new List<ChapterData>();
            foreach (var item in comicsEles)
            {
                var previousElement = item;
            re: previousElement = previousElement.PreviousElementSibling;
                if (previousElement != null)
                {
                    if (previousElement.TagName.ToLower() != "h4")
                    {
                        goto re;
                    }
                }
                ChapterData chapter = new ChapterData();
                var type = previousElement.TextContent.ToString();
                GetChapterData(item, chapters, type);
            }

            var pageHtml = bodyElement[0].InnerHtml;
            var updateSnapshot = new MangaData();
            ApplyUpdateInfoFromHtml(pageHtml, updateSnapshot);
            if (string.IsNullOrWhiteSpace(updateSnapshot.LatestChapter))
                RefreshLatestChapterFromChapters(updateSnapshot, chapters);

            return new ComicChapterPageResult
            {
                Chapters = chapters,
                Status = string.IsNullOrWhiteSpace(updateSnapshot.Status) ? null : updateSnapshot.Status,
                LastUpdated = updateSnapshot.LastUpdated,
                LatestChapter = string.IsNullOrWhiteSpace(updateSnapshot.LatestChapter) ? null : updateSnapshot.LatestChapter
            };
        }

        private void GetChapterData(IElement element, List<ChapterData> chapterDatas, string type)
        {
            var aelements = element.QuerySelectorAll("a");

            double startIndex = 0;
            double prevChapterDataIndex = 0;
            foreach (var item in aelements)
            {
                Regex regex = new Regex(@"[-+]?\d*\.?\d+|\d+");
                var chapterData = new ChapterData();
                chapterData.OriginReadLink = (item as IHtmlAnchorElement).Href;
                Match matche = regex.Match(item.QuerySelector("i").TextContent);
                var span = item.QuerySelector("span");
                chapterData.Title = span.InnerHtml.Split("<i>").First();
                chapterData.PageCount = Convert.ToInt32(matche.Value);

                matche = regex.Match(chapterData.Title);
                if (type.ToString() != "番外篇")
                {
                    if (!string.IsNullOrEmpty(matche.Value))
                        chapterData.Index = Convert.ToDouble(matche.Value);
                    else
                        chapterData.Index = prevChapterDataIndex + 1;

                    prevChapterDataIndex = chapterData.Index;
                }

                chapterData.Type = type;
                chapterDatas.Add(chapterData);
            }
        }

        public async Task<List<string>> GetChapterImgScriptParam(string href)
        {
            var bodyElement = await _webSpider.ExtractBookDetailContent(href, "script");
            IElement scriptHtml = null;
            if (bodyElement != null)
                scriptHtml = bodyElement.FirstOrDefault(it => it.TextContent.Length != null && it.TextContent.Length > 100);

            if (scriptHtml == null)
                return null;

            string paramString = "(" + scriptHtml.TextContent.Split("}(").Last().Replace("}))", "})");

            // \(           - 匹配字面量的开括号 '('
            // (            - 开始捕获组1
            //    [\s\S]*?  - 匹配所有字符，非贪婪，直到最近的结束括号
            // )            - 结束捕获组1
            // \)           - 匹配字面量的闭括号 ')'
            string outerPattern = @"\(([\s\S]*)\)"; // 匹配最外层括号内的所有内容

            Match outerMatch = Regex.Match(paramString, outerPattern);

            if (outerMatch.Success)
            {
                // 提取到最外层括号内的所有内容
                string rawParamsContent = outerMatch.Groups[1].Value;
                Console.WriteLine($"成功提取到的原始参数字符串：\n{rawParamsContent}\n");

                List<string> parameters = new List<string>();
                int balance = 0; // 括号 (方括号 [], 花括号 {}, 圆括号 () ) 的平衡计数
                int startIndex = 0;
                bool inString = false; // 标记是否在字符串内部
                char stringDelimiter = '\0'; // 记录当前字符串的引号类型 (' 或 ")

                for (int i = 0; i < rawParamsContent.Length; i++)
                {
                    char c = rawParamsContent[i];

                    if (inString)
                    {
                        // 在字符串内部，检查是否遇到结束引号（并处理转义）
                        if (c == stringDelimiter)
                        {
                            // 简单的转义检查：如果前一个字符是反斜杠，则认为是转义的引号
                            // 这是一个简化，完整的JS转义规则更复杂（如 \\"）
                            if (i > 0 && rawParamsContent[i - 1] == '\\')
                            {
                                // 如果是转义引号，不做任何操作，继续
                            }
                            else
                            {
                                // 非转义引号，字符串结束
                                inString = false;
                            }
                        }
                    }
                    else // 不在字符串内部
                    {
                        if (c == '\'' || c == '\"') // 遇到字符串开始
                        {
                            inString = true;
                            stringDelimiter = c;
                        }
                        else if (c == '(' || c == '[' || c == '{') // 遇到开括号，增加平衡计数
                        {
                            balance++;
                        }
                        else if (c == ')' || c == ']' || c == '}') // 遇到闭括号，减少平衡计数
                        {
                            balance--;
                        }
                        else if (c == ',' && balance == 0) // 只有在顶层（balance为0）的逗号处才进行分割
                        {
                            parameters.Add(rawParamsContent.Substring(startIndex, i - startIndex).Trim());
                            startIndex = i + 1;
                        }
                    }
                }
                // 添加最后一个参数
                if (startIndex < rawParamsContent.Length)
                {
                    parameters.Add(rawParamsContent.Substring(startIndex).Trim());
                }

                return parameters;
            }

            return null;
        }
    }
}
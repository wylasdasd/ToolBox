using WebBlazor.Shared.Models;

namespace WebBlazor.Client.Services
{
    /// <summary>
    /// 客户端轻量漫画辅助逻辑。放在此处是为了不让 Client 因为一个纯 LINQ 方法而引用
    /// BLL.UseWebSpider（会连带 AngleSharp / Jint / PuppeteerSharp 等爬虫依赖进入 WASM）。
    /// </summary>
    public static class ComicMetaHelper
    {
        public static void RefreshLatestChapterFromChapters(MangaData manga, List<ChapterData>? chapters)
        {
            if (chapters == null || chapters.Count == 0)
                return;

            var latest = chapters
                .Where(c => !string.Equals(c.Type, "番外篇", StringComparison.Ordinal))
                .OrderByDescending(c => c.Index)
                .FirstOrDefault()
                ?? chapters.OrderByDescending(c => c.Index).First();

            if (!string.IsNullOrWhiteSpace(latest.Title))
                manga.LatestChapter = latest.Title.Trim();
        }

        public static string? DecodeComicImgData(string originalString)
        {
            var startIndex = originalString.IndexOf('{');
            var endIndex = originalString.LastIndexOf('}');
            return endIndex > startIndex
                ? originalString.Substring(startIndex, endIndex - startIndex + 1)
                : null;
        }
    }
}

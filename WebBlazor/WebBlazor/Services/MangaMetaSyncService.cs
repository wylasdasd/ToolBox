using BLL.BLLModels;
using BLL.ComicBLL;
using System.Net;
using Tools.Web;

namespace WebBlazor.Services
{
    public class MangaMetaSyncService
    {
        private readonly UseWebSpider _webSpider;
        private readonly MangaDataDB _mangaDataDb;

        public MangaMetaSyncService(UseWebSpider webSpider, MangaDataDB mangaDataDb)
        {
            _webSpider = webSpider;
            _mangaDataDb = mangaDataDb;
        }

        public Task<List<string>> GetAllComicIdsAsync() => _mangaDataDb.GetAllComicIdsAsync();

        public async Task<ComicChapterPageResult?> FetchChapterPageAsync(string comicId)
        {
            if (string.IsNullOrWhiteSpace(comicId))
                return null;

            var baseUrl = @"https://tw.manhuagui.com/comic/" + $"{WebUtility.UrlEncode(comicId)}/";
            return await _webSpider.GetChapters(baseUrl);
        }

        public Task<bool> TrySyncMetaAsync(string comicId, ComicChapterPageResult page, bool force = false)
        {
            return _mangaDataDb.TrySyncMangaMetaAsync(
                comicId, page.LastUpdated, page.LatestChapter, page.Status, force);
        }

        public async Task<bool> SyncComicMetaAsync(string comicId, bool force = false)
        {
            var page = await FetchChapterPageAsync(comicId);
            if (page == null)
                return false;

            return await TrySyncMetaAsync(comicId, page, force);
        }
    }
}

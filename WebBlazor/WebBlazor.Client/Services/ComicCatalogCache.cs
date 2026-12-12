using WebBlazor.Shared.Models;
using WebBlazor.Shared.ViewModels;

namespace WebBlazor.Client.Services
{
    /// <summary>
    /// 漫画目录内存缓存。同一会话内从阅读页返回目录时不重复请求 API。
    /// </summary>
    public class ComicCatalogCache
    {
        private readonly Dictionary<string, Entry> _entries = new(StringComparer.OrdinalIgnoreCase);

        public static readonly TimeSpan StorageExpiry = TimeSpan.FromHours(24);

        public static string MangaKey(string comicId) => $"Comic?{comicId}";

        public static string ChaptersKey(string comicId) => $"Comic?{comicId}Chapters";

        public static string CanCollectKey(string comicId) => $"Comic?{comicId}CanCollect";

        private sealed class Entry
        {
            public DisplayChapterVM ViewModel { get; set; } = new();
            public bool CanCollect { get; set; }
        }

        public bool TryGet(string comicId, out DisplayChapterVM viewModel, out bool canCollect)
        {
            if (_entries.TryGetValue(comicId, out var entry)
                && entry.ViewModel.MangaData != null
                && entry.ViewModel.Chapters != null)
            {
                viewModel = entry.ViewModel;
                canCollect = entry.CanCollect;
                return true;
            }

            viewModel = null!;
            canCollect = false;
            return false;
        }

        public List<ChapterData>? TryGetChapters(string comicId)
        {
            return _entries.TryGetValue(comicId, out var entry) ? entry.ViewModel.Chapters : null;
        }

        public void Set(string comicId, DisplayChapterVM viewModel, bool canCollect)
        {
            _entries[comicId] = new Entry
            {
                ViewModel = viewModel,
                CanCollect = canCollect
            };
        }

        public void SetCanCollect(string comicId, bool canCollect)
        {
            if (_entries.TryGetValue(comicId, out var entry))
                entry.CanCollect = canCollect;
        }

        public void UpdateChapters(string comicId, List<ChapterData> chapters)
        {
            if (_entries.TryGetValue(comicId, out var entry))
                entry.ViewModel.Chapters = chapters;
            else
                Set(comicId, new DisplayChapterVM { Chapters = chapters }, false);
        }

        /// <summary>同步 LastUpdated / LatestChapter / Status 到内存目录缓存。</summary>
        public void UpdateMangaMeta(string comicId, DateTime lastUpdated, string? latestChapter, string? status)
        {
            if (!_entries.TryGetValue(comicId, out var entry) || entry.ViewModel.MangaData == null)
                return;

            ApplyMangaMeta(entry.ViewModel.MangaData, lastUpdated, latestChapter, status);
        }

        public static void ApplyMangaMeta(MangaData manga, DateTime lastUpdated, string? latestChapter, string? status)
        {
            if (lastUpdated != default && lastUpdated != DateTime.MinValue)
                manga.LastUpdated = lastUpdated;
            if (!string.IsNullOrWhiteSpace(latestChapter))
                manga.LatestChapter = latestChapter;
            if (!string.IsNullOrWhiteSpace(status))
                manga.Status = status;
        }
    }
}

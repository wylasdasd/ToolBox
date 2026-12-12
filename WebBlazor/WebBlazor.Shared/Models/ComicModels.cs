namespace WebBlazor.Shared.Models
{
    public class MangaData
    {
        public string Title { get; set; } = string.Empty;
        public string ComicId { get; set; } = string.Empty;
        public string AlternativeTitles { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime LastUpdated { get; set; }
        public string LatestChapter { get; set; } = string.Empty;
        public int Year { get; set; }
        public string Region { get; set; } = string.Empty;
        public string Genre { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string Synopsis { get; set; } = string.Empty;
        public string CoverImageUrl { get; set; } = string.Empty;
        public string ReadLink { get; set; } = string.Empty;
    }

    public class ChapterData
    {
        public string Title { get; set; } = string.Empty;
        public double Index { get; set; }
        public int PageCount { get; set; }
        public string ChapterId => OriginReadLink.Replace(".html", "").Split("/").Last();
        public string OriginReadLink { get; set; } = string.Empty;
        public string ReplaceReadLink { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string PrevChapterId { get; set; } = string.Empty;
        public string AfterChapterId { get; set; } = string.Empty;
    }

    public class ImgData
    {
        public int bid { get; set; }
        public string bname { get; set; } = string.Empty;
        public string bpic { get; set; } = string.Empty;
        public int cid { get; set; }
        public string cname { get; set; } = string.Empty;
        public List<string> files { get; set; } = [];
        public bool finished { get; set; }
        public int len { get; set; }
        public string path { get; set; } = string.Empty;
        public int status { get; set; }
        public string block_cc { get; set; } = string.Empty;
        public int nextId { get; set; }
        public int prevId { get; set; }
        public Sl sl { get; set; } = new();
    }

    public class Sl
    {
        public long e { get; set; }
        public string m { get; set; } = string.Empty;
    }

    public class ShowSearchPage
    {
        public List<MangaData> mangaDatas { get; set; } = [];
        public int pageCount { get; set; }
    }

    public class ComicChapterPageResult
    {
        public List<ChapterData>? Chapters { get; set; }
        public string? Status { get; set; }
        public DateTime LastUpdated { get; set; }
        public string? LatestChapter { get; set; }
    }

    public class MangaMetaSyncResult
    {
        public string ComicId { get; set; } = string.Empty;
        public bool InDatabase { get; set; }
        public bool DbUpdated { get; set; }
        public DateTime LastUpdated { get; set; }
        public string? LatestChapter { get; set; }
        public string? Status { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class SearchData
    {
        public SearchData(string searchText, int pageNumber)
        {
            SearchText = searchText;
            PageNumber = pageNumber;
        }

        public string SearchText { get; set; }
        public int PageNumber { get; set; }
    }

    public class SaveReadProgressDto
    {
        public string ComicId { get; set; } = string.Empty;
        public string ChapterId { get; set; } = string.Empty;
        public string? ChapterTitle { get; set; }
    }

    public class UserMangaReadProgress
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string ComicId { get; set; } = string.Empty;
        public string LastReadChapterId { get; set; } = string.Empty;
        public string LastReadChapterTitle { get; set; } = string.Empty;
        public DateTime ReadAt { get; set; }
    }

    public class ReceivedImageData
    {
        public string Type { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = "application/octet-stream";
        public long FileSize { get; set; }
        public string Data { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }
}

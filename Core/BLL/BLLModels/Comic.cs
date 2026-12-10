using SqlSugar;

namespace BLL.BLLModels
{
    [SugarTable("MangaData")]
    public class MangaDataInDB : MangaData
    {
        [SugarColumn(IsPrimaryKey = true)]
        public new string ComicId { get; set; }

        [SqlSugar.SugarColumn(IsEnableUpdateVersionValidation = true
    //,IsOnlyIgnoreInsert = true//禁止插入
    //,IsOnlyIgnoreUpdate = true//禁止更新
    )]//标识版本字段
        public long Ver { get; set; } = 0;

        ///// <summary>
        ///// 是否公开展示
        ///// </summary>
        //public bool IsVisable { get; set; }
        [Navigate(typeof(UserMangaMapping), nameof(UserMangaMapping.ComicId), nameof(UserMangaMapping.UserId))]//注意顺序
        public List<UserExtend> Ownners { get; set; } //不能赋值只能是null
    }

    [SugarTable("User")]
    public class UserExtend : User
    {
        [Navigate(typeof(UserMangaMapping), nameof(UserMangaMapping.UserId), nameof(UserMangaMapping.ComicId))]//注意顺序
        public List<MangaDataInDB> Mangas { get; set; } //不能赋值只能是null
    }

    public class UserMangaMapping
    {
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public new int Id { get; set; }

        public int UserId { get; set; }
        public string ComicId { get; set; }
        public bool IsPublicVisable { get; set; }
    }

    /// <summary>
    /// 用户阅读进度（User × 漫画）。
    /// </summary>
    [SugarTable("UserMangaReadProgress")]
    [SugarIndex("uk_user_comic_read", nameof(UserId), OrderByType.Asc, nameof(ComicId), OrderByType.Asc, true)]
    public class UserMangaReadProgress
    {
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public int Id { get; set; }

        public int UserId { get; set; }

        public string ComicId { get; set; } = "";

        public string LastReadChapterId { get; set; } = "";

        public string LastReadChapterTitle { get; set; } = "";

        public DateTime ReadAt { get; set; }
    }

    public class SaveReadProgressDto
    {
        public string ComicId { get; set; } = "";

        public string ChapterId { get; set; } = "";

        public string? ChapterTitle { get; set; }
    }

    public class MangaData
    {
        /// <summary>
        /// 漫画主标题。
        /// The primary title of the manga.
        /// </summary>
        public string Title { get; set; }

        public string ComicId { get; set; }

        /// <summary>
        /// 漫画的别名或英文名列表。
        /// A list of alternative or English titles for the manga.
        /// </summary>
        public string AlternativeTitles { get; set; } = "";

        /// <summary>
        /// 漫画的连载状态（例如：“连载中”）。
        /// The serialization status of the manga (e.g., "Ongoing", "Completed").
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// 漫画的最新更新时间。
        /// The date and time of the latest update.
        /// </summary>
        public DateTime LastUpdated { get; set; }

        /// <summary>
        /// 漫画的最新章节。
        /// The latest released chapter.
        /// </summary>
        public string LatestChapter { get; set; }

        /// <summary>
        /// 漫画的发布年份。
        /// The year of publication or serialization start.
        /// </summary>
        public int Year { get; set; }

        /// <summary>
        /// 漫画的地区（例如：“日本漫画”）。
        /// The region of origin for the manga (e.g., "Japanese Manga").
        /// </summary>
        public string Region { get; set; }

        /// <summary>
        /// 漫画的类型/题材（例如：“冒险”）。
        /// The genre of the manga (e.g., "Adventure").
        /// </summary>
        public string Genre { get; set; } = "";

        /// <summary>
        /// 漫画的作者。
        /// The author of the manga.
        /// </summary>
        public string Author { get; set; }

        /// <summary>
        /// 漫画的简介或概述。
        /// A brief synopsis or description of the manga.
        /// </summary>
        public string Synopsis { get; set; }

        /// <summary>
        /// 漫画封面图片的URL。
        /// The URL of the manga's cover image.
        /// </summary>
        public string CoverImageUrl { get; set; }

        /// <summary>
        /// 开始阅读漫画的链接URL。
        /// The URL to start reading the manga.
        /// </summary>
        public string ReadLink { get; set; }
    }

    public class ChapterData
    {
        public string Title { get; set; }

        public double Index { get; set; }

        public int PageCount { get; set; }
        public string ChapterId { get => OriginReadLink.Replace(".html", "").Split("/").Last(); }
        public string OriginReadLink { get; set; }

        public string ReplaceReadLink { get; set; }

        /// <summary>
        /// 单行本还是单话还是番外
        /// </summary>
        private string type;

        public string Type
        {
            get { return type; }
            set { type = value; }
        }

        public string PrevChapterId { get; set; }

        public string AfterChapterId { get; set; }
    }

    public class ReceivedImageData // 用于接收服务器推送的图片数据
    {
        public string Type { get; set; } = string.Empty; // 例如 "image_data", "file_start", "file_end", "error"
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = "application/octet-stream";
        public long FileSize { get; set; } = 0;
        public string Data { get; set; } = string.Empty; // Base64 编码的图片数据
        public string Message { get; set; } = string.Empty; // 用于错误或完成消息
    }

    public class ImgData
    {
        public int bid { get; set; }
        public string bname { get; set; }
        public string bpic { get; set; }
        public int cid { get; set; }
        public string cname { get; set; }
        public List<string> files { get; set; }
        public bool finished { get; set; }
        public int len { get; set; }
        public string path { get; set; }
        public int status { get; set; }
        public string block_cc { get; set; }
        public int nextId { get; set; }
        public int prevId { get; set; }
        public Sl sl { get; set; } // Nested object
    }

    public class Sl
    {
        public long e { get; set; }
        public string m { get; set; }
    }

    public class ShowSearchPage
    {
        public List<MangaData> mangaDatas { get; set; }
        public int pageCount { get; set; }
    }

    /// <summary>
    /// 漫画详情页章节列表 + 从同一页 HTML 解析的最新更新信息。
    /// </summary>
    public class ComicChapterPageResult
    {
        public List<ChapterData>? Chapters { get; set; }

        public string? Status { get; set; }

        public DateTime LastUpdated { get; set; }

        public string? LatestChapter { get; set; }
    }

    /// <summary>
    /// 手动同步漫画 meta（源站 → 数据库）的结果。
    /// </summary>
    public class MangaMetaSyncResult
    {
        public string ComicId { get; set; } = "";

        public bool InDatabase { get; set; }

        public bool DbUpdated { get; set; }

        public DateTime LastUpdated { get; set; }

        public string? LatestChapter { get; set; }

        public string? Status { get; set; }

        public string Message { get; set; } = "";
    }

    public class SearchData
    {
        public SearchData(string SearchText, int PageNumber)
        {
            this.SearchText = SearchText;
            this.PageNumber = PageNumber;
        }

        public string SearchText { get; set; }
        public int PageNumber { get; set; }
    }
}
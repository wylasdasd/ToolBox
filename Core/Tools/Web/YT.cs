using YoutubeDLSharp;
using YTSearch.NET;

namespace Tools.Web
{
    public class YT
    {
        public async Task<QueriedYouTubeVideo> GetYouTubeVideoQueryResult(string str = "https://www.youtube.com/watch?v=yXQViqx6GMY")
        {
            var client = new YouTubeSearchClient();
            var result = (await client.GetVideoMetadataAsync(new Uri(str))).Result;
            return result;
            //Console.WriteLine(result.Author); // MariahCareyVEVO
            //Console.WriteLine(result.Category); // Music
            //Console.WriteLine(result.IsCrawlable); // True
            //Console.WriteLine(result.IsFamilyFriendly); // True
            //Console.WriteLine(result.IsLiveContent); // False
            //Console.WriteLine(result.IsPrivate); // False
            //Console.WriteLine(result.IsRatingEnabled); // True
            //Console.WriteLine(result.IsUnlisted); // False
            //Console.WriteLine(result.Length); // 00:03:55
            //Console.WriteLine(result.PublishedDate); // 23/11/2009 12:00:00 am
            //Console.WriteLine(result.UploadedDate); // 23/11/2009 12:00:00 am
            //Console.WriteLine(result.Title); // Mariah Carey - All I Want For Christmas Is You (Official Video)
            //Console.WriteLine(result.Url); // https://www.youtube.com/watch?v=yXQViqx6GMY
            //Console.WriteLine(result.VideoId); // yXQViqx6GMY
            //Console.WriteLine(result.Views); // 731599447
        }

        public async Task<YouTubeVideoSearchResult> SearchYoutubeVideoAsyn(string str)
        {
            var client = new YouTubeSearchClient();
            var results = await client.SearchYoutubeVideoAsync(str);
            return results;
        }

        public async Task YTDownload()
        {
            var ytdl = new YoutubeDL();
            // set the path of yt-dlp and FFmpeg if they're not in PATH or current directory
            ytdl.YoutubeDLPath = "path\\to\\yt-dlp.exe";
            ytdl.FFmpegPath = "path\\to\\ffmpeg.exe";
            // optional: set a different download folder
            ytdl.OutputFolder = "some\\directory\\for\\video\\downloads";
            // download a video
            var res = await ytdl.RunVideoDownload("https://www.youtube.com/watch?v=bq9ghmgqoyc");
            // the path of the downloaded file
            string path = res.Data;
        }
    }
}
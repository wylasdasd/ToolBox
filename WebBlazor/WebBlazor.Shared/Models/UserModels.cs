namespace WebBlazor.Shared.Models
{
    public class User
    {
        public int Id { get; set; }
        public long CreateTime { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = "123456";
        public string Token { get; set; } = string.Empty;
        public bool IsAdmin { get; set; }
        public long Ver { get; set; }
    }

    public class UserBS : User
    {
    }

    public class CollectDTO
    {
        public MangaData mangaData { get; set; } = new();
        public User user { get; set; } = new();
    }
}

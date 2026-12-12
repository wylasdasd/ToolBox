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

    public class ChangePasswordModel
    {
        public ChangePasswordModel(string userName)
        {
            UserName = userName;
        }

        public string UserName { get; set; }
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
        public string ConfirmNewPassword { get; set; } = string.Empty;
    }

    public class CollectDTO
    {
        public MangaData mangaData { get; set; } = new();
        public User user { get; set; } = new();
    }
}

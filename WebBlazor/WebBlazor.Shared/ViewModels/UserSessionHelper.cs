using WebBlazor.Shared.Models;
using WebBlazor.Shared.Services;

namespace WebBlazor.Shared.ViewModels
{
    public static class UserSessionHelper
    {
        public const string TokenKey = "manager_user_token";
        public const string UserKey = "UserBS";

        public static async Task<bool> IsLoggedInAsync(IStorage storage, LayoutVM? layoutVm = null)
        {
            var user = await LoadValidUserAsync(storage, layoutVm);
            return user != null;
        }

        public static async Task<UserBS?> LoadValidUserAsync(IStorage storage, LayoutVM? layoutVm = null)
        {
            var token = await storage.LoadDataAsync<string>(TokenKey);
            if (!JwtAuthHelper.IsTokenValid(token))
            {
                await ClearAsync(storage, layoutVm);
                return null;
            }

            var user = await storage.LoadDataAsync<UserBS>(UserKey);
            if (user == null || string.IsNullOrWhiteSpace(user.UserName))
            {
                await ClearAsync(storage, layoutVm);
                return null;
            }

            if (layoutVm != null)
                layoutVm.UserBS = user;

            return user;
        }

        public static async Task SaveLoginAsync(IStorage storage, LayoutVM layoutVm, UserBS user, string token)
        {
            user.Token = token;
            layoutVm.UserBS = user;

            var lifetime = JwtAuthHelper.GetRemainingLifetime(token, TimeSpan.FromMinutes(30));
            await storage.SaveDataAsync(TokenKey, token, lifetime);
            await storage.SaveDataAsync(UserKey, user, lifetime);
        }

        public static async Task ClearAsync(IStorage storage, LayoutVM? layoutVm = null)
        {
            await storage.RemoveItemAsync(TokenKey);
            await storage.RemoveItemAsync(UserKey);
            if (layoutVm != null)
                layoutVm.UserBS = new UserBS();
        }
    }
}

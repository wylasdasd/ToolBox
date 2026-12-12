namespace WebBlazor.Shared.Services
{
    /// <summary>
    /// API 返回 401 时由 RequestService 调用，用于清除本地会话并跳转登录页。
    /// </summary>
    public interface IUnauthorizedHandler
    {
        Task HandleUnauthorizedAsync();
    }
}

using BlazorHelps.Service;
using Microsoft.AspNetCore.Components;
using ViewModel.BussinesViewModels;

namespace WebBlazor.Services
{
    /// <summary>
    /// Server 端 RequestService 使用的 401 处理（BlazorHelps.IUnauthorizedHandler）。
    /// WASM 侧使用 WebBlazor.Shared.Services.UnauthorizedRedirectHandler。
    /// </summary>
    public class UnauthorizedRedirectHandler : IUnauthorizedHandler
    {
        private static int _handling;

        private readonly IStorage _storage;
        private readonly NavigationManager _navigation;
        private readonly LayoutVM? _layoutVm;

        public UnauthorizedRedirectHandler(
            IStorage storage,
            NavigationManager navigation,
            LayoutVM? layoutVm = null)
        {
            _storage = storage;
            _navigation = navigation;
            _layoutVm = layoutVm;
        }

        public async Task HandleUnauthorizedAsync()
        {
            if (Interlocked.CompareExchange(ref _handling, 1, 0) != 0)
                return;

            try
            {
                await UserSessionHelper.ClearAsync(_storage, _layoutVm);

                var path = new Uri(_navigation.Uri, UriKind.Absolute).AbsolutePath.TrimEnd('/');
                if (string.IsNullOrEmpty(path) || path.Equals("/user/login", StringComparison.OrdinalIgnoreCase))
                    return;

                _navigation.NavigateTo("/user/login", replace: true);
            }
            finally
            {
                Interlocked.Exchange(ref _handling, 0);
            }
        }
    }
}

using BlazorHelps.Service;
using Microsoft.AspNetCore.Components;
using ViewModel.BussinesViewModels;

namespace WebBlazor.Client.Services
{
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

                if (IsLoginPage(_navigation.Uri))
                    return;

                _navigation.NavigateTo("/user/login", replace: true);
            }
            finally
            {
                Interlocked.Exchange(ref _handling, 0);
            }
        }

        private static bool IsLoginPage(string uri)
        {
            var path = new Uri(uri, UriKind.Absolute).AbsolutePath.TrimEnd('/');
            return string.IsNullOrEmpty(path)
                || path.Equals("/user/login", StringComparison.OrdinalIgnoreCase);
        }
    }
}

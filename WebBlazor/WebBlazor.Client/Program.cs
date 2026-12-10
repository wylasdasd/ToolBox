using Blazored.LocalStorage;
using Blazored.SessionStorage;
using BlazorHelps.Service;
using BLL.ComicBLL;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Tools.Web;
using ViewModel.BussinesViewModels;
using WebBlazor.Client.Services;

namespace WebBlazor.Client
{
    public class Program
    {
        private static async Task Main(string[] args)
        {
            var builder = WebAssemblyHostBuilder.CreateDefault(args);

            builder.Services.AddSingleton<SharedDataService<StorageItem<object>, object>>();
            builder.Services.AddSingleton<SearchComicViewModel>();
            builder.Services.AddSingleton<DisplayChapterVM>();
            builder.Services.AddSingleton<ComicCatalogCache>();
            builder.Services.AddSingleton<LayoutVM>();

            builder.Services.AddBlazoredSessionStorageAsSingleton();
            builder.Services.AddBlazoredLocalStorageAsSingleton();
            builder.Services.AddSingleton<DecodeComicData>();

            builder.Services.AddSingleton<IStorage>(serviceProvider =>
            {
                var dependencyService = serviceProvider.GetRequiredService<ISessionStorageService>();
                return new StorageSession(dependencyService);
            });

            builder.Services.AddScoped<IUnauthorizedHandler>(sp =>
                new UnauthorizedRedirectHandler(
                    sp.GetRequiredService<IStorage>(),
                    sp.GetRequiredService<NavigationManager>(),
                    sp.GetService<LayoutVM>()));

            builder.Services.AddTransient<BrowserOriginHandler>();
            builder.Services.AddHttpClient("MyApiClient")
                .AddHttpMessageHandler<BrowserOriginHandler>();

            builder.Services.AddTransient(sp =>
            {
                var client = sp.GetRequiredService<IHttpClientFactory>().CreateClient("MyApiClient");
                var nav = sp.GetRequiredService<NavigationManager>();
                var baseUri = new Uri(nav.BaseUri);
                client.BaseAddress = baseUri;
                ImageHost = baseUri.ToString().TrimEnd('/');
                return new RequestService(
                    client,
                    sp.GetRequiredService<IStorage>(),
                    sp.GetRequiredService<IUnauthorizedHandler>());
            });

            await builder.Build().RunAsync();
        }

        public static string ImageHost = "";
    }
}

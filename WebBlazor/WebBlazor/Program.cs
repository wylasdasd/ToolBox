using Blazored.LocalStorage;
using Blazored.SessionStorage;
using BlazorHelps.Service;
using BLL.BLLModels;
using BLL.ComicBLL;
using BLL.UserBLL;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using SqlSugar;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Tools.Framework.Data;
using Tools.Web;
using ViewModel.BussinesViewModels;
using WebBlazor.Components;
using WebBlazor.Exceptions;
using WebBlazor.Hubs;
using WebBlazor.Middleware;
using WebBlazor.Services;

namespace WebBlazor
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            Log.Logger = new LoggerConfiguration()
                .ReadFrom.Configuration(builder.Configuration)
                .CreateLogger();

            var dbPath = DatabasePathResolver.Resolve(builder.Configuration, builder.Environment);
            Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
            SqliteConfig.SetDatabasePath(dbPath);
            Log.Information("Using SQLite database: {DatabasePath}", dbPath);

            var detailedErrors = builder.Configuration.GetValue<bool>("DetailedErrors");

            builder.Services.AddRazorComponents()
                .AddInteractiveWebAssemblyComponents()
                .AddInteractiveServerComponents(options =>
                {
                    options.DetailedErrors = detailedErrors;
                });

            builder.Services.AddSignalR();
            builder.Logging.AddSerilog();
            builder.Host.UseSerilog();

            builder.Services.AddScoped<UserBS>();
            builder.Services.AddScoped<LayoutVM>();
            builder.Services.AddScoped<IUnauthorizedHandler, WebBlazor.Services.UnauthorizedRedirectHandler>();

            // Client 程序集中的组件（如 DisplayUserIcon）由 Server 渲染，需解析轻量共享层服务
            builder.Services.AddScoped<WebBlazor.Shared.Models.UserBS>();
            builder.Services.AddScoped<WebBlazor.Shared.ViewModels.LayoutVM>();
            builder.Services.AddScoped<WebBlazor.Shared.Services.IStorage>(sp =>
                new WebBlazor.Shared.Services.StorageSession(
                    sp.GetRequiredService<Blazored.SessionStorage.ISessionStorageService>()));
            builder.Services.AddScoped<WebBlazor.Shared.Services.IUnauthorizedHandler,
                WebBlazor.Shared.Services.UnauthorizedRedirectHandler>();

            builder.Services.AddBlazoredSessionStorage();
            builder.Services.AddBlazoredLocalStorage();
            builder.Services.AddScoped<IStorage>(serviceProvider =>
            {
                var dependencyService = serviceProvider.GetRequiredService<Blazored.SessionStorage.ISessionStorageService>();
                return new StorageSession(dependencyService);
            });

            builder.Services.AddHttpClient();
            builder.Services.TryAddSingleton<IHttpContextAccessor, HttpContextAccessor>();
            builder.Services.AddHttpClient("MyApiClient");

            builder.Services.AddTransient(sp =>
            {
                var client = sp.GetRequiredService<IHttpClientFactory>().CreateClient("MyApiClient");
                var navigationManager = sp.GetService<NavigationManager>();
                if (navigationManager != null)
                {
                    client.BaseAddress = new Uri(navigationManager.BaseUri);
                }
                else
                {
                    var httpContext = sp.GetService<IHttpContextAccessor>()?.HttpContext;
                    if (httpContext != null)
                    {
                        client.BaseAddress = new Uri($"{httpContext.Request.Scheme}://{httpContext.Request.Host}/");
                    }
                    else
                    {
                        var baseUrl = builder.Configuration["Application:BaseUrl"] ?? "http://localhost:5169/";
                        if (!baseUrl.EndsWith('/'))
                            baseUrl += "/";
                        client.BaseAddress = new Uri(baseUrl);
                    }
                }

                return new RequestService(
                    client,
                    sp.GetRequiredService<IStorage>(),
                    sp.GetRequiredService<IUnauthorizedHandler>());
            });

            builder.Services.AddTransient<WebBlazor.Shared.Services.RequestService>(sp =>
            {
                var client = sp.GetRequiredService<IHttpClientFactory>().CreateClient("MyApiClient");
                var navigationManager = sp.GetService<NavigationManager>();
                if (navigationManager != null)
                    client.BaseAddress = new Uri(navigationManager.BaseUri);
                else
                {
                    var httpContext = sp.GetService<IHttpContextAccessor>()?.HttpContext;
                    if (httpContext != null)
                        client.BaseAddress = new Uri($"{httpContext.Request.Scheme}://{httpContext.Request.Host}/");
                    else
                        client.BaseAddress = new Uri(
                            (builder.Configuration["Application:BaseUrl"] ?? "http://localhost:5169/").TrimEnd('/') + "/");
                }

                return new WebBlazor.Shared.Services.RequestService(
                    client,
                    sp.GetRequiredService<WebBlazor.Shared.Services.IStorage>(),
                    sp.GetRequiredService<WebBlazor.Shared.Services.IUnauthorizedHandler>());
            });

            builder.Services.AddSingleton<SqlSugarClient>(_ => new SqlSugarClient(SqliteConfig.ConnectionSqliteConfig));

            builder.Services.AddSingleton<FirstVisitIpLoggerMiddleware>(sp =>
                new FirstVisitIpLoggerMiddleware(sp.GetRequiredService<SqlSugarClient>()));
            builder.Services.AddSingleton<CircuitHandler, MyCircuitHandler>();

            builder.Services.AddControllers();
            builder.Services.AddSwaggerGen();
            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
            builder.Services.AddProblemDetails();

            builder.Services.AddHttpClient<WebSpider>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(20);
                client.DefaultRequestHeaders.UserAgent.ParseAdd(
                    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/136.0.0.0 Safari/537.36");
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/xhtml+xml"));
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/xml", 0.9));
                client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("zh-CN,zh;q=0.9,en;q=0.8");
            })
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate | DecompressionMethods.Brotli
            });

            builder.Services.AddScoped<UseWebSpider>();
            builder.Services.AddScoped<MangaDataDB>(sp => new MangaDataDB(sp.GetRequiredService<SqlSugarClient>()));
            builder.Services.AddScoped<MangaMetaSyncService>();

            builder.Services.Configure<OpenListOptions>(
                builder.Configuration.GetSection(OpenListOptions.SectionName));
            builder.Services.AddSingleton<OpenListSettingsService>();
            builder.Services.AddHttpClient("OpenList", client => client.Timeout = TimeSpan.FromMinutes(2));
            builder.Services.AddHttpClient("OpenListUpload", client => client.Timeout = TimeSpan.FromHours(6));
            builder.Services.AddSingleton<OpenListUploadService>();
            builder.Services.AddSingleton<DatabaseFileService>();
#if !DEBUG
            // Debug 已测过；Release 每 2 天后台同步漫画库 meta
            builder.Services.AddHostedService<MangaLibrarySyncBackgroundService>();
#endif

            var jwtSettings = builder.Configuration.GetSection("Jwt");
            var secretKey = jwtSettings["Key"] ?? throw new InvalidOperationException("Jwt:Key is not configured.");
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtSettings["Issuer"],
                    ValidAudience = jwtSettings["Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
                };
            });
            builder.Services.AddAuthorization();

            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<SqlSugarClient>();
                InitDB.CreateDatabaseAndTable(db);
                new InitDB(db).InitTable();

                if (!db.Queryable<User>().Any())
                {
                    var userBll = new UserInDB(db);
                    userBll.InsertData(new User { UserName = "wyl", Password = "123456", IsAdmin = true })
                        .GetAwaiter().GetResult();
                }

                DatabasePathResolver.CleanupOldDatabaseFiles(Path.GetDirectoryName(dbPath)!, dbPath, keep: 3);
                Log.Information("Database cleanup completed. Active database: {DatabasePath}", dbPath);
            }

            if (app.Environment.IsDevelopment())
            {
                app.UseWebAssemblyDebugging();
                app.UseSerilogRequestLogging();
                app.UseSwagger();
                app.UseSwaggerUI();
                app.UseStaticFiles(new StaticFileOptions
                {
                    OnPrepareResponse = ctx =>
                    {
                        ctx.Context.Response.Headers.Append("Cache-Control", "no-cache, no-store, must-revalidate");
                        ctx.Context.Response.Headers.Append("Pragma", "no-cache");
                        ctx.Context.Response.Headers.Append("Expires", "0");
                    }
                });
            }
            else
            {
                app.UseExceptionHandler("/Error");
            }

            app.UseStaticFiles();
            app.UseExceptionHandler();
            app.UseWebSockets();
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseAntiforgery();

            app.MapControllers();
            app.MapHub<ComicImagesHub>("/comicHub");
            app.MapStaticAssets();
            app.MapRazorComponents<App>()
                .AddInteractiveWebAssemblyRenderMode()
                .AddInteractiveServerRenderMode()
                .AddAdditionalAssemblies(typeof(Client._Imports).Assembly);

            try
            {
                Log.Information("Application starting up...");
                app.Run();
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Application terminated unexpectedly.");
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }
    }
}

using Serilog;

namespace WebBlazor.Services
{
    /// <summary>
    /// 每 2 天对 MangaData 表逐本同步 meta；单本间隔 3–5 分钟随机；单本超时跳过。
    /// Debug 编译：启动后 10s 跑第一轮，单本间隔 15s；Release：首次等 2 天，单本间隔 3–5 分钟。
    /// </summary>
    public class MangaLibrarySyncBackgroundService : BackgroundService
    {
        private static readonly TimeSpan CycleInterval = TimeSpan.FromDays(2);
        private static readonly TimeSpan PerComicTimeout = TimeSpan.FromSeconds(30);

#if DEBUG
        private static readonly TimeSpan MinGap = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan MaxGap = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan StartupDelay = TimeSpan.FromSeconds(10);
#else
        private static readonly TimeSpan MinGap = TimeSpan.FromMinutes(3);
        private static readonly TimeSpan MaxGap = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan StartupDelay = TimeSpan.FromDays(2);
#endif

        private readonly IServiceScopeFactory _scopeFactory;
        private int _cycleRunning;

        public MangaLibrarySyncBackgroundService(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            Log.Information(
                "漫画库定时同步已注册：周期 {CycleDays} 天，单本间隔 {GapMin}-{GapMax}，单本超时 {Timeout}s，首次延迟 {Startup}",
                CycleInterval.TotalDays,
                FormatGapForLog(MinGap),
                FormatGapForLog(MaxGap),
                PerComicTimeout.TotalSeconds,
                FormatGapForLog(StartupDelay));

            try
            {
                await Task.Delay(StartupDelay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                await RunOneCycleAsync(stoppingToken);

                try
                {
                    await Task.Delay(CycleInterval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        private async Task RunOneCycleAsync(CancellationToken stoppingToken)
        {
            if (Interlocked.CompareExchange(ref _cycleRunning, 1, 0) != 0)
            {
                Log.Warning("漫画库定时同步：上一轮仍在进行，跳过本轮");
                return;
            }

            try
            {
                using var scope = _scopeFactory.CreateScope();
                var sync = scope.ServiceProvider.GetRequiredService<MangaMetaSyncService>();
                var comicIds = await sync.GetAllComicIdsAsync();

                if (comicIds.Count == 0)
                {
                    Log.Information("漫画库定时同步：MangaData 表为空，跳过");
                    return;
                }

                Log.Information("漫画库定时同步：开始，共 {Count} 本", comicIds.Count);

                var ok = 0;
                var fail = 0;
                var timeout = 0;

                for (var i = 0; i < comicIds.Count; i++)
                {
                    stoppingToken.ThrowIfCancellationRequested();
                    var comicId = comicIds[i];

                    using var scopeOne = _scopeFactory.CreateScope();
                    var syncOne = scopeOne.ServiceProvider.GetRequiredService<MangaMetaSyncService>();

                    var syncTask = syncOne.SyncComicMetaAsync(comicId, force: true);
                    var completed = await Task.WhenAny(syncTask, Task.Delay(PerComicTimeout, stoppingToken));

                    if (completed != syncTask)
                    {
                        timeout++;
                        Log.Warning("漫画库定时同步：超时跳过 [{Index}/{Total}] ComicId={ComicId}",
                            i + 1, comicIds.Count, comicId);
                    }
                    else
                    {
                        try
                        {
                            if (await syncTask)
                                ok++;
                            else
                                fail++;
                        }
                        catch (Exception ex)
                        {
                            fail++;
                            Log.Warning(ex, "漫画库定时同步：失败 [{Index}/{Total}] ComicId={ComicId}",
                                i + 1, comicIds.Count, comicId);
                        }
                    }

                    if (i < comicIds.Count - 1)
                    {
                        var gapMs = Random.Shared.Next((int)MinGap.TotalMilliseconds, (int)MaxGap.TotalMilliseconds + 1);
                        Log.Debug("漫画库定时同步：下一本等待 {GapSeconds}s", gapMs / 1000);
                        await Task.Delay(gapMs, stoppingToken);
                    }
                }

                Log.Information(
                    "漫画库定时同步：完成 成功={Ok} 失败={Fail} 超时={Timeout} 合计={Total}",
                    ok, fail, timeout, comicIds.Count);
            }
            catch (OperationCanceledException)
            {
                Log.Information("漫画库定时同步：已取消");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "漫画库定时同步：本轮异常");
            }
            finally
            {
                Interlocked.Exchange(ref _cycleRunning, 0);
            }
        }

        private static string FormatGapForLog(TimeSpan gap)
        {
            return gap.TotalDays >= 1
                ? $"{gap.TotalDays:0.#}天"
                : gap.TotalMinutes >= 1
                    ? $"{gap.TotalMinutes:0.#}分钟"
                    : $"{gap.TotalSeconds:0.#}秒";
        }
    }
}

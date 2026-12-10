using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;
using Tools.Framework.Data;
using WebBlazor.Services;

namespace WebBlazor.Controllers
{
    [Authorize]
    public class DatabaseController : ApiControllerBase
    {
        private readonly OpenListUploadService _openListUploadService;
        private readonly DatabaseFileService _databaseFileService;
        private readonly OpenListSettingsService _openListSettingsService;
        private readonly SqlSugarClient _db;
        private readonly IHostApplicationLifetime _applicationLifetime;

        public DatabaseController(
            OpenListUploadService openListUploadService,
            DatabaseFileService databaseFileService,
            OpenListSettingsService openListSettingsService,
            SqlSugarClient db,
            IHostApplicationLifetime applicationLifetime)
        {
            _openListUploadService = openListUploadService;
            _databaseFileService = databaseFileService;
            _openListSettingsService = openListSettingsService;
            _db = db;
            _applicationLifetime = applicationLifetime;
        }

        [HttpGet("/api/database/openlist-config")]
        public ActionResult<OpenListConfigResponse> GetOpenListConfig()
            => Ok(_openListSettingsService.GetConfigResponse());

        [HttpPost("/api/database/openlist-config")]
        public ActionResult<OpenListConfigResponse> SaveOpenListConfig([FromBody] OpenListConfigUpdateRequest request)
        {
            _openListSettingsService.Save(request);
            return Ok(_openListSettingsService.GetConfigResponse());
        }

        [HttpGet("/api/database/openlist-backups")]
        public async Task<ActionResult<IReadOnlyList<OpenListRemoteItem>>> ListOpenListBackups(CancellationToken cancellationToken)
        {
            if (!_openListSettingsService.GetOptions().IsConfigured)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    message = "OpenList 未配置，请先保存 OpenList 设置。"
                });
            }

            var items = await _openListUploadService.ListRemoteItemsAsync(cancellationToken: cancellationToken);
            var backups = items
                .Where(item => !item.IsDir && item.Name.EndsWith(".db", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return Ok(backups);
        }

        [HttpPost("/api/database/upload-openlist")]
        public async Task<ActionResult<DatabaseUploadResult>> UploadToOpenList(
            [FromQuery] string? fileName = null,
            CancellationToken cancellationToken = default)
        {
            if (!_openListSettingsService.GetOptions().IsConfigured)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    message = "OpenList 未配置，请先保存 OpenList 设置。"
                });
            }

            var dbPath = SqliteConfig.DatabasePath;
            if (string.IsNullOrWhiteSpace(dbPath) || !System.IO.File.Exists(dbPath))
                return NotFound(new { message = "本地数据库文件不存在。" });

            var remoteFileName = string.IsNullOrWhiteSpace(fileName)
                ? $"SqliteDatabase-{DateTime.Now:yyyyMMdd-HHmmss}.db"
                : fileName.Trim();

            string? snapshotPath = null;
            try
            {
                snapshotPath = _databaseFileService.CreateUploadSnapshot(_db);
                var fileInfo = new FileInfo(snapshotPath);
                var remotePath = await _openListUploadService.UploadFileAsync(snapshotPath, remoteFileName, cancellationToken);

                return Ok(new DatabaseUploadResult
                {
                    LocalPath = dbPath,
                    RemotePath = remotePath,
                    SizeBytes = fileInfo.Length,
                    UploadedAt = DateTime.UtcNow
                });
            }
            finally
            {
                if (!string.IsNullOrWhiteSpace(snapshotPath))
                    DatabaseFileService.TryDeleteFile(snapshotPath);
            }
        }

        [HttpPost("/api/database/download-openlist")]
        public async Task<ActionResult<DatabaseDownloadResult>> DownloadFromOpenList(
            [FromQuery] string? remotePath = null,
            [FromQuery] string? fileName = null,
            [FromQuery] bool latest = false,
            CancellationToken cancellationToken = default)
        {
            if (!_openListSettingsService.GetOptions().IsConfigured)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    message = "OpenList 未配置，请先保存 OpenList 设置。"
                });
            }

            var dbPath = SqliteConfig.DatabasePath;
            if (string.IsNullOrWhiteSpace(dbPath))
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "本地数据库路径未初始化。" });

            string resolvedRemotePath;
            try
            {
                resolvedRemotePath = await _openListUploadService.ResolveRemoteDatabasePathAsync(
                    remotePath, fileName, latest, cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }

            var targetDirectory = Path.GetDirectoryName(dbPath)!;
            Directory.CreateDirectory(targetDirectory);
            var downloadPath = Path.Combine(targetDirectory, DatabasePathResolver.BuildDownloadFileName());

            try
            {
                var downloadedSize = await _openListUploadService.DownloadFileToPathAsync(
                    resolvedRemotePath, downloadPath, cancellationToken);

                await DatabaseFileService.ValidateSqliteFileAsync(downloadPath, cancellationToken);

                return Ok(new DatabaseDownloadResult
                {
                    RemotePath = resolvedRemotePath,
                    LocalPath = downloadPath,
                    SizeBytes = downloadedSize,
                    DownloadedAt = DateTime.UtcNow,
                    RequiresRestart = true,
                    Message = $"已下载到 {Path.GetFileName(downloadPath)}。请手动重启应用后才会连接新数据库。"
                });
            }
            catch (InvalidOperationException ex)
            {
                DatabaseFileService.TryDeleteFile(downloadPath);
                return BadRequest(new { message = ex.Message });
            }
            catch (FileNotFoundException ex)
            {
                DatabaseFileService.TryDeleteFile(downloadPath);
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpPost("/api/database/restart-application")]
        public ActionResult<DatabaseRestartResult> RestartApplication()
        {
            _ = Task.Run(async () =>
            {
                await Task.Delay(800);
                _applicationLifetime.StopApplication();
            });

            return Accepted(new DatabaseRestartResult
            {
                Message = "应用即将重启。Docker 环境需配置 restart 策略；本地调试请手动重新运行。"
            });
        }
    }

    public class DatabaseUploadResult
    {
        public string LocalPath { get; set; } = string.Empty;

        public string RemotePath { get; set; } = string.Empty;

        public long SizeBytes { get; set; }

        public DateTime UploadedAt { get; set; }
    }

    public class DatabaseDownloadResult
    {
        public string RemotePath { get; set; } = string.Empty;

        public string LocalPath { get; set; } = string.Empty;

        public long SizeBytes { get; set; }

        public DateTime DownloadedAt { get; set; }

        public bool RequiresRestart { get; set; }

        public string Message { get; set; } = string.Empty;
    }

    public class DatabaseRestartResult
    {
        public string Message { get; set; } = string.Empty;
    }
}

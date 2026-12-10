using SqlSugar;
using System.Text;
using Tools.Framework.Data;

namespace WebBlazor.Services
{
    public class DatabaseFileService
    {
        public string CreateUploadSnapshot(SqlSugarClient db)
        {
            var sourcePath = SqliteConfig.DatabasePath;
            if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
                throw new FileNotFoundException("本地数据库文件不存在。", sourcePath);

            var directory = Path.GetDirectoryName(sourcePath)!;
            Directory.CreateDirectory(directory);

            var snapshotPath = Path.Combine(directory, $".upload-{Guid.NewGuid():N}.db");
            var escapedPath = snapshotPath.Replace("'", "''");

            db.Ado.ExecuteCommand($"VACUUM INTO '{escapedPath}'");

            if (!File.Exists(snapshotPath) || new FileInfo(snapshotPath).Length <= 0)
            {
                TryDeleteFile(snapshotPath);
                throw new InvalidOperationException("创建数据库快照失败。");
            }

            return snapshotPath;
        }

        public static async Task ValidateSqliteFileAsync(string filePath, CancellationToken cancellationToken = default)
        {
            var fileInfo = new FileInfo(filePath);
            if (fileInfo.Length < 16)
                throw new InvalidOperationException("文件不是有效的 SQLite 数据库（文件过小）。");

            await using var stream = File.OpenRead(filePath);
            var header = new byte[16];
            var read = await stream.ReadAsync(header.AsMemory(0, 16), cancellationToken);
            if (read < 16)
                throw new InvalidOperationException("文件不是有效的 SQLite 数据库（无法读取文件头）。");

            var headerText = Encoding.ASCII.GetString(header);
            if (!headerText.StartsWith("SQLite format 3", StringComparison.Ordinal))
                throw new InvalidOperationException("文件不是有效的 SQLite 数据库。");
        }

        public static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
            }
        }
    }
}

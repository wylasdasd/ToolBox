using System.Globalization;
using System.Text.RegularExpressions;

namespace WebBlazor.Services
{
    public static class DatabasePathResolver
    {
        public const string BaseFileName = "SqliteDatabase";
        private const string TimestampFormat = "yyyyMMdd-HHmmss";
        private static readonly Regex TimestampFileRegex = new(
            @"^SqliteDatabase\+(\d{8}-\d{6})\.db$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static string ResolveDataDirectory(IConfiguration configuration, IWebHostEnvironment environment)
        {
            var configured = configuration["Database:Path"];
            if (!string.IsNullOrWhiteSpace(configured))
            {
                var configuredPath = Path.IsPathRooted(configured)
                    ? Path.GetFullPath(configured)
                    : Path.GetFullPath(Path.Combine(environment.ContentRootPath, configured));
                return Path.GetDirectoryName(configuredPath)!;
            }

            return Path.GetFullPath(Path.Combine(
                environment.ContentRootPath, "..", "..", "Data"));
        }

        public static string Resolve(IConfiguration configuration, IWebHostEnvironment environment)
        {
            var directory = ResolveDataDirectory(configuration, environment);
            Directory.CreateDirectory(directory);
            return SelectLatestDatabaseFile(directory);
        }

        public static string SelectLatestDatabaseFile(string directory)
        {
            var candidates = ListDatabaseCandidates(directory)
                .OrderByDescending(item => item.SortKey)
                .ThenByDescending(item => item.FullPath, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (candidates.Count == 0)
                return Path.Combine(directory, $"{BaseFileName}.db");

            return candidates[0].FullPath;
        }

        public static string BuildDownloadFileName()
            => $"{BaseFileName}+{DateTime.Now.ToString(TimestampFormat, CultureInfo.InvariantCulture)}.db";

        public static void CleanupOldDatabaseFiles(string directory, string activeDatabasePath, int keep = 3)
        {
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
                return;

            var activePath = Path.GetFullPath(activeDatabasePath);
            var keepPaths = ListDatabaseCandidates(directory)
                .OrderByDescending(item => item.SortKey)
                .ThenByDescending(item => item.FullPath, StringComparer.OrdinalIgnoreCase)
                .Take(keep)
                .Select(item => Path.GetFullPath(item.FullPath))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            keepPaths.Add(activePath);

            foreach (var candidate in ListDatabaseCandidates(directory))
            {
                var fullPath = Path.GetFullPath(candidate.FullPath);
                if (keepPaths.Contains(fullPath))
                    continue;

                DeleteDatabaseFileSet(fullPath);
            }
        }

        public static IReadOnlyList<DatabaseFileCandidate> ListDatabaseCandidates(string directory)
        {
            if (!Directory.Exists(directory))
                return Array.Empty<DatabaseFileCandidate>();

            var result = new List<DatabaseFileCandidate>();
            foreach (var filePath in Directory.EnumerateFiles(directory, $"{BaseFileName}*.db"))
            {
                var fileName = Path.GetFileName(filePath);
                if (string.IsNullOrWhiteSpace(fileName))
                    continue;

                if (fileName.Contains(".bak.", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (fileName.StartsWith(".", StringComparison.Ordinal))
                    continue;

                if (TryGetSortKey(filePath, fileName, out var sortKey))
                {
                    result.Add(new DatabaseFileCandidate(filePath, sortKey));
                }
            }

            return result;
        }

        private static bool TryGetSortKey(string filePath, string fileName, out DateTime sortKey)
        {
            var match = TimestampFileRegex.Match(fileName);
            if (match.Success &&
                DateTime.TryParseExact(
                    match.Groups[1].Value,
                    TimestampFormat,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeLocal,
                    out sortKey))
            {
                return true;
            }

            if (fileName.Equals($"{BaseFileName}.db", StringComparison.OrdinalIgnoreCase))
            {
                sortKey = File.Exists(filePath)
                    ? File.GetLastWriteTime(filePath)
                    : DateTime.MinValue;
                return true;
            }

            sortKey = default;
            return false;
        }

        public static void DeleteDatabaseFileSet(string databasePath)
        {
            TryDeleteFile(databasePath);
            TryDeleteFile(databasePath + "-wal");
            TryDeleteFile(databasePath + "-shm");
        }

        private static void TryDeleteFile(string path)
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

    public sealed record DatabaseFileCandidate(string FullPath, DateTime SortKey);
}

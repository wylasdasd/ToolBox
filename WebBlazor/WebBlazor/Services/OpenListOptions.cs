namespace WebBlazor.Services
{
    public class OpenListOptions
    {
        public const string SectionName = "OpenList";

        public string BaseUrl { get; set; } = string.Empty;

        public string Token { get; set; } = string.Empty;

        public string RemoteDirectory { get; set; } = "/";

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(BaseUrl) &&
            !string.IsNullOrWhiteSpace(Token) &&
            !string.IsNullOrWhiteSpace(RemoteDirectory);

        public string NormalizedBaseUrl => BaseUrl.Trim().TrimEnd('/');

        public string NormalizedRemoteDirectory => NormalizeDirectory(RemoteDirectory);

        public static string NormalizeDirectory(string? value)
        {
            var trimmed = (value ?? string.Empty).Trim().Replace('\\', '/');
            if (string.IsNullOrWhiteSpace(trimmed))
                return "/";

            if (!trimmed.StartsWith('/'))
                trimmed = "/" + trimmed;

            while (trimmed.Contains("//", StringComparison.Ordinal))
                trimmed = trimmed.Replace("//", "/", StringComparison.Ordinal);

            if (trimmed.Length > 1)
                trimmed = trimmed.TrimEnd('/');

            return trimmed;
        }

        public static string CombineRemotePath(string directory, string fileName)
        {
            var normalizedDirectory = NormalizeDirectory(directory);
            var safeFileName = fileName.Replace('\\', '/').TrimStart('/');
            return normalizedDirectory == "/"
                ? "/" + safeFileName
                : normalizedDirectory + "/" + safeFileName;
        }
    }
}

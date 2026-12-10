using System.Text.Json;
using Tools.Framework.Data;

namespace WebBlazor.Services
{
    public class OpenListSettingsService
    {
        private readonly object _lock = new();
        private readonly string _configFilePath;
        private OpenListOptions _options;

        public OpenListSettingsService(IConfiguration configuration)
        {
            var dbDirectory = Path.GetDirectoryName(SqliteConfig.DatabasePath) ?? AppContext.BaseDirectory;
            Directory.CreateDirectory(dbDirectory);
            _configFilePath = Path.Combine(dbDirectory, "openlist-config.json");
            _options = LoadFromConfiguration(configuration);
            TryLoadFromFile();
        }

        public OpenListOptions GetOptions()
        {
            lock (_lock)
            {
                return new OpenListOptions
                {
                    BaseUrl = _options.BaseUrl,
                    Token = _options.Token,
                    RemoteDirectory = _options.RemoteDirectory
                };
            }
        }

        public OpenListConfigResponse GetConfigResponse()
        {
            lock (_lock)
            {
                return new OpenListConfigResponse
                {
                    BaseUrl = _options.BaseUrl,
                    RemoteDirectory = _options.RemoteDirectory,
                    IsConfigured = _options.IsConfigured,
                    HasToken = !string.IsNullOrWhiteSpace(_options.Token)
                };
            }
        }

        public void Save(OpenListConfigUpdateRequest request)
        {
            lock (_lock)
            {
                _options.BaseUrl = request.BaseUrl?.Trim() ?? string.Empty;
                _options.RemoteDirectory = string.IsNullOrWhiteSpace(request.RemoteDirectory)
                    ? "/"
                    : request.RemoteDirectory.Trim();

                if (!string.IsNullOrWhiteSpace(request.Token))
                    _options.Token = request.Token.Trim();

                PersistToFile();
            }
        }

        private static OpenListOptions LoadFromConfiguration(IConfiguration configuration)
        {
            var section = configuration.GetSection(OpenListOptions.SectionName);
            return new OpenListOptions
            {
                BaseUrl = section["BaseUrl"] ?? string.Empty,
                Token = section["Token"] ?? string.Empty,
                RemoteDirectory = section["RemoteDirectory"] ?? "/"
            };
        }

        private void TryLoadFromFile()
        {
            if (!File.Exists(_configFilePath))
                return;

            try
            {
                var json = File.ReadAllText(_configFilePath);
                var saved = JsonSerializer.Deserialize<OpenListConfigFileModel>(json);
                if (saved == null)
                    return;

                if (!string.IsNullOrWhiteSpace(saved.BaseUrl))
                    _options.BaseUrl = saved.BaseUrl.Trim();

                if (!string.IsNullOrWhiteSpace(saved.Token))
                    _options.Token = saved.Token.Trim();

                if (!string.IsNullOrWhiteSpace(saved.RemoteDirectory))
                    _options.RemoteDirectory = saved.RemoteDirectory.Trim();
            }
            catch
            {
            }
        }

        private void PersistToFile()
        {
            var model = new OpenListConfigFileModel
            {
                BaseUrl = _options.BaseUrl,
                Token = _options.Token,
                RemoteDirectory = _options.RemoteDirectory
            };
            var json = JsonSerializer.Serialize(model, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_configFilePath, json);
        }

        private sealed class OpenListConfigFileModel
        {
            public string BaseUrl { get; set; } = string.Empty;
            public string Token { get; set; } = string.Empty;
            public string RemoteDirectory { get; set; } = "/";
        }
    }

    public class OpenListConfigResponse
    {
        public string BaseUrl { get; set; } = string.Empty;

        public string RemoteDirectory { get; set; } = "/";

        public bool IsConfigured { get; set; }

        public bool HasToken { get; set; }
    }

    public class OpenListConfigUpdateRequest
    {
        public string? BaseUrl { get; set; }

        public string? Token { get; set; }

        public string? RemoteDirectory { get; set; }
    }
}

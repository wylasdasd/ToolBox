using CommonHelp;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using ToolBox.Services.Ai;

namespace ToolBox.Web.Client.Services;

public sealed class BrowserAiApiKeyService(
    IJSRuntime jsRuntime,
    NavigationManager navigationManager) : IAiApiKeyService
{
    /// <summary>与原 AiKeyLocalStorageCrypto 一致的密钥派生前缀，保证旧密文可继续解密。</summary>
    private const string KeyMaterialPrefix = "ToolBox.AiKey.v1|";

    private static string StorageKey(AiProviderKind provider) =>
        $"toolbox_{AiProviderCatalog.GetApiKeyStorageName(provider)}";

    private string OriginContext => navigationManager.BaseUri;

    public async Task<string?> GetApiKeyAsync(AiProviderKind provider)
    {
        try
        {
            var stored = await jsRuntime.InvokeAsync<string?>("toolboxAiKeys.get", StorageKey(provider));
            if (stored == null)
                return null;

            if (!AesGcmCryptoHelp.TryDecrypt(stored, OriginContext, out var plaintext, KeyMaterialPrefix) ||
                plaintext == null)
                return null;

            return plaintext;
        }
        catch
        {
            return null;
        }
    }

    public async Task SaveApiKeyAsync(AiProviderKind provider, string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new ArgumentException("API Key 不能为空。", nameof(apiKey));

        var encrypted = AesGcmCryptoHelp.Encrypt(apiKey.Trim(), OriginContext, KeyMaterialPrefix);
        await jsRuntime.InvokeVoidAsync("toolboxAiKeys.set", StorageKey(provider), encrypted);
    }

    public async Task ClearApiKeyAsync(AiProviderKind provider)
    {
        await jsRuntime.InvokeVoidAsync("toolboxAiKeys.remove", StorageKey(provider));
    }
}

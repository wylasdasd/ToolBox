using System.Text;
using CommonHelp;

namespace TestCommonHelp;

public class EncodingTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Base64_EncodeDecode_RoundTrips(bool urlSafe)
    {
        const string plain = "工具箱 + / ?";

        var encoded = Base64Help.Encode(plain, urlSafe);
        Assert.True(encoded.IsSuccess);
        if (urlSafe)
            Assert.False(encoded.Value!.Contains('='));

        var decoded = Base64Help.Decode(encoded.Value, urlSafe);
        Assert.True(decoded.IsSuccess);
        Assert.Equal(plain, decoded.Value);
    }

    [Fact]
    public void Base64_Decode_RejectsInvalidInput()
    {
        var result = Base64Help.Decode("!!!", false);

        Assert.False(result.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
    }

    [Fact]
    public void UrlCodec_SupportsRfc3986AndWebUtilityModes()
    {
        const string plain = "a b&c=中文";

        var strict = UrlCodecHelp.Encode(plain, true);
        var loose = UrlCodecHelp.Encode(plain, false);

        Assert.True(strict.IsSuccess);
        Assert.True(loose.IsSuccess);
        Assert.Contains("%20", strict.Value, StringComparison.Ordinal);
        Assert.True(loose.Value!.Contains('+'));
        Assert.Equal(plain, UrlCodecHelp.Decode(strict.Value, true).Value);
        Assert.Equal(plain, UrlCodecHelp.Decode(loose.Value, false).Value);
    }

    [Fact]
    public void EncodingHelp_HexRoundTrip_AndUnknownIdFallsBackToUtf8()
    {
        var bytes = Encoding.UTF8.GetBytes("中文");
        var hex = EncodingHelp.FormatHexBytes(bytes);

        Assert.Equal(bytes, EncodingHelp.ParseHexBytes(hex));
        Assert.Equal("utf-8", EncodingHelp.GetEncoding("does-not-exist").WebName);
        Assert.Equal(bytes, EncodingHelp.ParseHexBytes("E4 B8 AD E6 96 87"));
    }

    [Fact]
    public void TextHexHelp_EncodeDecode_RoundTripsChineseText()
    {
        const string text = "中文 ABC";

        var encoded = TextHexHelp.EncodeTextToHex(text, "utf-8", "continuous", true, false, false);
        Assert.True(encoded.IsSuccess);

        var decoded = TextHexHelp.DecodeHexToText(encoded.Value!.HexInput, "utf-8");
        Assert.True(decoded.IsSuccess);
        Assert.Equal(text, decoded.Value!.Output);
    }

    [Fact]
    public void JwtParseHelp_Parse_ReadsHeaderPayloadAndExpiry()
    {
        var header = Base64Url("""{"alg":"none","typ":"JWT"}""");
        var payload = Base64Url("""{"sub":"wyl","exp":4102444800}""");
        var token = $"{header}.{payload}.signature";

        var result = JwtParseHelp.Parse(token);

        Assert.True(result.IsSuccess);
        Assert.Contains("none", result.Value!.HeaderJson, StringComparison.Ordinal);
        Assert.Contains("wyl", result.Value.PayloadJson, StringComparison.Ordinal);
        Assert.False(string.IsNullOrWhiteSpace(result.Value.ExpiryUtc));
    }

    [Fact]
    public void JwtParseHelp_Parse_RejectsTokenWithoutThreeParts()
    {
        Assert.False(JwtParseHelp.Parse("a.b").IsSuccess);
        Assert.False(JwtParseHelp.Parse("").IsSuccess);
    }

    [Fact]
    public void MimeHelp_DetectGuessAndDataUrl_RoundTrip()
    {
        Assert.Equal("image/png", MimeHelp.GuessContentType("a.PNG"));
        Assert.Equal("application/json", MimeHelp.GuessContentType("b.json"));
        Assert.Equal("text/plain", MimeHelp.GuessContentType("c.unknown"));
        Assert.Equal("image/png", MimeHelp.DetectImageMimeType("iVBORw0KGgoAAAANS"));
        Assert.Equal(string.Empty, MimeHelp.DetectImageMimeType("not-an-image"));
        Assert.True(MimeHelp.IsValidBase64("aGVsbG8="));
        Assert.False(MimeHelp.IsValidBase64("aGVsb-G!"));

        var dataUrl = MimeHelp.BuildDataUrl("image/png", [1, 2, 3]);
        Assert.True(MimeHelp.TryParseDataUrl(dataUrl, out var normalized, out var base64, out var mime));
        Assert.Equal("image/png", mime);
        Assert.Equal(dataUrl, normalized);
        Assert.True(MimeHelp.IsValidBase64(base64));
    }

    [Fact]
    public void AesGcmCryptoHelp_EncryptDecrypt_RoundTripAndWrongContextFails()
    {
        const string context = "https://example.com/";
        var encrypted = AesGcmCryptoHelp.Encrypt("secret-token", context);

        Assert.StartsWith(AesGcmCryptoHelp.EncryptedPrefix, encrypted, StringComparison.Ordinal);
        Assert.True(AesGcmCryptoHelp.TryDecrypt(encrypted, context, out var plain));
        Assert.Equal("secret-token", plain);
        Assert.False(AesGcmCryptoHelp.TryDecrypt(encrypted, "https://other.com/", out _));
        Assert.False(AesGcmCryptoHelp.TryDecrypt("v1:broken", context, out _));
    }

    [Fact]
    public void EndianHexHelp_ConvertValueToHex_AndBack()
    {
        var be = EndianHexHelp.ConvertValueToHex("305419896", "uint32", true, false);
        var le = EndianHexHelp.ConvertValueToHex("305419896", "uint32", false, false);

        Assert.True(be.IsSuccess);
        Assert.True(le.IsSuccess);
        Assert.Equal("12 34 56 78", be.Value!.HexOutput);
        Assert.Equal("78 56 34 12", le.Value!.HexOutput);
        Assert.Equal("305419896", EndianHexHelp.ConvertHexToValue(be.Value!.HexOutput, "uint32", true).Value!.DecimalOutput);
    }

    private static string Base64Url(string value) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(value)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

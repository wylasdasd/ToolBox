using System.Text.Json;
using System.Text.Json.Serialization;
using AIRouter.Tools.Tooling;
using CommonHelp;

namespace TestCommonHelp;

public class ResultAndJsonTests
{
    [Fact]
    public void Result_Ok_And_Fail_CarryValueOrError()
    {
        var ok = Result<int>.Ok(42);
        var fail = Result<int>.Fail("出错了");

        Assert.True(ok.IsSuccess);
        Assert.Equal(42, ok.Value);
        Assert.Null(ok.Error);
        Assert.False(fail.IsSuccess);
        Assert.Equal(0, fail.Value);
        Assert.Equal("出错了", fail.Error);
    }

    [Fact]
    public void HttpResult_IsSuccess_DependsOnStatusCode()
    {
        Assert.True(HttpResult<string>.Ok("ok").IsSuccess);
        Assert.True(HttpResult<string>.Ok("created", 201).IsSuccess);
        Assert.False(HttpResult<string>.Fail("no", 404).IsSuccess);

        var fail = HttpResult<string>.Fail("no", 404);
        Assert.Equal(404, fail.Code);
        Assert.Equal("no", fail.Error);
    }

    [Fact]
    public void JsonExtensions_RoundTrip_WithLenientOptions()
    {
        var source = new SampleModel { Name = "工具箱", Count = 2 };
        var json = source.JsonSe(JsonExtensions.IndentedRelaxedOptions);

        var restored = json.JsonDe<SampleModel>(JsonExtensions.LenientDeserializeOptions);

        Assert.NotNull(restored);
        Assert.Equal(source.Name, restored!.Name);
        Assert.Equal(source.Count, restored.Count);
    }

    [Fact]
    public void JsonExtensions_LowerCaseOptions_UsesLowercaseNamesAndRelaxedEscaping()
    {
        var json = new SampleModel { Name = "工具箱", Count = 2 }
            .JsonSe(JsonExtensions.IndentedLowerCaseOptions);

        Assert.Contains("\"name\": \"工具箱\"", json, StringComparison.Ordinal);
        Assert.Contains("\"count\": 2", json, StringComparison.Ordinal);
    }

    [Fact]
    public void JsonExtensions_CompactRelaxedOptions_ProducesSingleLine()
    {
        var json = new SampleModel { Name = "A", Count = 1 }.JsonSe(JsonExtensions.CompactRelaxedOptions);

        Assert.DoesNotContain('\n', json);
        Assert.Contains("\"Name\":\"A\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void JsonElementHelp_Getters_HandleValuesAndMissingProperties()
    {
        using var doc = JsonDocument.Parse("""
            {"name":"工具箱","count":3,"ratio":1.5,"ok":true,"tags":["a","b"],"nested":{"x":1}}
            """);
        var root = doc.RootElement;

        Assert.Equal("工具箱", JsonElementHelp.GetString(root, "name"));
        Assert.Equal(3, JsonElementHelp.GetInt32(root, "count"));
        Assert.Equal(1.5, JsonElementHelp.GetDouble(root, "ratio"));
        Assert.True(JsonElementHelp.GetBool(root, "ok"));
        Assert.Equal(["a", "b"], JsonElementHelp.GetStringList(root, "tags"));
        Assert.True(JsonElementHelp.TryGetObject(root, "nested", out var nested));
        Assert.Equal(1, JsonElementHelp.GetInt32(nested, "x"));

        Assert.Null(JsonElementHelp.GetString(root, "missing"));
        Assert.Null(JsonElementHelp.GetInt32(root, "missing"));
        Assert.False(JsonElementHelp.TryGetArray(root, "missing", out _));
    }

    [Fact]
    public void JsonElementHelp_TryParse_RejectsInvalidJson()
    {
        Assert.True(JsonElementHelp.TryParse("{\"a\":1}", out var doc));
        Assert.NotNull(doc);
        doc!.Dispose();
        Assert.False(JsonElementHelp.TryParse("not json", out var bad));
        Assert.Null(bad);
    }

    [Fact]
    public void FlexibleBoolConverter_AcceptsStringsAndNumbers()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new FlexibleBoolConverter());

        Assert.True(JsonSerializer.Deserialize<bool>("\"true\"", options));
        Assert.True(JsonSerializer.Deserialize<bool>("1", options));
        Assert.True(JsonSerializer.Deserialize<bool>("\"1\"", options));
        Assert.False(JsonSerializer.Deserialize<bool>("\"yes\"", options));
    }

    [Fact]
    public void MarkdownJsonHelp_NormalizeToJson_StripsFenceAndKeepsJson()
    {
        var json = MarkdownJsonHelp.NormalizeToJson("说明\n```json\n{\"名称\":\"工具箱\"}\n```\n结束");

        Assert.Contains("\"名称\": \"工具箱\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void MarkdownJsonHelp_StripCodeFence_TrimsPlainText()
    {
        Assert.Equal("{\"a\":1}", MarkdownJsonHelp.StripCodeFence("  {\"a\":1}  "));
        Assert.Equal("{\"a\":1}", MarkdownJsonHelp.StripCodeFence("```\n{\"a\":1}\n```"));
    }

    [Fact]
    public void ToolSchemaBinder_Bind_AppliesDefaultsAndRejectsMissingRequired()
    {
        using var doc = JsonDocument.Parse("{\"text\":\"你好\"}");
        var args = ToolSchemaBinder.Bind<ToolArgs>(doc.RootElement);

        Assert.Equal("你好", args.Text);
        Assert.Equal(7, args.Count);

        using var empty = JsonDocument.Parse("{}");
        Assert.Throws<ArgumentException>(() => ToolSchemaBinder.Bind<ToolArgs>(empty.RootElement));
    }

    [Fact]
    public void ToolSchemaBinder_GetParameterSpecs_UsesSnakeCaseAndDescriptions()
    {
        var specs = ToolSchemaBinder.GetParameterSpecs(typeof(ToolArgs));

        Assert.Equal("text", specs[0].JsonName);
        Assert.Equal("文本参数", specs[0].Description);
        Assert.Equal("count", specs[1].JsonName);
        Assert.True(specs[1].HasDefaultValue);
        Assert.Equal(7, specs[1].DefaultValue);
    }

    private sealed record ToolArgs([ToolParam("文本参数")] string Text, int Count = 7);

    private sealed class SampleModel
    {
        public string Name { get; set; } = string.Empty;

        public int Count { get; set; }
    }
}

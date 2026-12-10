using System.ComponentModel;
using System.Text;
using AIRouter.Tools.Coding;
using CommonHelp;

namespace TestCommonHelp;

public class TextTests
{
    [Fact]
    public void StringHelp_CountsLinesAndCharacters()
    {
        Assert.Equal(3, StringHelp.CountLines("a\r\nb\nc"));
        Assert.Equal(Encoding.UTF8.GetByteCount("你A"), StringHelp.CountCharacters("你A", Encoding.UTF8));
        Assert.Equal(2, StringHelp.CountCharacters("你A"));

        var path = TempFiles.Write("count.txt", "ab\r\ncd");
        var counted = StringHelp.CountFileLinesAndChars(path, Encoding.UTF8);
        Assert.Equal(2, counted.Lines);
        Assert.Equal(Encoding.UTF8.GetByteCount("ab\r\ncd"), counted.Count);
        Assert.Equal(0, StringHelp.CountFileCharacters(Path.Combine(Path.GetTempPath(), "missing-file")));
    }

    [Fact]
    public void StringHelp_TruncateWithEllipsis_RespectsLimit()
    {
        var clipped = StringHelp.TruncateWithEllipsis("abcdef", 4, "…");
        Assert.EndsWith("…", clipped, StringComparison.Ordinal);
        Assert.True(clipped.Length < "abcdef".Length);
        Assert.Equal("abcdef", StringHelp.TruncateWithEllipsis("abcdef", 10, "…"));
    }

    [Fact]
    public void NamingStyleHelp_Convert_ProducesAllStyles()
    {
        var result = NamingStyleHelp.Convert("HelloWorld-ID");

        Assert.True(result.IsSuccess);
        Assert.Equal("helloWorldId", result.Value!.CamelCase);
        Assert.Equal("HelloWorldId", result.Value.PascalCase);
        Assert.Equal("hello_world_id", result.Value.SnakeCase);
        Assert.Equal("hello-world-id", result.Value.KebabCase);
        Assert.Equal("HELLO_WORLD_ID", result.Value.ScreamingSnake);
        Assert.Equal("hello.world.id", result.Value.DotCase);
        Assert.True(result.Value.ScreamingSnake.Length > 0);

        var empty = NamingStyleHelp.Convert("  ");
        Assert.True(empty.IsSuccess);
        Assert.Equal(NamingStyleResult.Empty, empty.Value);
    }

    [Fact]
    public void TextLinesHelp_StatsDeduplicateAndSort()
    {
        const string text = "b\na\nb\n\n";

        var stats = TextLinesHelp.ComputeStats(text, applyTrim: true, removeEmpty: false, ignoreCase: false);
        Assert.Equal(5, stats.LineCount);
        Assert.Equal(3, stats.NonEmptyLineCount);
        Assert.Equal(3, stats.UniqueLineCount);

        var dedup = TextLinesHelp.Deduplicate(text, true, true, false, true);
        Assert.True(dedup.IsSuccess);
        Assert.Equal($"b{Environment.NewLine}a", dedup.Value!.Output.Replace("\r\n", "\n").Replace("\n", Environment.NewLine));

        var sorted = TextLinesHelp.SortAsc("b\na", true, true, false);
        Assert.True(sorted.IsSuccess);
        Assert.StartsWith("a", sorted.Value!.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void TextNormalizeHelp_ConvertsChinesePunctuationToAscii()
    {
        Assert.Equal("a,b", TextNormalizeHelp.NormalizeSymbolsToAscii("a，b"));
        Assert.Contains("，", TextNormalizeHelp.NormalizeSymbolsToFullWidth("a,b"), StringComparison.Ordinal);
        Assert.Equal("a b", TextNormalizeHelp.NormalizeSymbolsToAscii("a　b"));
        Assert.Equal("ab", TextNormalizeHelp.NormalizeSymbolsToAscii("a b", removeSpaces: true));
    }

    [Fact]
    public void HtmlTextHelp_ExtractsTitleAndPlainText()
    {
        const string html = "<html><head><title>标题</title></head><body><script>x()</script><p>正文</p></body></html>";

        Assert.Equal("标题", HtmlTextHelp.ExtractTitle(html));
        var plain = HtmlTextHelp.ToPlainText(html);
        Assert.Contains("正文", plain, StringComparison.Ordinal);
        Assert.DoesNotContain("x()", plain, StringComparison.Ordinal);
    }

    [Fact]
    public void ArrayAndEnumHelpers_WorkWithCurrentSignatures()
    {
        var values = new[] { 1, 2, 3, 4 };
        values.Shuffle();
        Assert.Equal(4, values.Length);
        Assert.Contains(3, values);

        Assert.Equal(2, EnumHelp.ToDictionary<SampleKind>().Count);
        Assert.Equal("第一种", SampleKind.First.GetDescription());
        Assert.Equal(SampleKind.First, EnumHelp.GetEnumByDescription<SampleKind>("第一种"));

        var generated = RandomHelp.GenerateUuids(2, true, false);
        Assert.True(generated.IsSuccess);
        Assert.Equal(2, generated.Value!.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
    }

    [Fact]
    public void ModelIdMatchHelp_MatchesExactTailAndSuffix()
    {
        string[] ids = ["models/gpt-4o", "models/deepseek-v4"];

        var exact = ModelIdMatchHelp.TryMatch(ids, x => x, "gpt-4o", x => x.Length);
        Assert.True(exact.HasValue);

        var byTail = ModelIdMatchHelp.TryMatch(ids, x => x, "GPT-4O", x => x.Length);
        Assert.True(byTail.HasValue);
        Assert.Null(ModelIdMatchHelp.TryMatch(ids, x => x, "unknown", x => x.Length));
    }

    [Fact]
    public async Task RetryHelp_WithBackoffAsync_RetriesUntilSuccess()
    {
        var attempts = 0;
        var result = await RetryHelp.WithBackoffAsync(
            _ =>
            {
                attempts++;
                return Task.FromResult(attempts >= 3 ? "done" : throw new InvalidOperationException("retry"));
            },
            _ => true,
            CancellationToken.None,
            maxAttempts: 4,
            baseBackoffMs: 1,
            maxBackoffMs: 5);

        Assert.Equal("done", result);
        Assert.Equal(3, attempts);
    }

    [Fact]
    public void LogAndSseHelpers_MaskAndExtractPayloads()
    {
        var truncated = LogTextSanitizer.TruncateForLog(new string('x', 5000), verbose: false);
        Assert.Contains("truncated", truncated, StringComparison.Ordinal);

        Assert.True(SseLineHelp.TryGetDataPayload("data: {\"a\":1}", out var payload));
        Assert.Equal("{\"a\":1}", payload);
        Assert.False(SseLineHelp.TryGetDataPayload("data: [DONE]", out _));
        Assert.False(SseLineHelp.TryGetDataPayload("event: message", out _));

        var chunked = WorkspaceTextChunker.Chunk("a/b.txt", string.Join('\n', Enumerable.Range(1, 20).Select(i => $"line {i}")), 120, 2);
        Assert.NotEmpty(chunked);
        Assert.Equal("a/b.txt", chunked[0].RelativePath);
    }

    private enum SampleKind
    {
        [Description("第一种")] First = 1,
        [Description("第二种")] Second = 2
    }
}

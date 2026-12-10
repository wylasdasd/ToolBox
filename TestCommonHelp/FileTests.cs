using System.Text;
using CommonHelp;
using CommonHelp.FileHelps;

namespace TestCommonHelp;

public class FileTests
{
    [Fact]
    public void FileHelp_FormatFileSize_Uses1024Steps()
    {
        Assert.Equal("0 B", FileHelp.FormatFileSize(0));
        Assert.Equal("512 B", FileHelp.FormatFileSize(512));
        Assert.Equal("1 KB", FileHelp.FormatFileSize(1024));
        Assert.Equal("1.5 KB", FileHelp.FormatFileSize(1024 + 512));
        Assert.Equal("1.5 MB", FileHelp.FormatFileSize(1024L * 1024 + 512 * 1024));
        Assert.Equal("1024 TB", FileHelp.FormatFileSize(1024L * 1024 * 1024 * 1024 * 1024));
    }

    [Fact]
    public async Task FileHelp_ReadAllBytesAsync_ResetsSeekableStream()
    {
        using var stream = new MemoryStream([1, 2, 3, 4, 5]);
        stream.Position = 3;

        var bytes = await FileHelp.ReadAllBytesAsync(stream);

        Assert.Equal([1, 2, 3, 4, 5], bytes);
    }

    [Fact]
    public void FileHelp_MissingFile_ReadsEmptyAndPathHelpersGuardEscapes()
    {
        Assert.Equal(string.Empty, FileHelp.ReadAllText(Path.Combine(Path.GetTempPath(), "missing-xyz.txt")));

        var root = TempFiles.NewDirectory();
        Assert.True(FileHelp.TryResolveUnderRoot(root, "a/b.txt", out var full));
        Assert.StartsWith(root, full, StringComparison.OrdinalIgnoreCase);
        Assert.False(FileHelp.TryResolveUnderRoot(root, "../outside.txt", out _));
    }

    [Fact]
    public void LockFileHelper_ReadModifyWrite_PersistsUpdate()
    {
        var path = TempFiles.Write("lock/data.json", "{\"Name\":\"Before\",\"Count\":1}");

        LockFileHelper.WithExclusiveLock(path, stream =>
        {
            using var reader = new StreamReader(stream, Encoding.UTF8, true, 1024, leaveOpen: true);
            var model = reader.ReadToEnd().JsonDe<SampleModel>(JsonExtensions.LenientDeserializeOptions);
            Assert.NotNull(model);
            model!.Name = "After";
            model.Count = 3;

            var bytes = Encoding.UTF8.GetBytes(model.JsonSe(JsonExtensions.IndentedLowerCaseOptions));
            stream.Seek(0, SeekOrigin.Begin);
            stream.Write(bytes);
            stream.SetLength(stream.Position);
        });

        var saved = File.ReadAllText(path, Encoding.UTF8)
            .JsonDe<SampleModel>(JsonExtensions.LenientDeserializeOptions);
        Assert.NotNull(saved);
        Assert.Equal("After", saved!.Name);
        Assert.Equal(3, saved.Count);
    }

    [Fact]
    public void GlobPatternHelp_MatchesBasenamesAndBraces()
    {
        var cs = GlobPatternHelp.Parse("*.cs", true);
        Assert.True(cs.BasenameOnly);
        Assert.True(cs.IsMatch("src/A.cs"));
        Assert.False(cs.IsMatch("src/A.txt"));

        var both = GlobPatternHelp.Parse("*.{cs,ts}", true);
        Assert.True(both.IsMatch("a.ts"));
        Assert.True(both.IsMatch("a.cs"));
        Assert.True(GlobPatternHelp.IsVcsDirectoryName(".git"));
        Assert.Throws<ArgumentException>(() => GlobPatternHelp.ValidateInclude("a.cs,b.cs"));
    }

    [Fact]
    public void GitIgnorePathHelp_LoadsPatternsAndMatchesPaths()
    {
        var root = TempFiles.NewDirectory();
        TempFiles.WriteTo(root, ".gitignore", "bin/*\n*.tmp\n");

        var patterns = GitIgnorePathHelp.LoadIgnorePatterns(root);
        Assert.Contains("bin/*", patterns, StringComparer.Ordinal);
        Assert.True(GitIgnorePathHelp.IsIgnored("bin/a.dll", patterns));
        Assert.True(GitIgnorePathHelp.IsIgnored("src/cache.tmp", patterns));
        Assert.False(GitIgnorePathHelp.IsIgnored("src/a.cs", patterns));
    }

    [Fact]
    public void FileSystemSearchHelp_EnumeratesAndGreps()
    {
        var root = TempFiles.NewDirectory();
        TempFiles.WriteTo(root, "a.cs", "// TODO one\nclass A {}");
        TempFiles.WriteTo(root, "b.txt", "nothing here");
        TempFiles.WriteTo(root, "sub/c.cs", "// TODO two\nclass C {}");

        var files = FileSystemSearchHelp.EnumerateFiles(
            root, root, GlobPatternHelp.Parse("*.cs", true), new FileEnumerateSettings());

        Assert.Equal(2, files.Count);
        Assert.Contains(files, f => f.RelativePosix == "a.cs");
        Assert.Contains(files, f => f.RelativePosix == "sub/c.cs");

        var matches = FileSystemSearchHelp.GrepFiles(files, "TODO", caseSensitive: false);
        Assert.Equal(2, matches.Count);
        Assert.All(matches, m => Assert.True(m.LineNumber > 0));
    }

    [Fact]
    public void SearchReplaceBlockHelp_ParseAndApplySingleBlock()
    {
        var diff = SearchReplaceBlockHelp.BuildSingleBlockDiff("old value", "new value");

        Assert.True(SearchReplaceBlockHelp.TryParseBlocks(diff, out var blocks, out var error));
        Assert.Null(error);
        Assert.Single(blocks);

        var text = "an old value here";
        Assert.True(SearchReplaceBlockHelp.TryApplyBlocks(ref text, blocks, out var index, out var reason, out _));
        Assert.Equal(1, index);
        Assert.Null(reason);
        Assert.Equal("an new value here", text);
    }

    [Fact]
    public void TextFileEditHelp_DetectsProfileAndFindsUniqueMatch()
    {
        var profile = TextFileEditHelp.DetectProfile(Encoding.UTF8.GetBytes("a\r\nb"));
        Assert.Equal("CRLF", profile.LineEnding);
        Assert.True(TextFileEditHelp.IsUtf8(Encoding.UTF8.GetBytes("中文")));

        Assert.True(TextFileEditHelp.TryFindUniqueMatch("a\nb", "b", out var start, out var length, out _, out _));
        Assert.Equal(2, start);
        Assert.Equal(1, length);
        Assert.False(TextFileEditHelp.TryFindUniqueMatch("aa", "a", out _, out _, out var failure, out _));
        Assert.Equal(TextFileEditHelp.TextMatchFailure.NotUnique, failure);
    }

    [Fact]
    public void WorkspacePathSandbox_ResolvesRelativeAndRejectsEscape()
    {
        var root = TempFiles.NewDirectory();

        var allowed = WorkspacePathSandbox.ResolveRelativePath(root, "a/b.txt");
        Assert.NotNull(allowed);
        Assert.StartsWith(root, allowed!, StringComparison.OrdinalIgnoreCase);
        Assert.Null(WorkspacePathSandbox.ResolveAllowedReadPath(root, "../outside.txt", false, null));
    }

    private sealed class SampleModel
    {
        public string Name { get; set; } = string.Empty;

        public int Count { get; set; }
    }
}

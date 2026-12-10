using System.Text;

namespace TestCommonHelp;

internal static class TempFiles
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "ToolBoxCommonHelpTests");

    static TempFiles() => Directory.CreateDirectory(Root);

    public static string NewDirectory()
    {
        var path = Path.Combine(Root, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    public static string Write(string relativeName, string content)
    {
        var path = Path.Combine(Root, relativeName);
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
        File.WriteAllText(path, content, Encoding.UTF8);
        return path;
    }

    public static string WriteTo(string directory, string relativeName, string content)
    {
        var path = Path.Combine(directory, relativeName);
        var parent = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(parent))
            Directory.CreateDirectory(parent);
        File.WriteAllText(path, content, Encoding.UTF8);
        return path;
    }
}

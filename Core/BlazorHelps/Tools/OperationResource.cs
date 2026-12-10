using System.Reflection;

namespace BlazorHelps.Tools;

public static class LoadResourceService
{
    public static OperationResource Resource = new OperationResource();
}

/// <summary>
/// blazor wwwroot资源处理
/// </summary>
public class OperationResource
{
    /// <summary>
    /// 加载嵌入式的资源文件
    /// </summary>
    /// <param name="str"></param>
    /// <returns></returns>
    public Stream GetResourceEmbeddedTranslator(string str)
    {
        //
        //var fontStream = Assembly.GetCallingAssembly().GetManifestResourceStream("BlazorTool.Client.wwwroot.fonts.SIMSUN.TTC");
        var fontStream = Assembly.GetCallingAssembly().GetManifestResourceStream(str);
        return fontStream;
    }

    /// <summary>
    ///  访问wwwroot非嵌入式资源
    /// </summary>
    /// <param name="Url">wwwroot 相对路径</param>
    /// <param name="Http"></param>
    /// <returns></returns>
    public async Task<Stream> GetResource(string Url, HttpClient Http)
    {
        return await Http.GetStreamAsync(Url);
    }

#if DEBUG

    /// <summary>
    /// 打印所有嵌入的资源文件(只限制方法所在程序集合)
    /// </summary>
    //public void PrintResourceEmbeddedTranslator()
    //{
    //    Assembly assembly = Assembly.GetExecutingAssembly();
    //    string[] resourceNames = assembly.GetManifestResourceNames();
    //    foreach (string name in resourceNames)
    //    {
    //        Console.WriteLine(name); // 在浏览器的开发者控制台中查看输出
    //    }
    //}
    /// <summary>
    /// 打印所有嵌入的资源文件(调用方法所在程序集合)
    /// </summary>
    public void PrintCallResourceEmbeddedTranslator()
    {
        Assembly assembly = Assembly.GetCallingAssembly();
        string[] resourceNames = assembly.GetManifestResourceNames();
        foreach (string name in resourceNames)
        {
            Console.WriteLine(name); //in blazor 在浏览器的开发者控制台中查看输出
        }
    }

#endif
}
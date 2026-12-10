using System.Net;

namespace Tools.Framework.Data
{
    public class GlobalData
    {
        public static HttpStatusCode NoDataStatusCode { get; set; } = HttpStatusCode.NoContent;

        public static string ClentToken = "";
    }
}
using System.Net;

namespace WebBlazor.Shared.Services
{
    public class GlobalData
    {
        public static HttpStatusCode NoDataStatusCode { get; set; } = HttpStatusCode.NoContent;

        public static string ClentToken = "";
    }
}
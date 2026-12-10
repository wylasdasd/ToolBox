using System.Text.Json;

namespace BLL.ComicBLL
{
    public class DecodeComicData
    {
        public string DecodeComicImgData(string originalString)
        {
            try
            {
                int startIndex = originalString.IndexOf('{');
                int endIndex = originalString.LastIndexOf('}');

                if (startIndex != -1 && endIndex != -1 && endIndex > startIndex)
                {
                    string jsonString = originalString.Substring(startIndex, endIndex - startIndex + 1);
                    // Deserialize the JSON string into our C# object
                    //var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    //ImgData imgData = JsonSerializer.Deserialize<ImgData>(jsonString, options);
                    return jsonString;
                }
                return null;
            }
            catch (JsonException ex)
            {
                throw ex;
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
    }
}
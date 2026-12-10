using BLL.BLLModels;
using BLL.ComicBLL;
using BLL.DTO;
using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;
using System.Net;
using System.Text;
using WebBlazor.Services;

namespace WebBlazor.Controllers
{
    public partial class ComicController : ApiControllerBase
    {
        private UseWebSpider useWebSpider;
        private IHttpClientFactory _httpClientFactory;
        private MangaDataDB MangaDataBLL;
        private MangaMetaSyncService _metaSync;

        public ComicController(
            UseWebSpider _useWebSpider,
            SqlSugarClient SqlSugarClientDb,
            IHttpClientFactory httpClientFactory,
            MangaMetaSyncService metaSync)
        {
            useWebSpider = _useWebSpider;
            MangaDataBLL = new MangaDataDB(SqlSugarClientDb);
            _httpClientFactory = httpClientFactory;
            _metaSync = metaSync;
        }

        [HttpGet("/comics/{serachString}/{pageIndex}")]
        public async Task<ActionResult<List<MangaData>?>> GetComicsAsync(string serachString, int pageIndex)
        {
            if (string.IsNullOrEmpty(serachString))
            {
                return Content("输入不合格式");
            }
            string urlEncodedString = WebUtility.UrlEncode(serachString);
            string baseUrl = @"https://tw.manhuagui.com/s/" + $"{urlEncodedString}";
            var res = await useWebSpider.SearchComic(baseUrl, pageIndex);
            if (res == null)
            {
                return Ok(new object());
            }
            return Ok(res);
            //return Ok();
        }

        [HttpGet("/chaptes/{comicId}")]
        public async Task<ActionResult<ComicChapterPageResult?>> GetChaptesAsync(string comicId)
        {
            if (string.IsNullOrEmpty(comicId))
            {
                return BadRequest("输入不合格式");
            }

            var res = await _metaSync.FetchChapterPageAsync(comicId);
            if (res == null)
                return NotFound("未能从源站获取章节列表，可能因网络问题或 IP 被限流");

            await _metaSync.TrySyncMetaAsync(comicId, res);
            return Ok(res);
        }

        /// <summary>
        /// 手动从源站同步指定漫画的更新时间 / 最新话（已收藏则写库）。
        /// </summary>
        [HttpPost("/manga/sync_meta/{comicId}")]
        public async Task<ActionResult<MangaMetaSyncResult>> SyncMangaMetaAsync(string comicId)
        {
            if (string.IsNullOrEmpty(comicId))
                return BadRequest("ComicId 不能为空");

            var inDb = await MangaDataBLL.ExistManga(comicId);
            var page = await _metaSync.FetchChapterPageAsync(comicId);
            if (page == null)
            {
                return NotFound(new MangaMetaSyncResult
                {
                    ComicId = comicId,
                    InDatabase = inDb,
                    Message = "爬取源站失败"
                });
            }

            var dbUpdated = false;
            if (inDb)
                dbUpdated = await _metaSync.TrySyncMetaAsync(comicId, page, force: true);

            var message = !inDb
                ? "该漫画未收藏，未写入数据库"
                : dbUpdated
                    ? "已从源站同步并更新数据库"
                    : "源站数据与库中一致，无需更新";

            return Ok(new MangaMetaSyncResult
            {
                ComicId = comicId,
                InDatabase = inDb,
                DbUpdated = dbUpdated,
                LastUpdated = page.LastUpdated,
                LatestChapter = page.LatestChapter,
                Status = page.Status,
                Message = message
            });
        }

        [HttpGet("/GetChapterImgScriptParamAsync/{comicId}/{chapterID}")]
        public async Task<ActionResult<List<ChapterData>?>> GetChapterImgScriptParamAsync(string comicId, string chapterID)
        {
            string baseUrl = $"https://tw.manhuagui.com/comic/{comicId}/" + $"{chapterID}" + ".html";
            var res = await useWebSpider.GetChapterImgScriptParam(baseUrl);
            return Ok(res);
        }

        /// <summary>
        /// 转发
        /// </summary>
        /// <param name="path"></param>
        /// <param name="fileName"></param>
        /// <returns></returns>
        [HttpGet("/comic/chapter_image/{path}/{fileName}")]
        public async Task<IActionResult> GetChapterImgAsync(string path, string fileName)
        {
            path = Uri.UnescapeDataString(path);
            fileName = Uri.UnescapeDataString(fileName);
            byte[] decodedBytes = Convert.FromBase64String(path);
            string decodedString = Encoding.UTF8.GetString(decodedBytes);
            List<string> hrefs = new List<string>();

            Uri imghref = new Uri("https://eu2.hamreus.com" + decodedString + fileName);

            HttpClient http = new HttpClient();
            if (!http.DefaultRequestHeaders.Any(it => it.Key == "Referer"))
                http.DefaultRequestHeaders.Add("Referer", "https://tw.manhuagui.com/");

            var imgResponse = await http.GetAsync(imghref);
            imgResponse.EnsureSuccessStatusCode(); // 如果不是 2xx 状态码，会抛出异常

            var imageStream = await imgResponse.Content.ReadAsStreamAsync();
            var contentType = imgResponse.Content.Headers.ContentType?.MediaType ?? "image/webp";

            return new FileStreamResult(imageStream, contentType)
            {
                // 可以设置文件下载名，但对于直接在浏览器中显示的图片，通常不需要
                FileDownloadName = fileName
            };
        }

        //var imgResponse = await http.GetAsync(imghref);
        //if (imgResponse.IsSuccessStatusCode)
        //{
        //    var imageBytes = await imgResponse.Content.ReadAsByteArrayAsync();
        //    var contentType = imgResponse.Content.Headers.ContentType?.MediaType ?? "image/webp";
        //    string base64String = Convert.ToBase64String(imageBytes);
        //    hrefs.Add($"data:{contentType};base64,{base64String}");
        //}
        //else
        //{
        //    Log.Logger.Error($"Error fetching image: {imgResponse.StatusCode} - {await imgResponse.Content.ReadAsStringAsync()}");
        //}

        //// POST /api/products
        //[HttpPost] // 响应 HTTP POST 请求
        //public ActionResult<Product> CreateProduct(Product newProduct)
        //{
        //    // 简单模拟 ID 生成
        //    newProduct.Id = _products.Max(p => p.Id) + 1;
        //    _products.Add(newProduct);

        //    // 返回 201 Created 状态码，并在响应头中包含新创建资源的 Location
        //    // 同时返回新创建的产品对象
        //    return CreatedAtAction(nameof(GetProduct), new { id = newProduct.Id }, newProduct);
        //}

        //// PUT /api/products/{id}
        //[HttpPut("{id}")] // 响应 HTTP PUT 请求
        //public IActionResult UpdateProduct(int id, Product updatedProduct)
        //{
        //    if (id != updatedProduct.Id)
        //    {
        //        return BadRequest(); // 请求的 ID 与产品 ID 不匹配
        //    }

        //    var existingProduct = _products.FirstOrDefault(p => p.Id == id);
        //    if (existingProduct == null)
        //    {
        //        return NotFound(); // 找不到要更新的产品
        //    }

        //    // 更新现有产品
        //    existingProduct.Name = updatedProduct.Name;
        //    existingProduct.Price = updatedProduct.Price;
        //    existingProduct.IsAvailable = updatedProduct.IsAvailable;

        //    // 返回 204 No Content 状态码，表示更新成功但没有新的内容返回
        //    return NoContent();
        //}

        //// DELETE /api/products/{id}
        //[HttpDelete("{id}")] // 响应 HTTP DELETE 请求
        //public IActionResult DeleteProduct(int id)
        //{
        //    var productToRemove = _products.FirstOrDefault(p => p.Id == id);
        //    if (productToRemove == null)
        //    {
        //        return NotFound(); // 找不到要删除的产品
        //    }

        //    _products.Remove(productToRemove);

        //    // 返回 204 No Content 状态码
        //    return NoContent();
        //}
    }

    /// <summary>
    /// 主要涉及db 操作
    /// </summary>
    public partial class ComicController : ApiControllerBase
    {
        private SqlSugarClient SqlSugarClientDb;

        [HttpPost("/manga/update_manga")]
        public async Task<ActionResult> UpdateMangaData([FromBody] MangaDataInDB mangaData)
        {
            var res = await MangaDataBLL.UpdateAsync(mangaData);
            if (!res)
                return BadRequest("修改失败");
            ///理论上应该返回token(懒得做token 了)
            return Ok();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("/manga/insert_manga")]
        public async Task<ActionResult> InsertMangaData([FromBody] CollectDTO collectDTO)
        {
            //TypeAdapterConfig mapper = new TypeAdapterConfig();
            //config.NewConfig<SourceData, DestinationData>()
            //.Map(dest => dest.Title, src => src.Name); ;

            var res = await MangaDataBLL.AddAsync(collectDTO.mangaData.Adapt<MangaDataInDB>(), collectDTO.user.Adapt<UserExtend>());
            if (!res)
                return BadRequest("修改失败");
            ///理论上应该返回token(懒得做token 了)
            return Ok();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("/manga/delete_manga")]
        public async Task<ActionResult> DeleteMangaData([FromBody] CollectDTO collectDTO)
        {
            var res = await MangaDataBLL.DeleteAsync(collectDTO.mangaData.Adapt<MangaDataInDB>().ComicId);

            if (!res)
                return BadRequest("修改失败");
            ///理论上应该返回token(懒得做token 了)
            return Ok();
        }

        [HttpGet("/manga/get_manga/{comicId}")]
        public async Task<ActionResult<MangaDataInDB>> GetMangaData(string comicId)
        {
            var res = MangaDataBLL.GetMangaDataInDB(comicId);
            if (res == null)
                return NotFound();
            ///理论上应该返回token(懒得做token 了)
            return Ok(res);
        }

        [HttpGet("/manga/exist_manga/{comicId}")]
        public async Task<ActionResult<MangaDataInDB>> ExistManga(string comicId)
        {
            var res = await MangaDataBLL.ExistManga(comicId);
            if (!res)
                return NotFound();
            ///理论上应该返回token(懒得做token 了)
            return Ok();
        }

        [HttpPost("/manga/get_collect_manga")]
        public async Task<ActionResult<List<MangaDataInDB>>> GetCollectManga()
        {
            var currentUser = HttpContext.User; // 或者直接使用 User
            List<MangaDataInDB> res = null;
            string uName = "";
            if (currentUser.Identity?.IsAuthenticated == true)
            {
                uName = currentUser.Claims.FirstOrDefault().Value;
            }
            res = await MangaDataBLL.GetCollectMangaDataInDB(uName);

            if (res == null)
                return NotFound();
            ///理论上应该返回token(懒得做token 了)
            return Ok(res);
        }

        [HttpGet("/manga/read_progress/{comicId}")]
        public async Task<ActionResult<UserMangaReadProgress>> GetReadProgress(string comicId)
        {
            if (string.IsNullOrEmpty(comicId))
                return BadRequest();

            var userId = await MangaDataBLL.ResolveUserIdByUserNameAsync(GetCurrentUserName());
            var progress = await MangaDataBLL.GetReadProgressAsync(userId, comicId);
            if (progress == null)
                return NotFound();
            return Ok(progress);
        }

        [HttpPost("/manga/read_progress")]
        public async Task<ActionResult> SaveReadProgress([FromBody] SaveReadProgressDto dto)
        {
            if (dto == null || string.IsNullOrEmpty(dto.ComicId) || string.IsNullOrEmpty(dto.ChapterId))
                return BadRequest();

            var userId = await MangaDataBLL.ResolveUserIdByUserNameAsync(GetCurrentUserName());
            var ok = await MangaDataBLL.SaveReadProgressAsync(userId, dto.ComicId, dto.ChapterId, dto.ChapterTitle);
            return ok ? Ok() : BadRequest();
        }

        private string? GetCurrentUserName()
        {
            var currentUser = HttpContext.User;
            if (currentUser.Identity?.IsAuthenticated == true)
                return currentUser.Claims.FirstOrDefault()?.Value;
            return null;
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("/manga/find_user_manager_mapping")]
        public async Task<ActionResult<object>> FindUserManagerMapping([FromBody] UserExtend user)
        {
            var res = await MangaDataBLL.FindUserManagerMapping();

            if (res == null)
                return NotFound();
            ///理论上应该返回token(懒得做token 了)
            return Ok(res);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("/manga/update_user_manager_mapping")]
        public async Task<ActionResult<bool>> UpdateUserManagerMapping([FromBody] UserMangaMapping map)
        {
            var res = await MangaDataBLL.UpdateUserManagerMapping(map);

            if (!res)
                return BadRequest();
            ///理论上应该返回token(懒得做token 了)
            return Ok(res);
        }
    }
}
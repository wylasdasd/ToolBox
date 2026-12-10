using BLL.BLLModels;
using SqlSugar;
using Tools.Framework.DB;
using Tools.Framework.Exceptions;

namespace BLL.ComicBLL
{
    public class MangaDataDB : BaseSqlMethodsRepository<MangaDataInDB>
    {
        public MangaDataDB(SqlSugarClient SqlSugarClientDb) : base(SqlSugarClientDb)
        {
        }

        public MangaDataInDB GetMangaDataInDB(string ComicId)
        {
            try
            {
                var MangaData = db.Queryable<MangaDataInDB>().Where(it => it.ComicId == ComicId).Single();
                return MangaData;
            }
            catch (Exception ex)
            {
                throw new DBException("数据库查询用户异常", ex);
            }
        }

        public async Task<bool> ExistManga(string ComicId)
        {
            try
            {
                var count = await db.Queryable<MangaDataInDB>().Where(it => it.ComicId == ComicId).CountAsync();

                return count > 0;
            }
            catch (Exception ex)
            {
                throw new DBException("数据库查询存在用户异常", ex);
            }
        }

        /// <summary>漫画库中全部 ComicId（定时同步用）。</summary>
        public async Task<List<string>> GetAllComicIdsAsync()
        {
            try
            {
                return await db.Queryable<MangaDataInDB>()
                    .Select(it => it.ComicId)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                throw new DBException("数据库查询漫画列表异常", ex);
            }
        }

        /// <summary>
        /// 已收藏漫画：用详情页爬取到的 meta 同步库内 LastUpdated / LatestChapter / Status。
        /// </summary>
        /// <param name="force">为 true 时（手动同步）只要源站有有效字段就覆盖库内值。</param>
        public async Task<bool> TrySyncMangaMetaAsync(
            string comicId,
            DateTime lastUpdated,
            string? latestChapter,
            string? status,
            bool force = false)
        {
            if (string.IsNullOrEmpty(comicId) || !await ExistManga(comicId))
                return false;

            var row = await db.Queryable<MangaDataInDB>()
                .Where(it => it.ComicId == comicId)
                .FirstAsync();

            var hasTime = lastUpdated != default && lastUpdated != DateTime.MinValue;
            var hasChapter = !string.IsNullOrWhiteSpace(latestChapter);
            var hasStatus = !string.IsNullOrWhiteSpace(status);

            if (!hasTime && !hasChapter && !hasStatus)
                return false;

            var newLastUpdated = row.LastUpdated;
            var newLatestChapter = row.LatestChapter;
            var newStatus = row.Status;
            var shouldUpdate = false;

            if (hasTime && (force
                || row.LastUpdated == default
                || row.LastUpdated == DateTime.MinValue
                || lastUpdated > row.LastUpdated))
            {
                newLastUpdated = lastUpdated;
                shouldUpdate = true;
            }

            if (hasChapter && (force || latestChapter != row.LatestChapter))
            {
                newLatestChapter = latestChapter!;
                shouldUpdate = true;
            }

            if (hasStatus && (force || status != row.Status))
            {
                newStatus = status!;
                shouldUpdate = true;
            }

            if (!shouldUpdate)
                return false;

            var rows = await db.Updateable<MangaDataInDB>()
                .SetColumns(it => new MangaDataInDB
                {
                    LastUpdated = newLastUpdated,
                    LatestChapter = newLatestChapter,
                    Status = newStatus
                })
                .Where(it => it.ComicId == comicId)
                .ExecuteCommandAsync();

            return rows > 0;
        }

        public async Task<List<MangaDataInDB>> GetCollectMangaDataInDB(string userName)
        {
            try
            {
                var userNa = (string.IsNullOrEmpty(userName) ? "wyl" : userName);
                if (string.IsNullOrEmpty(userName))
                {
                    //var sql = db.Queryable<MangaDataInDB>()
                    //            .Where(it => SqlFunc.Subqueryable<UserMangaMapping>().Where(s =>
                    //            s.ComicId == it.ComicId &&
                    //            s.IsPublicVisable && s.UserId == SqlFunc.Subqueryable<UserExtend>()
                    //                                       .Where(ue => userNa == ue.UserName )
                    //                                       .Select(s => s.Id)

                    //            ).Any()).ToSql();

                    var list = db.Queryable<MangaDataInDB>()
                                .Where(it => SqlFunc.Subqueryable<UserMangaMapping>().Where(s =>
                                s.ComicId == it.ComicId &&
                                s.IsPublicVisable && s.UserId == SqlFunc.Subqueryable<UserExtend>()
                                                           .Where(ue => userNa == ue.UserName)
                                                           .Select(s => s.Id)

                                ).Any())
                                .ToList();

                    return list;
                }
                else
                {
                    var res = db.Queryable<UserExtend>().Includes(x => x.Mangas)
                    .Where(it => it.Mangas.Any(x => x.Ownners.Any(u1 => u1.UserName == userNa)))
                    //.LeftJoin<UserMangaMapping>((x, y) => x.Id == y.UserId && y.IsPublicVisable)
                    .Single();
                    return res?.Mangas;
                }
            }
            catch (Exception ex)
            {
                throw new DBException("数据库处理异常", ex);
            }
        }

        public async Task<bool> AddAsync(MangaDataInDB mangaData, UserExtend user)
        {
            try
            {
                var addId = await AddAsync(mangaData);
                mangaData.Ownners = new List<UserExtend> { new UserExtend { Id = user.Id } };
                List<MangaDataInDB> List = new List<MangaDataInDB> { mangaData };
                return await db.InsertNav(List).Include(z1 => z1.Ownners)
                .ExecuteCommandAsync();
            }
            catch (Exception ex)
            {
                throw new DBException("数据库添加漫画异常", ex);
            }
        }

        public override async Task<bool> DeleteAsync(object model)
        {
            try
            {
                var ComicId = model as string;
                return await db.DeleteNav<MangaDataInDB>(x => x.ComicId == ComicId)
                                  .Include(x => x.Ownners, new DeleteNavOptions()
                                  {
                                      ManyToManyIsDeleteA = true
                                  })
                    .ExecuteCommandAsync();
            }
            catch (Exception ex)
            {
                throw new DBException("数据库删除漫画异常", ex);
            }
        }

        public async Task<object> FindUserManagerMapping()
        {
            try
            {
                var res = await db.Queryable<MangaDataInDB>()
                   .Includes(x => x.Ownners)
                   .Where(it => it.Ownners.Any(x => x.Id == 1))
                   .LeftJoin<UserMangaMapping>((x, y) => x.ComicId == y.ComicId)
                   .Select((x, y) => new
                   {
                       ComicId = x.ComicId,
                       Title = x.Title,
                       Id = y.Id,
                       y.UserId,
                       IsPublicVisable = y.IsPublicVisable
                   }, true)//true是自动映射其他属性，匿名对象需要手动
                   .ToListAsync();
                return res;
            }
            catch (Exception ex)
            {
                throw new DBException("数据库查询异常", ex);
            }
        }

        /// <summary>
        /// 更新数据
        /// </summary>
        public async Task<bool> UpdateUserManagerMapping(UserMangaMapping map)
        {
            try
            {
                var res = db.Queryable<UserMangaMapping>().Where(s => s.Id == map.Id).Single();
                res.IsPublicVisable = map.IsPublicVisable;

                var res1 = db.Updateable(res).ExecuteCommandHasChange();
                return res1;
            }
            catch (Exception ex)
            {
                throw new DBException("数据库更新用户异常", ex);
            }
        }

        public async Task<int> ResolveUserIdByUserNameAsync(string? userName)
        {
            try
            {
                var name = string.IsNullOrEmpty(userName) ? "wyl" : userName;
                return await db.Queryable<User>()
                    .Where(u => u.UserName == name)
                    .Select(u => u.Id)
                    .FirstAsync();
            }
            catch (Exception ex)
            {
                throw new DBException("数据库查询用户异常", ex);
            }
        }

        public async Task<UserMangaReadProgress?> GetReadProgressAsync(int userId, string comicId)
        {
            try
            {
                var rows = await db.Queryable<UserMangaReadProgress>()
                    .Where(x => x.UserId == userId && x.ComicId == comicId)
                    .Take(1)
                    .ToListAsync();
                return rows.Count > 0 ? rows[0] : null;
            }
            catch (Exception ex)
            {
                throw new DBException("数据库查询阅读进度异常", ex);
            }
        }

        public async Task<bool> SaveReadProgressAsync(int userId, string comicId, string chapterId, string? chapterTitle)
        {
            try
            {
                var rows = await db.Queryable<UserMangaReadProgress>()
                    .Where(x => x.UserId == userId && x.ComicId == comicId)
                    .Take(1)
                    .ToListAsync();
                var existing = rows.Count > 0 ? rows[0] : null;

                var now = DateTime.Now;
                if (existing == null)
                {
                    return await db.Insertable(new UserMangaReadProgress
                    {
                        UserId = userId,
                        ComicId = comicId,
                        LastReadChapterId = chapterId,
                        LastReadChapterTitle = chapterTitle ?? "",
                        ReadAt = now
                    }).ExecuteCommandAsync() > 0;
                }

                existing.LastReadChapterId = chapterId;
                if (!string.IsNullOrWhiteSpace(chapterTitle))
                    existing.LastReadChapterTitle = chapterTitle;
                existing.ReadAt = now;
                return await db.Updateable(existing).ExecuteCommandHasChangeAsync();
            }
            catch (Exception ex)
            {
                throw new DBException("数据库保存阅读进度异常", ex);
            }
        }
    }
}
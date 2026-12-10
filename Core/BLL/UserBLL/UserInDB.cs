using BLL.BLLModels;
using SqlSugar;

using Tools.Framework.DB;
using Tools.Framework.Exceptions;
using Tools.Models;

namespace BLL.UserBLL
{
    public class UserInDB : BaseSqlMethodsRepository<User>
    {
        public UserInDB(SqlSugarClient SqlSugarClientDb) : base(SqlSugarClientDb)
        {
        }

        public static void CreateDatabaseAndTable(SqlSugarClient DBClient)
        {
            DBClient.DbMaintenance.CreateDatabase();
        }

        /// <summary>
        /// 更新数据(插入本质是并发操作，不需要原子化处理)
        /// </summary>
        public async Task<int> InsertData(User user)
        {
            return await db.Insertable(user).ExecuteCommandAsync();
        }

        /// <summary>
        /// 更新数据
        /// </summary>
        public User? GetUser(User user)
        {
            try
            {
                return db.Queryable<User>()
                    .Where(s => s.UserName == user.UserName && s.Password == user.Password)
                    .First();
            }
            catch (Exception ex)
            {
                throw new DBException("数据库查询用户异常", ex);
            }
        }

        /// <summary>
        /// 更新数据
        /// </summary>
        public async Task<int> UpdatePassWordData(User user, string new_pass)
        {
            try
            {
                var userOld = db.Queryable<User>().Where(s => s.UserName == user.UserName && s.Password == user.Password).Single();
                userOld.Password = new_pass;
                // Token 由 UserController 在改密成功后写入 JWT
                //var sql = SqlSugarClientDb.Updateable(user).ToSql
                // 乐观锁更新  要设置IsEnableUpdateVersionValidation
                var res = await db.Updateable(userOld).ExecuteCommandWithOptLockAsync(true);
                return res;
            }
            catch (Exception ex)
            {
                throw new DBException("数据库更新用户异常", ex);
            }
        }

        public async Task<bool> DeleteData(string name)
        {
            return await DeleteAsync(it => it.UserName == name);
        }
    }

    public class InitDB
    {
        private SqlSugarClient SqlSugarClientDb;

        public InitDB(SqlSugarClient SqlSugarClientDb)
        {
            this.SqlSugarClientDb = SqlSugarClientDb;
        }

        public static void CreateDatabaseAndTable(SqlSugarClient DBClient)
        {
            DBClient.DbMaintenance.CreateDatabase();
        }

        public void InitTable()
        {
            SqlSugarClientDb.CodeFirst.InitTables<User>();
            SqlSugarClientDb.CodeFirst.InitTables<MangaDataInDB>();
            SqlSugarClientDb.CodeFirst.InitTables<UserMangaMapping>();
            SqlSugarClientDb.CodeFirst.InitTables<UserMangaReadProgress>();

            SqlSugarClientDb.CodeFirst.InitTables<IpAccessLog>();
        }
    }
}
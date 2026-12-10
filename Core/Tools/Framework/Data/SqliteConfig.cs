using SqlSugar;

namespace Tools.Framework.Data
{
    public class SqliteConfig
    {
        private static string databaseFileName = "SqliteDatabase.db";

        private static string connectionString = $"Data Source={Path.Combine((new DirectoryInfo(AppContext.BaseDirectory)).Parent.FullName, databaseFileName)}";

        public static string? DatabasePath { get; private set; }

        public static void SetDatabasePath(string databasePath)
        {
            DatabasePath = databasePath;
            connectionString = $"Data Source={databasePath}";
            ConnectionSqliteConfig.ConnectionString = connectionString;
            ConnectionMemorySqliteConfig.ConnectionString = connectionString;
        }

        public static ConnectionConfig ConnectionSqliteConfig = new ConnectionConfig()
        {
            DbType = DbType.Sqlite,
            ConnectionString = connectionString,
            InitKeyType = InitKeyType.Attribute,
            IsAutoCloseConnection = true,

            MoreSettings = new ConnMoreSettings()
            {
                SqliteCodeFirstEnableDefaultValue = true, //启用默认值（好像没有效果）
                // SqliteCodeFirstEnableDescription = true //启用备注
                //SqliteCodeFirstEnableDropColumn = true //只支持.net core 允许删除列
            }
        };

        /// <summary>
        /// 缓存数据库
        /// </summary>
        public static ConnectionConfig ConnectionMemorySqliteConfig = new ConnectionConfig()
        {
            IsAutoCloseConnection = false,//内存方式需要手动释放
            DbType = DbType.Sqlite,//使用内存memory 要手动释放
            ConnectionString = connectionString,
            //MoreSettings = new ConnMoreSettings()
            //{
            //    SqliteCodeFirstEnableDefaultValue = true //启用默认值
            //}
        };
    }
}
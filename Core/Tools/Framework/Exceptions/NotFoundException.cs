namespace Tools.Framework.Exceptions
{
    /// <summary>
    /// 没有找到数据异常（这个异常就是这么定义的）
    /// </summary>
    public class NotFoundDataException : Exception
    {
        public NotFoundDataException(string exMsg) : base(exMsg)
        {
        }

        public NotFoundDataException(string exMsg, Exception ex) : base(exMsg, ex)
        {
        }
    }

    /// <summary>
    /// 数据库异常
    /// </summary>
    public class DBException : Exception
    {
        public DBException(string exMsg) : base(exMsg)
        {
        }

        public DBException(string exMsg, Exception ex) : base(exMsg, ex)
        {
        }
    }
}
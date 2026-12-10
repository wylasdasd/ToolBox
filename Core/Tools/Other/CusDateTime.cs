namespace Tools.Other
{
    public class CusDateTime
    {
        private static readonly DateTime UnixEpoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public static long ToUnixTimeSeconds(DateTime dateTime)
        {
            // 确保 DateTime 是 UTC，或者进行相应的时区转换
            // 如果是本地时间，需要先转换为 UTC
            if (dateTime.Kind == DateTimeKind.Local)
            {
                dateTime = dateTime.ToUniversalTime();
            }
            else if (dateTime.Kind == DateTimeKind.Unspecified)
            {
                // 如果是未指定，假设它是 UTC (根据你的上下文决定)
                // 或者抛出异常，要求明确 Kind
                dateTime = DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);
            }

            TimeSpan diff = dateTime - UnixEpoch;
            return (long)diff.TotalSeconds;
        }

        public static DateTime FromUnixTimeSeconds(long unixTimeStamp)
        {
            // 从 Unix Epoch 开始，加上对应的秒数
            return UnixEpoch.AddSeconds(unixTimeStamp);
        }
    }
}
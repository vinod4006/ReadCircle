namespace ReadCircle.Core.Common;

public class RedisCacheSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public int Database { get; set; } = 0;
    public string KeyPrefix { get; set; } = "readcircle:";
    public string DefaultExpiration { get; set; } = "01:00:00";
}
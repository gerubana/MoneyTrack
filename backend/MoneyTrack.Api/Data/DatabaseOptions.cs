using MySql.Data.MySqlClient;

namespace MoneyTrack.Api.Data;

internal static class DatabaseOptions
{
    public static string ConnectionString(IConfiguration configuration)
    {
        return new MySqlConnectionStringBuilder
        {
            Server = configuration["Database:Host"] ?? "127.0.0.1",
            Port = configuration.GetValue<uint>("Database:Port", 3306),
            Database = configuration["Database:Name"] ?? "moneytrack",
            UserID = configuration["Database:User"] ?? "moneytrack",
            Password = configuration["Database:Password"] ?? string.Empty,
            SslMode = configuration.GetValue("Database:SslMode", MySqlSslMode.Preferred),
            ConnectionTimeout = 15,
            Pooling = configuration.GetValue("Database:Pooling", true),
            MaximumPoolSize = configuration.GetValue<uint>("Database:MaximumPoolSize", 20)
        }.ConnectionString;
    }
}

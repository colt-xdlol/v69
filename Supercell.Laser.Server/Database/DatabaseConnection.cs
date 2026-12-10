using MySql.Data.MySqlClient;

namespace Supercell.Laser.Server.Database;

public static class DatabaseConnection
{
    public static MySqlConnection Open()
    {
        var settings = Configuration.Instance.Database;
        var builder = new MySqlConnectionStringBuilder
        {
            Server = Environment.GetEnvironmentVariable("BSA_DB_HOST")
                ?? (string.IsNullOrEmpty(settings.Host) ? settings.Socket : settings.Host),
            Port = settings.Port,
            UserID = Environment.GetEnvironmentVariable("BSA_DB_USER") ?? settings.User ?? Environment.UserName,
            Password = Environment.GetEnvironmentVariable("BSA_DB_PASSWORD") ?? settings.Password ?? "",
            Database = Environment.GetEnvironmentVariable("BSA_DB_NAME") ?? settings.Name,
            CharacterSet = "utf8mb4",
            ConnectionTimeout = settings.Timeout
        };
        if (builder.Server.Contains('/'))
        {
            builder.Server = Path.GetFullPath(builder.Server);
            builder.ConnectionProtocol = MySqlConnectionProtocol.UnixSocket;
        }
        var connection = new MySqlConnection(builder.ConnectionString);
        connection.Open();
        return connection;
    }

    public static MySqlCommand Command(MySqlConnection connection, string sql, params (string, object)[] parameters)
    {
        var command = new MySqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value);
        return command;
    }

    public static void Execute(string sql, params (string, object)[] parameters)
    {
        using var connection = Open();
        using var command = Command(connection, sql, parameters);
        command.ExecuteNonQuery();
    }
}

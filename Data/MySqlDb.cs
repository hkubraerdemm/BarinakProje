using MySqlConnector;

namespace IlkBarinakProjem.Data;

public class MySqlDb
{
    public string ConnectionString { get; }

    // Proje başladığında appsettings.json içindeki şifreli adresi buraya çekeriz
    public MySqlDb(IConfiguration configuration)
    {
        ConnectionString = configuration.GetConnectionString("DefaultConnection");
    }

    // Ne zaman veritabanına bir şey yazmak/okumak istesek bu metodu çağıracağız
    public MySqlConnection GetConnection()
    {
        return new MySqlConnection(ConnectionString);
    }
}
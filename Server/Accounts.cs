using Microsoft.Data.Sqlite;
using System.Security.Cryptography;

sealed class Accounts
{
    readonly string connection;

    public Accounts(string folder)
    {
        connection = new SqliteConnectionStringBuilder { DataSource = Path.Combine(folder, "players.db") }.ToString();
        using var db = Open();
        using var create = db.CreateCommand();
        create.CommandText = """
            CREATE TABLE IF NOT EXISTS players(
              name TEXT PRIMARY KEY COLLATE NOCASE, salt BLOB NOT NULL, hash BLOB NOT NULL,
              progress TEXT, updated TEXT);
            """;
        create.ExecuteNonQuery();
    }

    SqliteConnection Open()
    {
        var db = new SqliteConnection(connection);
        db.Open();
        return db;
    }

    static byte[] Hash(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, 600000, HashAlgorithmName.SHA256, 32);

    public bool Authenticate(string name, string password, bool register, out string? progress)
    {
        progress = null;
        using var db = Open();
        using var query = db.CreateCommand();
        query.Parameters.AddWithValue("$name", name);
        if (register)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            query.CommandText = "INSERT OR IGNORE INTO players(name,salt,hash) VALUES($name,$salt,$hash)";
            query.Parameters.AddWithValue("$salt", salt);
            query.Parameters.AddWithValue("$hash", Hash(password, salt));
            return query.ExecuteNonQuery() == 1;
        }

        query.CommandText = "SELECT salt,hash,progress FROM players WHERE name=$name";
        using var reader = query.ExecuteReader();
        if (!reader.Read() || !CryptographicOperations.FixedTimeEquals(Hash(password, (byte[])reader[0]), (byte[])reader[1]))
            return false;
        if (!reader.IsDBNull(2)) progress = reader.GetString(2);
        return true;
    }

    public void Save(string name, string progress)
    {
        using var db = Open();
        using var update = db.CreateCommand();
        update.CommandText = "UPDATE players SET progress=$data, updated=datetime('now') WHERE name=$name";
        update.Parameters.AddWithValue("$data", progress);
        update.Parameters.AddWithValue("$name", name);
        if (update.ExecuteNonQuery() != 1) throw new InvalidDataException();
    }
}

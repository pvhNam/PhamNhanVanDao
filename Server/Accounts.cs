using Microsoft.Data.Sqlite;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

sealed class Accounts
{
    // Cùng định dạng với SaveGame.Version của Unity, độc lập với phiên bản giao thức.
    const int SaveVersion = 2;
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
        if (!reader.IsDBNull(2)) progress = ReadProgress(name, reader.GetString(2));
        return true;
    }

    static string ReadProgress(string name, string progress)
    {
        var data = JsonNode.Parse(progress);
        if (data?["player"] is not JsonObject player ||
            !string.Equals(player["id"]?.GetValue<string>(), name, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Bản lưu không khớp tài khoản.");
        int? version = data["version"]?.GetValue<int>();
        if (version == SaveVersion) return progress;
        if (version != 1) throw new InvalidDataException("Phiên bản bản lưu không được hỗ trợ.");

        // Như SaveGame.FromVersion1. Chỉ chuyển bản gửi về game, chưa ghi vào SQLite.
        var bag = player["bag"] as JsonObject;
        var stacks = new JsonArray();
        int pills = bag?["pills"]?.GetValue<int>() ?? 3;
        int herbs = bag?["herbs"]?.GetValue<int>() ?? 0;
        if (pills > 0) stacks.Add(new JsonObject { ["id"] = "khinh_than_dan", ["count"] = pills });
        if (herbs > 0) stacks.Add(new JsonObject { ["id"] = "linh_thao", ["count"] = herbs });
        player["inventory"] ??= new JsonObject { ["stacks"] = stacks };
        bag?.Remove("pills");
        bag?.Remove("herbs");
        data["version"] = SaveVersion;
        return data.ToJsonString();
    }

    public void Save(string name, string progress)
    {
        if (progress.Length > 32768) throw new InvalidDataException("Bản lưu vượt giới hạn.");
        using var doc = JsonDocument.Parse(progress);
        var root = doc.RootElement;
        if (root.GetProperty("version").GetInt32() != SaveVersion)
            throw new InvalidDataException("Phiên bản ghi dữ liệu không khớp.");
        if (root.GetProperty("player").GetProperty("id").GetString() != name)
            throw new InvalidDataException("Mã nhân vật không khớp tài khoản.");

        using var db = Open();
        using var update = db.CreateCommand();
        update.CommandText = "UPDATE players SET progress=$data, updated=datetime('now') WHERE name=$name";
        update.Parameters.AddWithValue("$data", progress);
        update.Parameters.AddWithValue("$name", name);
        if (update.ExecuteNonQuery() != 1) throw new InvalidDataException();
    }
}

using System.Collections.Concurrent;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.World;

var address = args.Contains("--loopback") ? IPAddress.Loopback : NetworkInterface.GetAllNetworkInterfaces()
    .Single(n => n.Name == "Radmin VPN" && n.OperationalStatus == OperationalStatus.Up)
    .GetIPProperties().UnicastAddresses.Single(a => a.Address.AddressFamily == AddressFamily.InterNetwork).Address;
const int port = 7777;
var folder = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "Data")).FullName;
var certificatePath = Path.Combine(folder, "server.pfx");
if (!File.Exists(certificatePath))
{
    using var key = RSA.Create(3072);
    var request = new CertificateRequest("CN=PhamNhanServer", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    using var issued = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(3));
    File.WriteAllBytes(certificatePath, issued.Export(X509ContentType.Pfx));
}
// Windows Schannel needs a key container for SslStream.
using var cert = X509CertificateLoader.LoadPkcs12FromFile(certificatePath, null);
var accounts = new Accounts(folder);
var json = new JsonSerializerOptions(JsonSerializerDefaults.Web)
{
    IncludeFields = true,
    NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.Strict
};
var training = new TrainingGround();
var skills = ArenaSkill.Load();
var online = new Dictionary<string, Fighter>(StringComparer.OrdinalIgnoreCase);
var slots = new SemaphoreSlim(20);
var attempts = new ConcurrentDictionary<IPAddress, long>();
var listener = new TcpListener(address, port);
listener.Start();
File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "server.json"),
    JsonSerializer.Serialize(new { host = address.ToString(), port, pin = cert.GetCertHashString(HashAlgorithmName.SHA256) }));
Console.WriteLine($"PhamNhanServer listening on {address}:{port}");

while (true)
{
    var client = await listener.AcceptTcpClientAsync();
    if (!slots.Wait(0)) { client.Dispose(); continue; }
    _ = Task.Run(() =>
    {
        try { Serve(client); }
        catch (AuthenticationException ex) { Console.Error.WriteLine($"{DateTime.UtcNow:u} TLS: {ex.GetBaseException().Message}"); }
        catch (InvalidDataException ex) { Console.Error.WriteLine($"{DateTime.UtcNow:u} InvalidDataException: {ex.Message}"); }
        catch (Exception ex) { Console.Error.WriteLine($"{DateTime.UtcNow:u} {ex.GetType().Name}"); }
        finally { client.Dispose(); slots.Release(); }
    });
}

void Serve(TcpClient client)
{
    var ip = ((IPEndPoint)client.Client.RemoteEndPoint!).Address;
    if (ip.GetAddressBytes()[0] != address.GetAddressBytes()[0]) return;
    client.NoDelay = true;
    client.ReceiveTimeout = 15000;
    client.SendTimeout = 5000;
    using var tls = new SslStream(client.GetStream());
    tls.AuthenticateAsServer(cert, false, SslProtocols.Tls12, false);
    using var reader = new StreamReader(tls, Encoding.UTF8, false, 4096, true);
    using var writer = new StreamWriter(tls, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
    void Send(object payload) => writer.WriteLine(JsonSerializer.Serialize(payload, json));
    T Read<T>(int limit)
    {
        var line = new StringBuilder();
        while (line.Length < limit)
        {
            int c = reader.Read();
            if (c < 0) throw new EndOfStreamException();
            if (c == '\n') return JsonSerializer.Deserialize<T>(line.ToString(), json) ?? throw new InvalidDataException();
            line.Append((char)c);
        }
        throw new InvalidDataException();
    }

    var login = Read<Login>(1024);
    if (login.Protocol != 3)
    {
        Send(new { error = "Hãy cập nhật game lên v3 để vào máy chủ có PvP." });
        return;
    }
    if (login.Name == null || !Regex.IsMatch(login.Name, @"\A[A-Za-z0-9_]{3,20}\z")
        || login.Password is not { Length: >= 8 and <= 72 })
    {
        Send(new { error = "Tên 3–20 ký tự A-Z, a-z, 0-9 hoặc _. Mật khẩu 8–72 ký tự." });
        return;
    }
    long now = Environment.TickCount64;
    long last = attempts.GetOrAdd(ip, now - 1000);
    if (now - last < 750 || !attempts.TryUpdate(ip, now, last))
    {
        Send(new { error = "Vui lòng thử lại sau một giây." });
        return;
    }
    string name = login.Name;
    string? progress;
    try
    {
        if (!accounts.Authenticate(name, login.Password, login.Register, out progress))
        {
            Send(new { error = login.Register ? "Tên tài khoản đã được dùng." : "Sai tài khoản hoặc mật khẩu." });
            return;
        }
    }
    catch (Exception ex) when (ex is InvalidDataException or JsonException or InvalidOperationException or FormatException)
    {
        Send(new { error = "Không đọc được tiến độ trên máy chủ. Bản lưu vẫn được giữ nguyên." });
        Console.Error.WriteLine($"{DateTime.UtcNow:u} Lỗi đọc bản lưu: {ex.GetType().Name}");
        return;
    }
    // Use the same character save as the Unity hotbar, including older saves.
    static int ReadFires(JsonElement player) =>
        player.TryGetProperty("collectedFires",out var bits) && bits.ValueKind==JsonValueKind.Number &&
        bits.TryGetInt32(out int mask) ? mask & PhamNhanVanDao.SkillTrial.NineLotus.All : 0;
    static int ReadRealm(JsonElement player) =>
        player.TryGetProperty("realm",out var rank) && rank.ValueKind==JsonValueKind.Number && rank.TryGetInt32(out int value)
            && value is >=0 and <=9 ? value : 0;
    var fighter = new Fighter(name);
    if(!string.IsNullOrEmpty(progress))
    {
        using var data=JsonDocument.Parse(progress);
        var player=data.RootElement.GetProperty("player");
        fighter.CollectedFires=ReadFires(player);
        fighter.Realm=ReadRealm(player);
    }
    bool joined;
    lock (online) joined = online.TryAdd(name, fighter);
    if (!joined)
    {
        Send(new { error = "Tài khoản đang online." });
        return;
    }
    try
    {
        Send(new { ok = true, progress, extended = login.Extended, skillPvp = login.Extended });
        var lastHits = new long[training.Count];
        int learned=0;
        void LearnFire(int code)=>learned |= 1<<(code-1);
        while (true)
        {
            var tick = Read<Tick>(131072);
            if (tick.Progress is { Length: > 0 } save)
            {
                if (save.Length > 32768) throw new InvalidDataException();
                using var doc = JsonDocument.Parse(save);
                var root = doc.RootElement;
                if (root.GetProperty("version").GetInt32() != 1 || root.GetProperty("player").GetProperty("id").GetString() != name)
                    throw new InvalidDataException();
                accounts.Save(name, save);
            }
            if (tick.Leave) { Send(new { ok = true }); return; }
            var p = tick.Present ? tick.Pose : null;
            if (p != null && (Math.Abs(p.X) > 1000 || Math.Abs(p.Y) > 1000 || p.Lift is < 0 or > 10 ||
                p.Frame is not { Length: > 0 and < 64 } || p.Robe is < 0 or > 4)) throw new InvalidDataException();
            if (p != null && !p.ValidGear()) throw new InvalidDataException();
            if (p?.Skill != null && (!login.SkillEffects || !p.ValidSkill(effectIds))) p = p with { Skill = null };
            if (tick.Actions is { Length: > 64 }) throw new InvalidDataException();
            PostAction[] actions = login.Extended && tick.Actions is { Length: > 0 } batch
                ? batch : tick.Action.kind == 0 ? [] : [tick.Action];
            DuelState fight;
            Avatar[] players;
            lock (online)
            {
                long time = Environment.TickCount64;
                fighter.Update(p, online.Values, time);
                Fighter.ResolveFlames(online.Values,time,training);
                foreach (var hit in actions)
                {
                    if (hit.source == null || !skills.TryGetValue(hit.source, out var skill)) continue;
                    if (hit.kind is PostAction.Ignite or PostAction.Quench)
                        fighter.FireAction(hit,skill,time);
                    else if (hit.kind == PostAction.Skill && hit.target is { Length: > 0 and <= 20 } &&
                             online.TryGetValue(hit.target, out var target))
                        fighter.HitSkill(target, skill, hit, time);
                }
                fight = fighter.Status(time);
                if(actions.Length>0 && (fight.extinguishedCast>0 || actions.Any(h=>h.source==PhamNhanVanDao.SkillTrial.NineLotus.Id)))
                    actions=actions.Where(fighter.CanHitPost).ToArray();
                players = online.Values.Where(a => a != fighter && a.Pose != null)
                    .Select(a => new Avatar(a.Name, login.SkillEffects ? a.Pose! : a.Pose!.Legacy(login.Extended), a.Status(time))).ToArray();
            }
            var posts = p == null ? null : training.Update(p, fight.down > 0 ? [] : actions, lastHits, login.Extended, LearnFire);
            fight.learnedFires=learned;
            Send(new { ok = true, posts, players, fight });
            Thread.Sleep(20);
        }
    }
    finally { lock (online) online.Remove(name); }
}

record Login(int Protocol, string Name, string Password, bool Register, bool Extended = false, bool SkillEffects = false);
record Pose(float X, float Y, float Lift, string Frame, int Robe, WeaponPose Gear, SkillPose? Skill = null)
{
    public Pose Legacy(bool extended)
    {
        var gear = Gear;
        if (gear.weapon > (extended ? 37 : 36)) gear.weapon = 0;
        return this with { Gear = gear, Skill = null };
    }

    public bool ValidSkill(HashSet<string> catalog)
    {
        var s = Skill!;
        bool Known(string? id) => string.IsNullOrEmpty(id) || (id.Length <= 24 && catalog.Contains(id));
        static bool Point(float x, float y) => Math.Abs(x) <= 1000 && Math.Abs(y) <= 1000;
        if (!Known(s.id) || !Known(s.field) || !Known(s.mark) || !Known(s.guard) ||
            !Point(s.startX,s.startY) || !Point(s.goalX,s.goalY) || !Point(s.fieldX,s.fieldY) ||
            !Point(s.markX,s.markY) || !Point(s.fromX,s.fromY) || !Point(s.targetX,s.targetY) ||
            s.radius is < 0 or > 30 || s.guardianLeft is < 0 or > 120 || s.guardianAge is < 0 or > 120 ||
            s.serial < 0 || s.beat is < 0 or > 350) return false;
        if (s.swordTargets is { Length: > 0 } targets)
        {
            if (s.id != "VK01-1" || s.firstSword is < 0 or >= 350 || targets.Length % 2 != 0 ||
                s.firstSword + targets.Length / 2 > 350 || targets.Any(v => Math.Abs(v) > 1000)) return false;
        }
        else if (s.firstSword != 0) return false;
        if (string.IsNullOrEmpty(s.id)) return s.guardianLeft > 0 || !string.IsNullOrEmpty(s.field) ||
            !string.IsNullOrEmpty(s.guard) || !string.IsNullOrEmpty(s.mark);
        return s.duration is > 0 and <= 60 && s.age >= 0 && s.age <= s.duration &&
            s.release is >= 0 and <= 60 && s.arrival is >= 0 and <= 60;
    }

    static bool ValidHand(HandPose h) => Math.Abs(h.x) <= 4 && Math.Abs(h.y) <= 4 && Math.Abs(h.z) <= 8 &&
        h.angle is >= 0 and <= 360 && Math.Abs(h.width) <= 6 && Math.Abs(h.height) <= 6 && Math.Abs((long)h.order) <= 100;

    public bool ValidGear() => Gear.sword is >= 0 and < 4 && TreasureStats.Valid(Gear.weapon, Gear.relic) &&
        Gear.move is >= 0 and <= 2 && Gear.phase is >= 0 and <= 1 && Gear.landing is >= 0 and <= 1 &&
        Math.Abs(Gear.aimX) <= 1.01f && Math.Abs(Gear.aimY) <= 1.01f &&
        Math.Abs(Gear.gripX) <= 2 && Math.Abs(Gear.gripY) <= 2 && Gear.speed is >= 0 and <= 100 &&
        ValidHand(Gear.main) && ValidHand(Gear.off);
}
record Avatar(string Name, Pose Pose, DuelState Fight);
record Tick(bool Present, Pose? Pose, string? Progress, bool Leave, PostAction Action, PostAction[]? Actions);

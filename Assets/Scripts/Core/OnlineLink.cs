using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using UnityEngine;

namespace PhamNhanVanDao.Core
{
    // Một luồng I/O cho mỗi client. Chỉ giữ tư thế và bản lưu mới nhất khi mạng chậm.
    internal sealed class OnlineLink : IDisposable
    {
        [Serializable] internal sealed class Endpoint { public string host, pin; public int port; }
        [Serializable] private sealed class Login { public int protocol = 3; public bool extended = true, skillEffects = true; public string name, password; public bool register; }
        [Serializable] internal sealed class Pose { public float x, y, lift; public string frame; public int robe; public WeaponPose gear; public SkillPose skill; }
        [Serializable] internal sealed class Avatar { public string name; public Pose pose; public DuelState fight; }
        [Serializable] internal sealed class Reply { public bool ok, extended, skillPvp; public string error, progress; public Avatar[] players; public PostState[] posts; public DuelState fight; }

        private readonly TcpClient client = new() { NoDelay = true, ReceiveTimeout = 10000, SendTimeout = 5000 };
        private readonly Thread worker;
        private volatile bool leaving;
        private string pendingSave;
        public readonly string Name;
        public volatile Reply Welcome;
        public volatile Reply World;
        // Tư thế có thể thay thế, còn mỗi lần chạm bia chỉ gửi đúng một lần.
        public readonly ConcurrentQueue<PostAction> Actions = new();
        public volatile Pose Local;
        public volatile string Error;

        public OnlineLink(Endpoint endpoint, string name, string password, bool register)
        {
            Name = name;
            var login = new Login { name = name, password = password, register = register };
            worker = new Thread(() => Run(endpoint, login)) { IsBackground = true };
            worker.Start();
        }

        private void Run(Endpoint endpoint, Login login)
        {
            try
            {
                if (!client.ConnectAsync(endpoint.host, endpoint.port).Wait(6000)) throw new TimeoutException();
                using var tls = new SslStream(client.GetStream(), false, (_, cert, __, ___) =>
                {
                    if (cert == null) return false;
                    using var sha = SHA256.Create();
                    return BitConverter.ToString(sha.ComputeHash(cert.GetRawCertData())).Replace("-", "") == endpoint.pin;
                });
                tls.AuthenticateAsClient("PhamNhanServer", null, SslProtocols.Tls12, false);
                using var input = new StreamReader(tls, Encoding.UTF8);
                using var output = new StreamWriter(tls, new UTF8Encoding(false)) { NewLine = "\n", AutoFlush = true };
                Reply Exchange(string message)
                {
                    output.WriteLine(message);
                    var line = input.ReadLine() ?? throw new EndOfStreamException();
                    return JsonUtility.FromJson<Reply>(line) ?? throw new InvalidDataException();
                }

                var welcome = Exchange(JsonUtility.ToJson(login));
                login.password = null;
                if (!welcome.ok) { Error = welcome.error ?? "Đăng nhập thất bại."; return; }
                Welcome = welcome;
                while (true)
                {
                    bool closing = leaving;
                    var pose = Local;
                    var save = Interlocked.Exchange(ref pendingSave, null);
                    // Vạn Kiếm có thể chạm nhiều mục tiêu giữa hai lần gửi.
                    PostAction action = default;
                    PostAction[] batch = null;
                    if (!welcome.skillPvp) Actions.TryDequeue(out action);
                    else if (!Actions.IsEmpty)
                    {
                        batch = new PostAction[Math.Min(64, Actions.Count)];
                        for (int i = 0; i < batch.Length; i++) Actions.TryDequeue(out batch[i]);
                    }
                    var reply = Exchange(JsonUtility.ToJson(new UpdateMessage
                    {
                        present = pose != null, pose = pose, progress = save, leave = closing, action = action, actions = batch
                    }));
                    if (!reply.ok) throw new InvalidDataException();
                    if (closing) return;
                    World = reply;
                    Thread.Sleep(45);
                }
            }
            catch (AuthenticationException) { Error = "Không xác minh được máy chủ. Kiểm tra server.json."; }
            catch (Exception) { Error = "Mất kết nối máy chủ. Kiểm tra Radmin VPN và server."; }
            finally { client.Close(); }
        }

        [Serializable] private sealed class UpdateMessage { public string progress; public bool leave, present; public Pose pose; public PostAction action; public PostAction[] actions; }
        public void Save(string data) => Interlocked.Exchange(ref pendingSave, data);
        public void Dispose()
        {
            leaving = true;
            if (Welcome != null) worker.Join(2500);
            client.Close();
        }
    }
}

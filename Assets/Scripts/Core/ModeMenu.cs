using System.IO;
using PhamNhanVanDao.UI;
using PhamNhanVanDao.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PhamNhanVanDao.Core
{
    public sealed class ModeMenu : MonoBehaviour
    {
        [SerializeField] private Texture2D map;
        private RectTransform panel;
        private Font font;
        private InputField account, password;
        private Text status;
        private OnlineLink connection;
        internal static string Notice;

        private void Awake()
        {
            SaveGame.Unload();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var events = new GameObject("Nhập liệu", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            var canvas = new GameObject("Chọn chế độ", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var bg = UiKit.Covering("Thanh Huyền Tông", canvas.transform).gameObject.AddComponent<RawImage>();
            bg.texture = map;
            bg.color = new Color(.45f, .56f, .55f);
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = (float)map.width / map.height;

            var center = Vector2.one * .5f;
            panel = UiKit.Rect("Nhập môn", canvas.transform, center, center, Vector2.zero, new Vector2(492, 558));
            UiKit.Rounded(panel, 18, UiKit.Ink);
            UiKit.Border(panel, 18, UiKit.Gold);
            Label(26, "PHÀM NHÂN VẤN ĐẠO", 30, UiKit.Gold);
            Label(66, "T H A N H   H U Y Ề N   T Ô N G", 14, UiKit.Muted);
            Button(40, 122, 248, "Chơi Offline", UiKit.Jade, () => SceneManager.LoadScene(PeakTraining.Home));
            Button(300, 122, 152, "Sân thử", UiKit.Row, () => SceneManager.LoadScene("Prototype"));
            Label(171, "Dùng tiến độ trên máy • Không cần kết nối", 15, UiKit.Muted);
            UiKit.Paint(UiKit.TopLeft("Phân cách", panel, 40, 224, 412, 1), UiKit.Row);
            Label(239, "Online  /  Radmin VPN", 20, UiKit.Gold);
            account = Field(295, "Tài khoản  •  3–20 ký tự", false);
            password = Field(355, "Mật khẩu  •  8–72 ký tự", true);
            Button(40, 424, 198, "Đăng nhập", UiKit.Jade, () => Connect(false));
            Button(254, 424, 198, "Đăng ký", UiKit.Row, () => Connect(true));
            status = Label(489, Notice ?? "Tiến độ Online được lưu riêng trên máy chủ.", 15, UiKit.Muted);
            Notice = null;
        }

        private Text Label(int y, string title, int size, Color color) =>
            UiKit.Label(panel, 26, y, 440, 42, title, font, size, color, TextAnchor.MiddleCenter, true);

        private void Button(int x, int y, int width, string title, Color color, UnityEngine.Events.UnityAction click)
        {
            var area = UiKit.TopLeft(title, panel, x, y, width, 50);
            var image = UiKit.Rounded(area, 8, color, true);
            var button = area.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(click);
            UiKit.Label(area, 0, 0, width, 50, title, font, 19, UiKit.Paper, TextAnchor.MiddleCenter, true);
        }

        private InputField Field(int y, string hint, bool secret)
        {
            var area = UiKit.TopLeft(hint, panel, 40, y, 412, 48);
            var image = UiKit.Rounded(area, 7, UiKit.Panel, true);
            var field = area.gameObject.AddComponent<InputField>();
            field.targetGraphic = image;
            field.textComponent = UiKit.Label(area, 15, 0, 382, 48, "", font, 17, UiKit.Paper);
            field.textComponent.supportRichText = false;
            field.textComponent.horizontalOverflow = HorizontalWrapMode.Overflow;
            field.placeholder = UiKit.Label(area, 15, 0, 382, 48, hint, font, 17, UiKit.Muted);
            field.characterLimit = secret ? 72 : 20;
            if (secret) field.contentType = InputField.ContentType.Password;
            return field;
        }

        private void Connect(bool register)
        {
            if (connection != null) return;
            if (account.text.Trim().Length < 3 || password.text.Length < 8)
            {
                status.text = "Cần tên từ 3 ký tự và mật khẩu từ 8 ký tự.";
                return;
            }
            try
            {
                string path = Path.Combine(Application.streamingAssetsPath, "server.json");
                var endpoint = JsonUtility.FromJson<OnlineLink.Endpoint>(File.ReadAllText(path));
                if (endpoint.pin?.Length != 64 || string.IsNullOrEmpty(endpoint.host)) throw new InvalidDataException();
                connection = new OnlineLink(endpoint, account.text.Trim(), password.text, register);
                password.text = "";
                status.text = "Đang kết nối máy chủ…";
            }
            catch (System.Exception) { status.text = "Thiếu hoặc sai file server.json của máy chủ."; }
        }

        private void Update()
        {
            if (connection == null) return;
            if (connection.Error != null)
            {
                status.text = connection.Error;
                connection.Dispose();
                connection = null;
                return;
            }
            if (connection.Welcome == null) return;
            try { SaveGame.BeginOnline(connection.Name, connection.Welcome.progress, connection.Save); }
            catch (System.Exception)
            {
                status.text = "Không đọc được dữ liệu Online. Bản lưu vẫn được giữ.";
                connection.Dispose();
                connection = null;
                return;
            }
            new GameObject("Phiên Online").AddComponent<OnlineSession>().Begin(connection);
            connection = null;
            SceneManager.LoadScene(PeakTraining.Home);
        }

        private void OnDestroy() => connection?.Dispose();
    }
}

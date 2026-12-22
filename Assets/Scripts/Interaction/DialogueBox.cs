using System;
using System.Collections.Generic;
using PhamNhanVanDao.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PhamNhanVanDao.Interaction
{
    /// <summary>
    /// Hộp thoại dưới màn hình và lời nhắc "[E] Trò chuyện" treo trên đầu thứ đang ở trong tầm. Đặt trên một ô phủ kín
    /// Canvas giao diện; các khung chữ tự dựng khi chạy, cùng màu với bản đồ và đồng hồ (nền xanh rêu, viền vàng, chữ kem).
    /// Đang nói chuyện thì nhân vật đứng yên. E / Space / Enter / chuột trái: hiện hết câu đang chạy chữ hoặc sang câu sau;
    /// Esc: thôi nói chuyện.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class DialogueBox : MonoBehaviour
    {
        private static readonly Color Frame = new Color(0.631f, 0.502f, 0.275f, 1f);
        private static readonly Color Panel = new Color(0.0745f, 0.137f, 0.122f, 0.95f);
        private static readonly Color Cream = new Color(0.953f, 0.902f, 0.773f, 1f);
        private static readonly Color Gold = new Color(0.93f, 0.8f, 0.5f, 1f);

        [SerializeField, Min(1f)] private float charactersPerSecond = 45f;
        [SerializeField] private Vector2 boxSize = new Vector2(1060f, 172f);
        [SerializeField, Min(0f)] private float boxBottom = 34f;

        /// <summary>Hộp thoại của scene, hoặc null.</summary>
        public static DialogueBox Instance { get; private set; }

        public static bool IsOpen => Instance != null && Instance.open;

        /// <summary>Khung hình vừa đóng hộp thoại (để phím E vừa đóng không mở lại ngay).</summary>
        public static int ClosedFrame { get; private set; } = -1;

        private RectTransform area;
        private Canvas canvas;
        private Camera view;
        private GameObject box;
        private RectTransform speakerPlate;
        private Text speakerText;
        private Text bodyText;
        private Text nextHint;
        private RectTransform prompt;
        private Text promptText;
        private RectTransform promptBar;
        private float promptProgress;
        private Interactable promptTarget;
        private string promptShown;
        private InputAction next;
        private InputAction stop;

        private IReadOnlyList<DialogueData.Line> lines;
        private string defaultSpeaker;
        private int index;
        private float shown;
        private bool open;
        private int openedFrame;
        private Action onClosed;
        private PlayerController lockedPlayer;
        private bool restorePlayer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("Scene có hai hộp thoại, bỏ bớt một.", this);
                Destroy(this);
                return;
            }
            Instance = this;
            area = (RectTransform)transform;
            canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("Hộp thoại phải nằm trong một Canvas.", this);
                enabled = false;
                return;
            }
            Font font = PickFont();
            BuildPrompt(font);
            BuildBox(font);

            next = new InputAction("Hội thoại: tiếp", InputActionType.Button);
            next.AddBinding("<Keyboard>/e");
            next.AddBinding("<Keyboard>/space");
            next.AddBinding("<Keyboard>/enter");
            next.AddBinding("<Keyboard>/numpadEnter");
            next.AddBinding("<Mouse>/leftButton");
            next.AddBinding("<Gamepad>/buttonSouth");
            next.AddBinding("<Gamepad>/buttonNorth");
            stop = new InputAction("Hội thoại: thôi", InputActionType.Button);
            stop.AddBinding("<Keyboard>/escape");
            stop.AddBinding("<Gamepad>/buttonEast");
        }

        private void OnDisable()
        {
            Close();
            if (prompt != null)
                prompt.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            next?.Dispose();
            stop?.Dispose();
            if (Instance == this)
                Instance = null;
        }

        // ------------------------------------------------------------------ nói chuyện

        /// <summary>Mở hộp thoại. <paramref name="speaker"/> là tên người nói cho các câu không ghi người nói.</summary>
        public void Show(DialogueData dialogue, string speaker, PlayerController player, Action closed = null) =>
            Show(dialogue != null ? dialogue.Lines : null, speaker, player, closed);

        public void Show(IReadOnlyList<DialogueData.Line> say, string speaker, PlayerController player, Action closed = null)
        {
            if (!enabled || say == null || say.Count == 0)
            {
                closed?.Invoke();
                return;
            }
            Close();
            lines = say;
            defaultSpeaker = speaker;
            onClosed = closed;
            index = 0;
            open = true;
            openedFrame = Time.frameCount;
            lockedPlayer = player;
            restorePlayer = player != null && player.enabled;
            if (player != null)
                player.enabled = false;
            transform.SetAsLastSibling();
            prompt.gameObject.SetActive(false);
            box.SetActive(true);
            next.Enable();
            stop.Enable();
            ShowLine();
        }

        /// <summary>Đóng hộp thoại (nếu đang mở), trả lại quyền đi cho nhân vật.</summary>
        public void Close()
        {
            if (!open)
                return;
            open = false;
            ClosedFrame = Time.frameCount;
            box.SetActive(false);
            next.Disable();
            stop.Disable();
            if (lockedPlayer != null && restorePlayer)
                lockedPlayer.enabled = true;
            lockedPlayer = null;
            Action done = onClosed;
            onClosed = null;
            done?.Invoke();
        }

        private void Update()
        {
            if (!open || Time.frameCount == openedFrame)
                return;
            if (stop.WasPressedThisFrame())
            {
                Close();
                return;
            }
            bool pressed = next.WasPressedThisFrame();
            string text = lines[index].text ?? string.Empty;
            if (shown < text.Length)
            {
                shown = pressed ? text.Length : Mathf.Min(text.Length, shown + Time.unscaledDeltaTime * charactersPerSecond);
                bodyText.text = text.Substring(0, Mathf.FloorToInt(shown));
            }
            else if (pressed)
            {
                index++;
                if (index >= lines.Count)
                {
                    Close();
                    return;
                }
                ShowLine();
            }
            bool done = shown >= text.Length;
            nextHint.enabled = done;
            if (done)
                nextHint.color = new Color(Cream.r, Cream.g, Cream.b, 0.55f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f));
        }

        private void ShowLine()
        {
            DialogueData.Line line = lines[index];
            string who = string.IsNullOrEmpty(line.speaker) ? defaultSpeaker : line.speaker;
            speakerPlate.gameObject.SetActive(!string.IsNullOrEmpty(who));
            speakerText.text = who;
            speakerPlate.sizeDelta = new Vector2(speakerText.preferredWidth + 40f, speakerPlate.sizeDelta.y);
            shown = 0f;
            bodyText.text = string.Empty;
            nextHint.text = index + 1 < lines.Count ? "[E] tiếp ›" : "[E] xong";
            nextHint.enabled = false;
        }

        // ------------------------------------------------------------------ lời nhắc trên đầu

        /// <summary>Thứ lời nhắc "[E] ..." chỉ vào (null: ẩn).</summary>
        public void SetPrompt(Interactable target)
        {
            promptTarget = target;
        }

        /// <summary>Thanh tiến độ dưới lời nhắc khi đang giữ E, từ 0 tới 1 (0: ẩn).</summary>
        public void SetPromptProgress(float progress)
        {
            promptProgress = Mathf.Clamp01(progress);
        }

        private void LateUpdate()
        {
            bool show = !open && promptTarget != null && promptTarget.isActiveAndEnabled;
            if (show)
            {
                if (view == null)
                    view = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
                Vector3 screen = view != null ? view.WorldToScreenPoint(promptTarget.PromptAnchor) : Vector3.back;
                Camera eye = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                Vector2 local = default;
                show = screen.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, eye, out local);
                if (show)
                {
                    // neo lời nhắc ở giữa ô phủ: đổi từ toạ độ quanh tâm xoay sang quanh điểm neo
                    prompt.anchoredPosition = local - area.rect.center + new Vector2(0f, 6f);
                    string text = $"<color=#EECC80><b>{promptTarget.Title}</b></color>   [E] {promptTarget.Verb}";
                    if (text != promptShown)
                    {
                        promptShown = text;
                        promptText.text = text;
                        prompt.sizeDelta = new Vector2(promptText.preferredWidth + 30f, prompt.sizeDelta.y);
                    }
                }
            }
            if (prompt.gameObject.activeSelf != show)
                prompt.gameObject.SetActive(show);
            if (show)
            {
                bool filling = promptProgress > 0f;
                if (promptBar.gameObject.activeSelf != filling)
                    promptBar.gameObject.SetActive(filling);
                if (filling)
                    promptBar.anchorMax = new Vector2(promptProgress, promptBar.anchorMax.y);
            }
        }

        // ------------------------------------------------------------------ dựng khung chữ

        private Font PickFont()
        {
            // cùng phông với bản đồ, đồng hồ (phông có dấu tiếng Việt)
            Text sample = canvas.GetComponentInChildren<Text>(true);
            return sample != null && sample.font != null ? sample.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private void BuildPrompt(Font font)
        {
            prompt = NewRect("Lời nhắc E", area);
            prompt.anchorMin = prompt.anchorMax = new Vector2(0.5f, 0.5f);
            prompt.pivot = new Vector2(0.5f, 0f);
            prompt.sizeDelta = new Vector2(200f, 34f);
            Image back = prompt.gameObject.AddComponent<Image>();
            back.color = new Color(Panel.r, Panel.g, Panel.b, 0.88f);
            back.raycastTarget = false;
            var edge = prompt.gameObject.AddComponent<Outline>();
            edge.effectColor = Frame;
            edge.effectDistance = new Vector2(1.5f, -1.5f);
            promptText = NewText("Chữ", prompt, font, 18, Cream, TextAnchor.MiddleCenter);
            Stretch(promptText.rectTransform, Vector2.zero, Vector2.zero);
            promptText.horizontalOverflow = HorizontalWrapMode.Overflow;
            promptText.supportRichText = true;
            // thanh tiến độ khi giữ E: dải mỏng màu vàng ở mép dưới lời nhắc
            promptBar = NewRect("Tiến độ giữ E", prompt);
            promptBar.anchorMin = new Vector2(0f, 0f);
            promptBar.anchorMax = new Vector2(0f, 0f);
            promptBar.pivot = new Vector2(0f, 0f);
            promptBar.offsetMin = new Vector2(3f, 3f);
            promptBar.offsetMax = new Vector2(-3f, 7f);
            Image fill = promptBar.gameObject.AddComponent<Image>();
            fill.color = new Color(0.93f, 0.8f, 0.5f, 0.95f);
            fill.raycastTarget = false;
            promptBar.gameObject.SetActive(false);
            prompt.gameObject.SetActive(false);
        }

        private void BuildBox(Font font)
        {
            var root = NewRect("Hộp thoại", area);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0f);
            root.pivot = new Vector2(0.5f, 0f);
            root.anchoredPosition = new Vector2(0f, boxBottom);
            root.sizeDelta = boxSize;
            box = root.gameObject;

            Stretch(NewImage("Viền", root, Frame).rectTransform, Vector2.zero, Vector2.zero);
            Stretch(NewImage("Nền", root, Panel).rectTransform, new Vector2(3f, 3f), new Vector2(-3f, -3f));

            bodyText = NewText("Lời", root, font, 25, Cream, TextAnchor.UpperLeft);
            Stretch(bodyText.rectTransform, new Vector2(38f, 30f), new Vector2(-38f, -34f));
            bodyText.lineSpacing = 1.15f;
            bodyText.supportRichText = false;

            nextHint = NewText("Tiếp", root, font, 17, Cream, TextAnchor.LowerRight);
            RectTransform hint = nextHint.rectTransform;
            hint.anchorMin = hint.anchorMax = new Vector2(1f, 0f);
            hint.pivot = new Vector2(1f, 0f);
            hint.anchoredPosition = new Vector2(-20f, 10f);
            hint.sizeDelta = new Vector2(220f, 24f);

            // bảng tên người nói, đè lên mép trên bên trái
            speakerPlate = NewRect("Tên", root);
            speakerPlate.anchorMin = speakerPlate.anchorMax = new Vector2(0f, 1f);
            speakerPlate.pivot = new Vector2(0f, 0.5f);
            speakerPlate.anchoredPosition = new Vector2(26f, 0f);
            speakerPlate.sizeDelta = new Vector2(220f, 38f);
            Stretch(NewImage("Viền", speakerPlate, Frame).rectTransform, Vector2.zero, Vector2.zero);
            Stretch(NewImage("Nền", speakerPlate, Panel).rectTransform, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            speakerText = NewText("Chữ", speakerPlate, font, 21, Gold, TextAnchor.MiddleCenter);
            speakerText.fontStyle = FontStyle.Bold;
            speakerText.horizontalOverflow = HorizontalWrapMode.Overflow;
            Stretch(speakerText.rectTransform, Vector2.zero, Vector2.zero);

            box.SetActive(false);
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image NewImage(string name, Transform parent, Color color)
        {
            Image image = NewRect(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text NewText(string name, Transform parent, Font font, int size, Color color, TextAnchor align)
        {
            Text text = NewRect(name, parent).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.6f);
            return text;
        }

        private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.SkillTrial
{
    internal sealed class TrialVisuals
    {
        private sealed class Clip
        {
            public RawImage Image;
            public float Start, End, Width, Height, Rotation, Spin;
            public Vector2 From, To;
            public Vector2Int Grid;
            public int Frames;
            public Color Tint;
            public bool Repeat;
        }

        private readonly Dictionary<string, Texture2D> textures = new();
        private readonly List<Clip> clips = new();
        private readonly List<(Text Text, Vector2 Position, float Until)> labels = new();
        private readonly RectTransform plane;
        private readonly Font font;

        public TrialVisuals(RectTransform plane, Font font)
        {
            this.plane = plane;
            this.font = font;
        }

        public Texture2D Texture(string id)
        {
            if (!textures.TryGetValue(id, out var texture))
            {
                texture = Resources.Load<Texture2D>("SkillTrial/" + id);
                textures.Add(id, texture);
            }
            return texture;
        }

        public static Rect Tile(int current, Vector2Int grid)
        {
            int row = current / grid.x;
            int column = current % grid.x;
            return new Rect((float)column / grid.x, 1f - (row + 1f) / grid.y, 1f / grid.x, 1f / grid.y);
        }

        public void Spawn(string id, Vector2 from, Vector2 to, float width, float height, Color tint, float start,
            float life = 0.63f, float angle = 0f, float spin = 0f, bool repeat = false)
        {
            Texture2D image = Texture(id);
            if (image == null)
                return;
            var go = new GameObject("VFX " + id, typeof(RectTransform), typeof(RawImage));
            var raw = go.GetComponent<RawImage>();
            raw.transform.SetParent(plane, false);
            raw.raycastTarget = false;
            raw.texture = image;
            (Vector2Int grid, int frames) = id switch
            {
                "aura" or "fire" => (new Vector2Int(8, 4), 32),
                "burst" => (new Vector2Int(8, 4), 27),
                "spark" or "swirl" => (new Vector2Int(8, 8), 64),
                "slash" or "lightning" or "ice" or "splash" or "smoke" => (new Vector2Int(12, 1), 12),
                _ => (Vector2Int.one, 1),
            };
            go.SetActive(false);
            clips.Add(new Clip
            {
                Image = raw, Grid = grid, Frames = frames, From = from, To = to, Width = width, Height = height,
                Tint = tint, Start = start, End = start + life, Rotation = angle, Spin = spin, Repeat = repeat,
            });
        }

        public void Number(string value, Vector2 position, Color color, float now)
        {
            var go = new GameObject("Phản hồi " + value, typeof(RectTransform), typeof(Text), typeof(Outline));
            go.transform.SetParent(plane, false);
            var ui = go.GetComponent<Text>();
            ui.text = value;
            ui.font = font;
            ui.alignment = TextAnchor.MiddleCenter;
            ui.fontSize = 24;
            ui.fontStyle = FontStyle.Bold;
            ui.color = color;
            ui.raycastTarget = false;
            ui.rectTransform.sizeDelta = new Vector2(200, 36);
            ui.rectTransform.anchoredPosition = position;
            go.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.9f);
            labels.Add((ui, position, now + 0.8f));
        }

        public void Update(float now)
        {
            for (int i = clips.Count - 1; i >= 0; i--)
            {
                Clip clip = clips[i];
                if (now >= clip.End)
                {
                    Object.Destroy(clip.Image.gameObject);
                    clips.RemoveAt(i);
                    continue;
                }
                if (now < clip.Start)
                    continue;
                clip.Image.gameObject.SetActive(true);
                float t = Mathf.InverseLerp(clip.Start, clip.End, now);
                float animation = clip.Repeat ? Mathf.Repeat((now - clip.Start) * 1.6f, 1f) : t;
                clip.Image.uvRect = Tile(Mathf.Min(clip.Frames - 1, (int)(animation * clip.Frames)), clip.Grid);
                float scale = Mathf.Lerp(0.74f, 1.10f, t);
                var rt = clip.Image.rectTransform;
                rt.anchoredPosition = Vector2.Lerp(clip.From, clip.To, t);
                rt.sizeDelta = new Vector2(clip.Width, clip.Height) * scale;
                rt.localRotation = Quaternion.Euler(0, 0, clip.Rotation + clip.Spin * t);
                Color tint = clip.Tint;
                tint.a *= Mathf.SmoothStep(0, 1, Mathf.Min(t * 10f, (1f - t) * 5f));
                clip.Image.color = tint;
            }
            for (int i = labels.Count - 1; i >= 0; i--)
            {
                var item = labels[i];
                if (now >= item.Until)
                {
                    Object.Destroy(item.Text.gameObject);
                    labels.RemoveAt(i);
                    continue;
                }
                float t = 1f - (item.Until - now) / 0.8f;
                item.Text.rectTransform.anchoredPosition = item.Position + Vector2.up * (38f * t);
                Color color = item.Text.color;
                color.a = Mathf.Clamp01((1f - t) * 3f);
                item.Text.color = color;
            }
        }

        public void Clear()
        {
            foreach (Clip clip in clips)
                Object.Destroy(clip.Image.gameObject);
            foreach (var item in labels)
                Object.Destroy(item.Text.gameObject);
            clips.Clear();
            labels.Clear();
        }
    }
}


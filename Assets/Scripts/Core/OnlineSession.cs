using System.Collections.Generic;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace PhamNhanVanDao.Core
{
    [DefaultExecutionOrder(1100)]
    internal sealed class OnlineSession : MonoBehaviour
    {
        private OnlineLink link;
        private readonly Dictionary<string, (Sprite sprite, PlayerSpriteAnimation.Row row)> frames = new();
        private PlayerSpriteAnimation animationFrames;
        private readonly Dictionary<string, (SpriteRenderer body, HeroActionView effects)> others = new();
        private readonly List<string> gone = new();
        private SpriteRenderer local;
        private PlayerController player;
        private Vector3 scale;
        private float nextPose, nextSave;
        private bool background;
        private GUIStyle label;
        private Material costume;
        private MaterialPropertyBlock tint;

        internal void Begin(OnlineLink connection)
        {
            link = connection;
            DontDestroyOnLoad(gameObject);
            background = Application.runInBackground;
            Application.runInBackground = true;
            costume = new Material(Resources.Load<Shader>("SkillTrial/AirborneHero"));
            tint = new MaterialPropertyBlock();
            SceneManager.sceneLoaded += EnterScene;
        }

        private void EnterScene(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            foreach (var actor in others.Values) actor.effects.Dispose();
            others.Clear();
            link.Local = null;
            link.Actions.Clear();
            if (scene.name != PeakTraining.Home) return;
            player = TongMonView.Active.GetComponent<PlayerController>();
            player.Actions.Combat.Network = link;
        }

        private void LateUpdate()
        {
            if (link == null) return;
            var map = TongMonView.Active;
            if (link.Error != null || (map && Keyboard.current?.f10Key.wasPressedThisFrame == true))
            {
                ModeMenu.Notice = link.Error ?? "Đã đăng xuất.";
                Close();
                PeakTraining.Arrive();
                Destroy(gameObject);
                SceneManager.LoadScene("ChonCheDo");
                return;
            }
            if (Time.unscaledTime >= nextSave)
            {
                SaveGame.Save();
                nextSave = Time.unscaledTime + 20;
            }
            if (!map)
            {
                link.Local = null;
                return;
            }
            if (!local)
            {
                local = map.Hero.GetComponent<SpriteRenderer>();
                animationFrames = local.GetComponent<PlayerSpriteAnimation>();
                animationFrames.CollectFrames(frames);
                scale = new Vector3(map.Hero.localScale.x, map.Hero.localScale.x, 1);
            }

            if (Time.unscaledTime >= nextPose && local.sprite)
            {
                var feet = player.transform.position;
                var gear = map.Gear;
                if (!link.Welcome.extended && gear.weapon == 37) gear.weapon = 0;
                link.Local = new OnlineLink.Pose { x = feet.x, y = feet.y, lift = player.Actions.Altitude + player.Actions.Combat.Lift,
                    frame = (animationFrames.NetworkFrame ? animationFrames.NetworkFrame : local.sprite).name,
                    robe = SaveGame.Player.bag.robe, gear = gear, skill = player.Actions.Combat.CaptureSkill() };
                nextPose = Time.unscaledTime + .05f;
            }

            var actors = link.World?.players;
            if (actors == null) return;
            gone.Clear();
            gone.AddRange(others.Keys);
            foreach (var actor in actors)
            {
                var p = actor.pose;
                if (!frames.TryGetValue(p.frame, out var sprite)) continue;
                gone.Remove(actor.name);
                Vector2 pos = new Vector2(p.x, p.y);
                float ground = TongMonView.HeightAt(pos);
                // The server receives the combat height. Restore the visual
                // elevation from the very same frame as the floating seat.
                bool seated = LotusRider.TryAge(p.frame, out float seatTime);
                float visibleLift = p.lift + (seated ? LotusRider.Lift(seatTime) : 0);
                Vector3 target = TongMonView.ToView(pos, ground + visibleLift);
                if (!others.TryGetValue(actor.name, out var remote))
                {
                    var root = new GameObject(actor.name).transform;
                    var image = new GameObject("Nhân vật").AddComponent<SpriteRenderer>();
                    image.transform.SetParent(root, false);
                    image.sortingLayerID = local.sortingLayerID;
                    image.sortingOrder = local.sortingOrder;
                    image.sharedMaterial = costume;
                    TongMonView.Stand(image.transform, target, scale);
                    remote = (image, new HeroActionView(root));
                    others.Add(actor.name, remote);
                }
                var body = remote.body;
                tint.SetFloat("_Lift", visibleLift > 0 ? 1 : 0);
                tint.SetFloat("_Robe", p.robe);
                body.SetPropertyBlock(tint);
                var previous = body.transform.position;
                TongMonView.Stand(body.transform, target, scale);
                if (!seated && (body.transform.position - previous).sqrMagnitude < 9)
                    body.transform.position = Vector3.Lerp(previous, body.transform.position, 1 - Mathf.Exp(-22 * Time.unscaledDeltaTime));
                // Dịch cả kiếm và điểm nắm theo vị trí đã nội suy của nhân vật.
                Vector3 feet = body.transform.position;
                var gesture = remote.effects.DrawRemote(actor, feet, TongMonView.ToView(pos, ground));
                body.sprite = seated || gesture == Gesture.None ? sprite.sprite : CombatArt.Frame(sprite.row,gesture).Sprite;
            }
            foreach (string id in gone)
            {
                others[id].effects.Dispose();
                Destroy(others[id].body.transform.parent.gameObject);
                others.Remove(id);
            }
        }

        private void OnGUI()
        {
            if (link == null || !TongMonView.Active) return;
            label ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 14 };
            GUI.Box(new Rect(Screen.width * .5f - 160, 8, 320, 26),
                $"Online   •   {link.Name}   •   {others.Count + 1} người   •   F10 đăng xuất", label);
            var world = link.World;
            if (world?.players == null) return;
            var mine = world.fight;
            if (mine.arena > 0 || mine.down > 0)
            {
                string zone = mine.arena == 1 ? "Ngoại Môn" : "Nội Môn";
                string title = mine.down > 0 ? "Bại trận" : $"PvP  •  {zone}  •  K / Chuột trái / 1–5";
                DrawHealth(Screen.width * .5f, 36, 430, title, mine);
            }
            foreach (var actor in world.players)
            {
                if (!others.TryGetValue(actor.name, out var remote)) continue;
                var body = remote.body;
                if (!body) continue;
                var point = TongMonView.Active.View.WorldToScreenPoint(body.bounds.center);
                float y = Screen.height - point.y - 29 -
                    body.bounds.extents.y * Screen.height / (2 * TongMonView.Active.View.orthographicSize);
                if (actor.fight.arena > 0)
                    DrawHealth(point.x, y - 6, 260, actor.name, actor.fight);
                else GUI.Box(new Rect(point.x - 85, y, 170, 23), actor.name, label);
            }
        }

        private void DrawHealth(float center, float y, float width, string title, DuelState fight)
        {
            string status = fight.down > 0 ? $"Hồi sinh sau {fight.down}s" :
                fight.protectedSpawn ? "Được bảo hộ" : $"{fight.hp}/{DuelState.MaxHp} HP";
            if (fight.damage > 0 && fight.down == 0) status += $"  −{fight.damage}";
            float x = center - width * .5f;
            GUI.Box(new Rect(x, y, width, 25), $"{title}   •   {status}", label);
            var old = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(x, y + 25, width, 5), Texture2D.whiteTexture);
            GUI.color = fight.protectedSpawn ? Color.cyan : fight.damage > 0 ? Color.yellow : new Color(1, .23f, .16f);
            if (fight.hp > 0)
                GUI.DrawTexture(new Rect(x, y + 25, width * fight.hp / DuelState.MaxHp, 5), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void Close()
        {
            if (link == null) return;
            SceneManager.sceneLoaded -= EnterScene;
            foreach (var actor in others.Values) actor.effects.Dispose();
            others.Clear();
            if (link.Error == null) SaveGame.Save();
            link.Dispose();
            Destroy(costume);
            link = null;
            Application.runInBackground = background;
        }

        private void OnApplicationQuit() => Close();
        private void OnDestroy() => Close();
    }
}

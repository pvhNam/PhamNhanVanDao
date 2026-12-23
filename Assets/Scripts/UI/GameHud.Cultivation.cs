using PhamNhanVanDao.Core;
using PhamNhanVanDao.Interaction;
using PhamNhanVanDao.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PhamNhanVanDao.UI
{
    internal sealed partial class GameHud
    {
        private Cultivation cultivation;
        private Cultivation pausedMeditation;
        private SectMapDisplay sectMap;
        private CultivationScreen cultivationScreen;
        private RectTransform meditationButton, meditationFill;
        private Text meditationAmount;
        private int lastXP = -1, lastCost = -1;

        private void BuildCultivationKey()
        {
            meditationButton = UiKit.Rect("Nhập định", status, Vector2.up, Vector2.zero, new(0, 6), new(344, 40));
            var panel = UiKit.Rounded(meditationButton, 10, UiKit.CardBack, true);
            UiKit.Border(meditationButton, 10, new Color(.92f,.74f,.42f,.65f));
            UiKit.KeyCap(meditationButton, "C", font, new(0,1), new(12,-7), 13, 22);
            UiKit.Label(meditationButton, 47, 1, 112, 32, "Tu luyện", font, 16, UiKit.Gold, bold: true);
            meditationAmount = UiKit.Label(meditationButton, 150, 1, 181, 32, "", font, 15, UiKit.Paper, TextAnchor.MiddleRight, true);
            meditationFill = UiKit.Bar(meditationButton, 13, 32, 318, 4, CultivationScreen.Mint);
            var key = meditationButton.gameObject.AddComponent<Button>();
            key.targetGraphic = panel;
            key.navigation = new Navigation { mode = Navigation.Mode.None };
            key.onClick.AddListener(BeginCultivation);
        }

        internal void BeginCultivation() => OpenCultivation(null);

        private void ChooseTrial(Realm target, bool automatic)
        {
            if (cultivation == null || cultivation.IsPreview || cultivation.Phase != CultivationPhase.Gathering) return;
            PreviewBreakthrough(Cultivation.Preview(target, cultivation.Player.bag.robe, automatic));
        }

        internal bool PreviewBreakthrough(Cultivation replay)
        {
            if (replay?.IsPreview != true || replay.Player == SaveGame.Player) return false;
            if (cultivation == null) OpenCultivation(replay);
            else
            {
                if (!cultivation.IsPreview)
                {
                    if (cultivation.Phase != CultivationPhase.Gathering) return false;
                    SaveCultivation();
                    pausedMeditation = cultivation;
                }
                ShowCultivation(replay);
            }
            return cultivation == replay;
        }

        private void LeaveTrial()
        {
            if (pausedMeditation == null) { EndCultivation(); return; }
            ShowCultivation(pausedMeditation);
            pausedMeditation = null;
        }

        private void OpenCultivation(Cultivation replay)
        {
            if (cultivation != null || !player.enabled || DialogueBox.IsOpen || GuideOpen || !TongMonView.Active) return;
            if (!sectMap) sectMap = FindAnyObjectByType<SectMapDisplay>();
            if (!sectMap || !sectMap.enabled || !sectMap.Minimap.activeInHierarchy) return;
            var actions = player.Actions;
            if (actions == null || actions.Attacking || actions.Combat.Manifesting || actions.OverWall ||
                actions.Jumping || actions.Riding || actions.Landing > 0)
            {
                Announce("Hãy tiếp đất và kết thúc chiêu thức trước khi nhập định.");
                return;
            }
            bool near = false;
            foreach (var ring in TruyenTongTran.All)
                if (ring && Vector2.Distance(player.transform.position, ring.ArrivalPoint) < 2.5f) { near = true; break; }

            cultivationScreen ??= new CultivationScreen(root, font, PressCultivation, LeaveTrial, ChooseTrial);
            var session = replay ?? new Cultivation(SaveGame.Player, near, !string.IsNullOrEmpty(SaveGame.Current.peaks.school));
            if (!session.IsPreview) session.Advanced += GameEvents.RaiseRealmChanged;
            player.enabled = false;
            sectMap.enabled = false;
            sectMap.Minimap.SetActive(false);
            ShowCultivation(session);
        }

        private void ShowCultivation(Cultivation session)
        {
            cultivation = session;
            player.Actions.Meditation = session;
            var appearance = player.GetComponentInChildren<Player.PlayerSpriteAnimation>();
            appearance.Face(Vector2.down);
            cultivationScreen.Open(session, appearance.Portrait, sectMap.MapTexture);
        }

        private void PressCultivation()
        {
            if (cultivation is { IsPreview: true, Finished: true }) LeaveTrial();
            else cultivation?.Press();
        }

        private void EndCultivation()
        {
            if (cultivation == null) return;
            SaveCultivation();
            cultivationScreen.Close();
            cultivation = null;
            pausedMeditation = null;
            if (player && sectMap && sectMap.Minimap)
            {
                sectMap.Minimap.SetActive(true);
                sectMap.enabled = true;
            }
            if (player)
            {
                player.Actions.Meditation = null;
                player.enabled = true;
            }
        }

        private void SaveCultivation()
        {
            if (cultivation?.Dirty != true || cultivation.IsPreview) return;
            SaveGame.Save();
            cultivation.Saved();
        }

        private void OnApplicationPause(bool paused) { if (paused) SaveCultivation(); }
        private void OnApplicationQuit() => SaveCultivation();
        private void OnDisable()
        {
            if (gameObject.scene.isLoaded && player && player.gameObject.activeInHierarchy) EndCultivation();
            else SaveCultivation();
        }

        private void TickCultivation()
        {
            var keys = Keyboard.current;
            if (cultivation == null)
            {
                if (!player.enabled) return;
                var state = SaveGame.Player;
                var path = new CultivationPath(state);
                if (state.FreeXP != lastXP || path.Cost != lastCost)
                {
                    lastXP = state.FreeXP;
                    lastCost = path.Cost;
                    bool ready = lastXP >= lastCost;
                    meditationAmount.text = path.Complete ? "Đã viên mãn" : ready ? "Có thể đột phá" : $"{lastXP} / {lastCost} tu vi";
                    meditationAmount.color = ready ? CultivationScreen.Mint : UiKit.Paper;
                    UiKit.SetFill(meditationFill, ready ? 1f : (float)lastXP / lastCost);
                }
                if (keys?.cKey.wasPressedThisFrame == true) BeginCultivation();
                return;
            }
            if (keys != null && (keys.cKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame))
            {
                LeaveTrial();
                return;
            }
            if (keys?.spaceKey.wasPressedThisFrame == true)
            {
                var before=cultivation;
                PressCultivation();
                if (before!=cultivation) return;
            }
            cultivation.Tick(Time.deltaTime);
            if (cultivation.IsPreview && cultivation.Phase == CultivationPhase.Gathering)
            {
                LeaveTrial();
                return;
            }
            if (cultivation.SaveNow) SaveCultivation();
        }

        // Sau khi camera di chuyển, đồng bộ pháp trận với hình nhân vật, kể cả khi đứng trên bậc thang.
        private void PlaceCultivationEffects()
        {
            if (cultivation == null) return;
            var view = TongMonView.Active;
            if (!view || !view.Hero) return;
            Vector2 feet = view.View.WorldToViewportPoint(view.Hero.position);
            cultivationScreen.Draw(cultivation, feet, TongMonView.CharacterHeight / (2 * view.View.orthographicSize));
        }
    }
}

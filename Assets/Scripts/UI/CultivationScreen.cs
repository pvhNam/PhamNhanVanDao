using PhamNhanVanDao.Core;
using PhamNhanVanDao.SkillTrial;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static PhamNhanVanDao.UI.UiKit;
using static PhamNhanVanDao.UI.GameHud;
using static PhamNhanVanDao.Core.CultivationPhase;

namespace PhamNhanVanDao.UI
{
    /// <summary>Hiển thị trực tiếp trên cảnh tông môn. Cả nút bấm lẫn phím đều đi qua cùng một phiên tu luyện.</summary>
    internal sealed class CultivationScreen
    {
        internal static readonly Color Mint = new Color32(115, 246, 209, 255);
        private static readonly Color Storm = new Color32(197, 183, 255, 255), Coral = new Color32(255, 156, 124, 255);
        private static readonly Color Line = new Color(.99f,.83f,.55f,.4f);
        private const float Span = 716;
        private readonly Font font;
        private readonly RectTransform root, top, ladder, stats, meter, zone, marker, samples;
        private readonly Text example, exitLabel, ladderCaption, skipLabel;
        private readonly Image[] choices = new Image[(int)Realm.ChanTien + 1];
        private Realm chosenRealm = Realm.HoaThan;
        private readonly CultivationEffects effects;
        private readonly Text heading, title, mode, next, count, hint, prompt, vitality, energy, damage, rate, site, subtitle;
        private readonly Image action, charge;
        private readonly Image[] stones = new Image[9];
        private readonly Image[] stars = new Image[(int)Realm.ChanTien + 1];
        private readonly Text[] names = new Text[(int)Realm.ChanTien + 1];
        private readonly AudioSource sound, resonance;
        private readonly AudioClip thunder, bloom, inhale, resound;
        private AudioClip chime;
        private readonly CanvasGroup reading, gauges, signature;
        private readonly Text realmCaption, visionCaption;
        private int cue, seatCue;
        private CultivationPhase lastPhase;
        private int lastStrike, lastXP, lastHp, lastQi, birthStep;
        private bool lastInput, lastGuard, lastFlash, first;

        public CultivationScreen(RectTransform canvas, Font face, UnityAction press, UnityAction close,
            System.Action<Realm,bool> tryRealm)
        {
            font = face;
            root = Covering("Tiên lộ", canvas);
            effects = Covering("Tụ linh và lôi kiếp", root).gameObject.AddComponent<CultivationEffects>();
            effects.raycastTarget = true;
            sound = root.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 0;
            resonance = root.gameObject.AddComponent<AudioSource>();
            resonance.playOnAwake = false;
            resonance.spatialBlend = 0;
            thunder = Resources.Load<AudioClip>(MountainArt.Thunder);
            bloom = Resources.Load<AudioClip>("SkillTrial/Resonance/CP09-2");
            inhale = Resources.Load<AudioClip>("SkillTrial/Resonance/RealmInhale");
            resound = Resources.Load<AudioClip>("SkillTrial/Resonance/RealmResound");
            top = UiKit.Rect("Cảnh giới", root, new(.5f,1), new(.5f,1), new(0,-26), new(780,125));
            reading=top.gameObject.AddComponent<CanvasGroup>();
            heading = Shadowed(Centre(top,0,0,780,27,16,Gold));
            title = Shadowed(Centre(top,0,30,780,60,40,Paper), 2, .95f);
            for (int i=0; i<9; i++)
            {
                var stone = TopLeft("Mạch", top, 0, 105, 11, 11);
                stone.localRotation = Quaternion.Euler(0,0,45);
                stones[i] = Paint(stone, Gold);
                Border(stone,1,Gold,1);
            }
            var leave = UiKit.Rect("Xuất định", root, Vector2.one, Vector2.one, new(-32,-32), new(176,46));
            var exit = Control(leave, close);
            exit.color = CardBack;
            Border(leave,9,Line);
            exitLabel = Centre(leave,0,0,176,46,16,Paper);
            skipLabel=Shadowed(Centre(leave,-28,51,232,29,15,Paper));
            skipLabel.text="Space    Bỏ qua lôi kiếp";
            skipLabel.raycastTarget=false;

            ladder = Side("Thứ bậc", false, 444);
            ladderCaption = Centre(ladder,0,12,230,32,16,Gold);
            Paint(TopLeft("Trục",ladder,36,76,2,342), Line);
            for (int i=0; i<names.Length; i++)
            {
                if (i>0)
                {
                    Realm target=(Realm)i;
                    var row=TopLeft("Chọn " + RealmName(target),ladder,11,58+38*i,208,36);
                    choices[i]=Control(row,()=>SelectRealm(target));
                    Centre(row,174,0,27,36,20,Paper).text="›";
                }
                var icon = TopLeft("Mốc", ladder, 31, 70+38*i, 12, 12);
                icon.localRotation = Quaternion.Euler(0,0,45);
                stars[i] = Paint(icon, Row);
                Border(icon,1,Gold,1);
                names[i] = Label(ladder,60,57+38*i,165,38,RealmName((Realm)i),font,18,Muted);
                names[i].raycastTarget=false;
            }
            samples = UiKit.Rect("Thử cảnh giới",root,new(0,.5f),new(0,1),new(46,-188),new(230,192));
            Rounded(samples,14,new Color32(7,26,32,237));
            Border(samples,14,Line);
            example = Centre(samples,3,9,224,34,16,Gold);
            var watch = TopLeft("Xem đột phá",samples,14,48,202,45);
            Control(watch,()=>tryRealm(chosenRealm,true)).color=Jade;
            Border(watch,9,Mint);
            Centre(watch,0,0,202,45,17,Paper).text="Xem đột phá";
            var play = TopLeft("Tự độ kiếp",samples,14,101,202,43);
            Control(play,()=>tryRealm(chosenRealm,false)).color=Row;
            Border(play,9,Line);
            Centre(play,0,0,202,43,17,Paper).text="Tự độ kiếp";
            Centre(samples,0,151,230,27,14,Muted).text="Thử riêng • Không lưu";
            SelectRealm(chosenRealm);
            stats = Side("Thân thể", true, 286);
            Centre(stats,0,12,230,32,16,Gold).text = "CĂN CƠ";
            vitality = Stat("Khí huyết",54);
            energy = Stat("Linh lực",90);
            damage = Stat("Uy lực",126);
            Paint(TopLeft("Ngăn",stats,21,172,188,1), Line);
            rate = Centre(stats,5,186,220,33,20,Mint);
            site = Centre(stats,5,221,220,48,15,Muted);
            site.fontStyle = FontStyle.Normal;

            var panel = UiKit.Rect("Vận khí", root, new(.5f,0), new(.5f,0), new(0,26), new(788,200));
            gauges=panel.gameObject.AddComponent<CanvasGroup>();
            Rounded(panel,16,new Color32(9,26,32,248),true);
            Border(panel,16,Line);
            mode = Label(panel,36,14,Span,25,"",font,15,Gold,bold:true);
            next = Label(panel,36,39,520,37,"",font,25,Paper,bold:true);
            count = Label(panel,535,32,217,40,"",font,20,Mint,TextAnchor.MiddleRight,true);
            var track = TopLeft("Kinh mạch",panel,36,87,Span,16);
            Rounded(track,6,new Color32(34,56,66,255));
            meter = TopLeft("Dẫn khí",track,0,0,Span,16);
            charge = Rounded(meter,6,Mint);
            zone = TopLeft("Khoảng hộ thể",track,0,0,1,16);
            Rounded(zone,5,new Color32(22,155,122,255));
            Border(zone,5,Mint);
            marker = TopLeft("Nhịp",track,0,-6,5,28);
            Rounded(marker,2,Color.white);
            hint = Label(panel,36,120,467,58,"",font,17,Muted);
            var key = TopLeft("Đột phá / Hộ thể",panel,522,121,230,56);
            action = Control(key,press);
            Border(key,9,new Color(.55f,.91f,.8f,.55f));
            prompt = Centre(key,1,0,228,56,18,Paper);
            subtitle = Shadowed(Centre(panel,0,-59,788,45,23,Mint), 2, 1);
            var caption=UiKit.Rect("Dị tượng",root,new(.5f,0),new(.5f,0),new(0,37),new(700,91));
            signature=caption.gameObject.AddComponent<CanvasGroup>();
            signature.blocksRaycasts=false;
            realmCaption=Shadowed(Centre(caption,0,0,700,31,18,Gold),2,.96f);
            visionCaption=Shadowed(Centre(caption,0,32,700,55,35,Paper),2.5f,.96f);
            for(int s=-1;s<=1;s+=2)
            {
                Paint(TopLeft("Chỉ vàng",caption,350+s*161-41,15,82,2),Line);
                var gem=TopLeft("Ngọc",caption,346+s*112,12,8,8);
                gem.localRotation=Quaternion.Euler(0,0,45);
                Paint(gem,Gold);
            }
            root.gameObject.SetActive(false);
        }

        private Text Centre(Transform parent,float x,float y,float w,float h,int size,Color tint) =>
            Label(parent,x,y,w,h,"",font,size,tint,TextAnchor.MiddleCenter,true);

        private RectTransform Side(string name,bool right,int height)
        {
            Vector2 edge = new(right ? 1 : 0,.5f);
            var panel = UiKit.Rect(name,root,edge,edge,new(right ? -46 : 46,44),new(230,height));
            Rounded(panel,14,new Color32(7,26,32,203));
            Border(panel,14,new Color(.82f,.76f,.51f,.35f));
            Paint(TopLeft("Ngăn",panel,21,49,188,1),Line);
            return panel;
        }

        private Text Stat(string caption,int y)
        {
            Label(stats,21,y,96,36,caption,font,16,Muted);
            return Label(stats,108,y,101,36,"",font,16,Paper,TextAnchor.MiddleRight,true);
        }

        private static Image Control(RectTransform rect,UnityAction callback)
        {
            var image = Rounded(rect,9,Jade,true);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(callback);
            return image;
        }

        private void SelectRealm(Realm target)
        {
            chosenRealm=target;
            example.text=RealmName(target-1)+"  →  "+RealmName(target);
            for (int i=1;i<choices.Length;i++)
                choices[i].color = i==(int)target ? Jade : CardBack;
        }

        public void Open(Cultivation session,Sprite hero,Texture map)
        {
            first = true;
            lastFlash=false;
            sound.Stop();
            resonance.Stop();
            cue=0;
            seatCue=0;
            exitLabel.text = session.IsPreview ? "C    /    Dừng thử" : "C    /    Xuất định";
            effects.SetHero(hero,map);
            site.text = session.NearArray ? "Truyền tống trận  +3/s" : "Gần truyền tống trận  +3/s";
            if (session.HasMaster) site.text += "\nĐã bái sư  +2/s";
            root.SetAsLastSibling();
            root.gameObject.SetActive(true);
        }

        public void Close()
        {
            sound.Stop();
            resonance.Stop();
            effects.ResetPixelEffects();
            root.gameObject.SetActive(false);
        }

        public void Draw(Cultivation c, Vector2 feet, float height)
        {
            effects.Show(c,feet,height);
            StageRevelation(c);
            bool trial = c.Phase == Thunder;
            float p = trial ? c.BoltProgress : c.Phase == Channel ? c.TimeInPhase/Cultivation.ChannelSeconds :
                c.Finished ? c.Phase == Success ? 1 : (float)c.Blocked/Mathf.Max(1,c.Path.Bolts) : c.Fill;
            meter.sizeDelta = new Vector2(Mathf.Max(0,Span*p),16);
            marker.anchoredPosition = new Vector2(Span*p-2,6);
            int hp = Mathf.CeilToInt(c.Player.hp), qi = Mathf.FloorToInt(c.Player.qi);
            if (first || hp != lastHp) vitality.text = $"{hp} / {c.Player.HpLimit:0}";
            if (first || qi != lastQi) energy.text = $"{qi} / {c.Player.QiLimit:0}";
            lastHp = hp;
            lastQi = qi;
            if (first || lastPhase != c.Phase || lastStrike != c.Strikes || lastInput != c.Pressed ||
                lastGuard != c.CanGuard || lastFlash != c.Impact)
            {
                if (trial && c.Impact && !lastFlash && thunder)
                {
                    float force = c.Path.Intensity;
                    sound.pitch = 1.12f - .32f*force - (c.LastWave ? .11f : 0);
                    float volume=.36f+.25f*force+(c.Guarded ? 0 : .13f)+(c.LastWave ? .12f : 0);
                    sound.PlayOneShot(thunder,volume*c.ImpactStrength);
                }
                if (c.Phase == Success && lastPhase != Success && !c.Path.Major && bloom)
                {
                    sound.pitch = 1f;
                    sound.PlayOneShot(bloom,.23f);
                }
                Redraw(c);
                birthStep = -1;
                lastPhase = c.Phase;
                lastStrike = c.Strikes;
                lastInput = c.Pressed;
                lastGuard = c.CanGuard;
                lastFlash = c.Impact;
                lastXP = -1;
                first = false;
            }
            if (c.Birth)
            {
                int step = c.TimeInPhase < Cultivation.CoreAtApex ? 0 : c.TimeInPhase < Cultivation.CoreBreak ? 1 : 2;
                if (birthStep != step)
                {
                    birthStep = step;
                    heading.text = step < 2 ? "THIÊN KIẾP ĐÃ QUA" : "PHÁ ĐAN KẾT ANH";
                    title.text = step < 2 ? RealmName(Realm.KetDan) : RealmText(c.Player.realm,c.Player.stage);
                    next.text = step == 0 ? "Kim Đan rời đan điền" : step == 1 ? "Vỏ đan rạn nứt" : "Nguyên Anh thành hình";
                }
            }
            if (c.Manifesting)
            {
                int step=c.TimeInPhase<Cultivation.SpiritRisen ? 0 : c.TimeInPhase<Cultivation.BodyFormed ? 1 : 2;
                if (step!=birthStep)
                {
                    birthStep=step;
                    heading.text = step<2 ? "NGUYÊN ANH XUẤT KHIẾU" : "PHÁP THÂN HIỂN HÓA";
                    title.text = step<2 ? RealmName(c.Path.From) : RealmText(c.Player.realm,c.Player.stage);
                    next.text = step==0 ? "Nguyên Anh thăng không" : step==1 ? "Ngưng tụ pháp thân" : "Pháp thân đại thành";
                }
            }
            if (c.Phase == Gathering && lastXP != c.Player.FreeXP)
            {
                lastXP = c.Player.FreeXP;
                SetGathering(c);
            }
        }

        private void StageRevelation(Cultivation c)
        {
            // Never hide an input window. The last wave has to be resolved before the cut.
            float wide=c.Finale;
            gauges.alpha=reading.alpha=1-wide;
            gauges.blocksRaycasts=wide<.5f;
            skipLabel.enabled=c.WatchingStorm;
            if (c.WatchingStorm)
            {
                gauges.alpha=reading.alpha=0;
                gauges.blocksRaycasts=false;
                realmCaption.text="NGUYÊN ANH";
                visionCaption.text="Lục Hợp Thiên Kiếp";
                signature.alpha=1-Mathf.SmoothStep(0,1,(c.Elapsed-2.52f)/.84f);
                signature.transform.localScale=Vector3.one;
                return;
            }
            if (!c.Revelation)
            {
                signature.alpha=0;
                cue=0;
                return;
            }
            float age=c.CrestAge;
            if(c.Manifesting) StageSpirit(c.Rite);
            if (cue==0)
            {
                realmCaption.text=RealmName(c.Path.To).ToUpperInvariant();
                visionCaption.text=c.Path.Manifestation;
                chime=c.Manifesting ? null : Resources.Load<AudioClip>("SkillTrial/Resonance/Realm"+c.Path.To);
                cue=1;
            }
            if (cue==1 && age>=-1.16f)
            {
                if (inhale && age<-.12f)
                {
                    resonance.pitch=Mathf.Clamp(1.16f/-age,1,1.4f);
                    resonance.PlayOneShot(inhale,c.Manifesting ? .54f : .09f+.11f*c.Path.Intensity);
                }
                cue=2;
            }
            if (cue==2 && age>=0)
            {
                resonance.Stop();
                resonance.pitch=c.Manifesting ? 1.17f-.34f*c.Path.Intensity : 1;
                if (c.Manifesting)
                {
                    if (resound) resonance.PlayOneShot(resound,.46f+.33f*c.Path.Intensity);
                    if (bloom) sound.PlayOneShot(bloom,.21f);
                }
                else if (chime) resonance.PlayOneShot(chime,.33f+.16f*c.Path.Intensity);
                else if (bloom) resonance.PlayOneShot(bloom,.24f);
                cue=3;
            }
            if (cue==3 && c.Manifesting && age>=1.07f)
            {
                if (thunder) { sound.pitch=.75f; sound.PlayOneShot(thunder,.32f); }
                cue=4;
            }
            if (c.Manifesting) return;
            float appear=Mathf.SmoothStep(0,1,(age-.26f)/.37f);
            signature.alpha=appear*Mathf.SmoothStep(0,1,(wide-.83f)/.17f);
            signature.transform.localScale=Vector3.one*(.96f+.04f*appear);
        }

        private void StageSpirit(SpiritRite r)
        {
            // One cue per event, even if a slow frame steps across the boundary.
            if (cue==0) cue=1;
            if (seatCue==0 && r.Time>=1.42f)
            {
                if (thunder) { sound.pitch=.78f; sound.PlayOneShot(thunder,.48f); }
                seatCue=1;
            }
            if (seatCue==1 && r.Time>=Cultivation.BodyFormed)
            {
                if (bloom) { sound.pitch=.93f; sound.PlayOneShot(bloom,.45f); }
                seatCue=2;
            }
            if (seatCue==2 && r.Time>=8.37f)
            {
                if (thunder) { sound.pitch=.58f; sound.PlayOneShot(thunder,.41f); }
                seatCue=3;
            }
            if (seatCue==3 && r.Time>=11.34f)
            {
                if (resound) { resonance.pitch=1.17f; resonance.PlayOneShot(resound,.44f); }
                seatCue=4;
            }
            while(seatCue>=4 && seatCue<12 && r.Time>=12.52f+(seatCue-4)*.47f)
            {
                sound.pitch=.79f+.088f*(seatCue-4);
                if (bloom) sound.PlayOneShot(bloom,.19f);
                seatCue++;
            }
            if (seatCue==12 && r.Time>=18.92f)
            {
                if (inhale) { resonance.pitch=.66f; resonance.PlayOneShot(inhale,.59f); }
                seatCue++;
            }
            if (seatCue==13 && r.Time>=21.32f)
            {
                if (thunder) { sound.pitch=.61f; sound.PlayOneShot(thunder,.32f); }
                seatCue++;
            }
            if (seatCue==14 && r.Time>=28.14f)
            {
                if (bloom) { sound.pitch=.75f; sound.PlayOneShot(bloom,.58f); }
                seatCue++;
            }
            float alpha;
            if (r.Time<8)
            {
                alpha=r.Window(4.65f,5.22f,7.14f,7.76f);
                realmCaption.text="TÂM CẢNH";
                visionCaption.text="Tinh Hà Phản Chiếu";
            }
            else if (r.Time<21)
            {
                alpha=r.Window(11.78f,12.38f,14.5f,15.25f);
                realmCaption.text="THÁI CỰC";
                visionCaption.text="Bát Tướng Luân Chuyển";
            }
            else
            {
                alpha=r.Window(25.73f,26.47f,27.93f,28.57f);
                realmCaption.text="HÓA THẦN";
                visionCaption.text="Thanh Huyền Tiên Tướng";
            }
            signature.alpha=alpha;
            signature.transform.localScale=Vector3.one*(.95f+.05f*alpha);
        }

        private void Redraw(Cultivation c)
        {
            var s = c.Player;
            var path = c.Path;
            bool trial = c.Phase == Thunder;
            bool won = c.Phase == Success;
            zone.gameObject.SetActive(trial);
            marker.gameObject.SetActive(trial);
            zone.sizeDelta = new Vector2(Span*(1-c.GuardFrom),16);
            zone.anchoredPosition = new Vector2(Span*c.GuardFrom,0);
            bool wide = path.Major && (trial || won || c.Phase == Channel);
            bool choosing = c.Phase == Gathering && !c.IsPreview;
            samples.gameObject.SetActive(choosing);
            ladderCaption.text = choosing ? "CHỌN CẢNH GIỚI" : "TIÊN LỘ";
            for(int i=1;i<choices.Length;i++) choices[i].gameObject.SetActive(choosing);
            top.anchorMin = top.anchorMax = new Vector2(wide ? .164f : .5f,1);
            ladder.gameObject.SetActive(!wide);
            stats.gameObject.SetActive(!wide);
            damage.text = $"+{CultivationPath.AttackBonus(s.Level,s.realm)}%";
            for (int i=0; i<names.Length; i++)
            {
                bool here = i == (int)s.realm;
                names[i].fontStyle = here ? FontStyle.Bold : FontStyle.Normal;
                names[i].color = here ? Mint : i < (int)s.realm ? Gold : Muted;
                stars[i].color = here ? Mint : i < (int)s.realm ? Gold : Ink;
            }
            int n = trial ? path.Bolts : Mathf.Max(1,CultivationPath.Stages(s.realm));
            for (int i=0; i<stones.Length; i++)
            {
                stones[i].gameObject.SetActive(i<n);
                if (i>=n) continue;
                stones[i].rectTransform.anchoredPosition = new Vector2(390 + (i-(n-1)*.5f)*28,-103);
                stones[i].color = trial
                    ? i>=c.Strikes ? Ink : c.BlockedAt(i) ? Mint : Coral
                    : i<Mathf.Max(1,s.stage) ? Mint : Ink;
            }
            subtitle.text = "";
            subtitle.color = Mint;
            heading.text = "THANH HUYỀN TÔNG    /    TU LUYỆN";
            title.text = RealmText(s.realm,s.stage);
            title.color = Paper;
            mode.color = Gold;
            count.color = charge.color = Mint;
            action.color = Jade;
            prompt.color = Paper;
            string goal = RealmText(path.To,path.NextStage);
            if (trial)
            {
                heading.text = "THIÊN KIẾP    /    " + path.TrialName.ToUpperInvariant();
                title.text = goal;
                mode.text = $"{(c.LastWave ? "ĐẠO CUỐI" : "LÔI KIẾP")}    ·    {c.CurrentWave} / {path.Bolts}    ·    TRƯỢT −{path.DamagePercent}% KHÍ HUYẾT";
                if (c.LastWave) mode.color = Coral;
                next.text = c.Impact ? c.Guarded ? "Hộ thể thành công" : "Lôi kiếp xuyên hộ thể" :
                    c.Pressed ? c.Guarded ? "Đã kết ấn" : "Kết ấn quá sớm" :
                    c.CanGuard ? "Hộ thể ngay!" : "Lôi vân đang tụ";
                count.text = $"Đã đỡ  {c.Blocked} / {path.Bolts}";
                charge.color = c.LastWave ? Coral : Storm;
                hint.text = $"Nhấn Space một lần khi vạch trắng vào vùng xanh.\nCần đỡ {path.Required} đạo. Còn {Mathf.CeilToInt(s.hp)} / {s.HpLimit:0} khí huyết.";
                prompt.text = c.Impact || c.Pressed ? "Chờ đạo tiếp theo" : c.CanGuard ? "SPACE    Hộ thể!" : "Chờ vùng xanh";
                if (c.Pressed || c.Impact)
                {
                    subtitle.text = c.Guarded ? "Hộ thể" : !c.Impact ? "Quá sớm" :
                        c.LastDamage > 0 ? $"-{c.LastDamage} khí huyết" : "Khí huyết cạn kiệt";
                    subtitle.color = c.Guarded ? Mint : Coral;
                    action.color = Row;
                    if (c.Impact && c.Strikes == path.Bolts) prompt.text = "Đạo cuối";
                }
                else if (c.CanGuard) { action.color = Mint; prompt.color = Ink; }
                else action.color = Row;
            }
            else if (c.Phase == Channel)
            {
                mode.text = path.Major ? "ĐẠI CẢNH GIỚI" : "TIỂU CẢNH GIỚI";
                next.text = !path.Major ? "Khai thông kinh mạch" : path.To switch
                {
                    Realm.NguyenAnh => "Ôn dưỡng Kim Đan",
                    Realm.HoaThan => "Dẫn linh lực vào Nguyên Anh",
                    _ => path.Manifestation
                };
                if (path.Major) title.text = goal;
                count.text = "Vận khí";
                hint.text = path.Major ? $"Đỡ ít nhất {path.Required} trong {path.Bolts} đạo sét để vượt kiếp." : $"Đang ngưng tụ {path.Cost} tu vi để lên {goal}.";
                prompt.text = path.Major ? "Chuẩn bị hộ thể" : "Đang đột phá";
                charge.color = Gold;
            }
            else if (c.Finished)
            {
                rate.text = won ? "Đã hồi đầy" : "Giữ nguyên tu vi";
                heading.text = won ? path.Major ? "VƯỢT THIÊN KIẾP" : "ĐỘT PHÁ THÀNH CÔNG" : "ĐỘ KIẾP THẤT BẠI";
                title.color = won ? Gold : Coral;
                mode.text = won ? "CĂN CƠ TĂNG TIẾN" : "TÂM MẠCH BẤT ỔN";
                next.text = won ? path.Major ? path.Manifestation : "Tiểu cảnh giới mới" : "Đã giữ lại toàn bộ tu vi";
                hint.text = won ? $"+{path.HpGain} khí huyết     +{path.QiGain} linh lực     +{path.AttackGain}% uy lực\nĐã hồi đầy khí huyết và linh lực." :
                    $"Cần đỡ ít nhất {path.Required} đạo. Bạn có thể thử lại sau khi điều tức.";
                count.text = path.Major ? $"Đã đỡ  {c.Blocked} / {path.Bolts}" : $"{path.Cost} tu vi";
                count.color = charge.color = won ? Gold : Coral;
                prompt.text = "Điều tức";
            }
            if (c.IsPreview)
            {
                mode.text = trial ? "THỬ    ·    " + mode.text : "XEM THỬ    ·    KHÔNG LƯU";
                if (c.Finished)
                {
                    hint.text = won ? "Đã vượt kiếp thử. Cảnh giới của bạn vẫn giữ nguyên." :
                        $"Cần đỡ ít nhất {path.Required} đạo. Bạn có thể chọn lại để thử tiếp.";
                    prompt.text="SPACE    Dừng thử";
                }
            }
        }

        private void SetGathering(Cultivation c)
        {
            var path = c.Path;
            mode.text = path.Complete ? "VIÊN MÃN" : path.Major ? "ĐẠI CẢNH GIỚI    /    THIÊN KIẾP" : "TIỂU CẢNH GIỚI";
            next.text = path.Complete ? "Tiên lộ viên mãn" : RealmText(path.To,path.NextStage);
            count.text = path.Complete ? "Chân Tiên" : $"{c.Player.FreeXP} / {path.Cost} tu vi";
            rate.text = path.Complete ? "Viên mãn" : c.Ready ? "Đủ tu vi" : $"+{c.Rate} tu vi / giây";
            hint.text = path.Complete ? "Tĩnh tâm để hồi khí huyết và linh lực." : path.Major ?
                $"Đỡ {path.Required} trong {path.Bolts} đạo sét. Trượt mất {path.DamagePercent}% khí huyết tối đa.\nThất bại vẫn giữ tu vi." :
                $"Vận khí để tăng thêm {path.HpGain} khí huyết, {path.QiGain} linh lực và {path.AttackGain}% uy lực.";
            prompt.text = path.Complete ? "Đã viên mãn" : c.Ready ? path.Major ? "SPACE    Độ kiếp" : "SPACE    Đột phá" : "Đang tụ khí";
            action.color = c.Ready ? Mint : Row;
            prompt.color = c.Ready ? Ink : Muted;
        }
    }
}

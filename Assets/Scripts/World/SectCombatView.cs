using UnityEngine;
using PhamNhanVanDao.SkillTrial;

namespace PhamNhanVanDao.World
{
    // Dùng chung sprite người rơm, mỗi bia có bóng và phản ứng trúng đòn riêng.
    internal sealed class SectCombatView : System.IDisposable
    {
        private readonly SectCombat.Post[] posts;
        private readonly SpriteRenderer[] bodies, shadows, impacts;
        private readonly Sprite straw;
        private readonly Sprite[][] frames =
        {
            Clip("hit-spark", 44, 42, 46),
            Clip("double-slash", 74, 74, 49),
            Clip("thrust", 110, 42, 44),
            Clip("ScriptureFlash",56,56,62)
        };

        public SectCombatView(Transform owner, SectCombat.Post[] targets)
        {
            posts = targets;
            straw = StrawDummy();
            bodies = new SpriteRenderer[posts.Length];
            shadows = new SpriteRenderer[posts.Length];
            impacts = new SpriteRenderer[posts.Length];
            for (int i = 0; i < posts.Length; i++)
            {
                bodies[i] = Make("Người rơm", owner, straw, 7);
                shadows[i] = Make("Bóng người rơm", owner, AmbienceSprites.SoftDot, 1);
                shadows[i].color = new Color(.09f, .05f, .07f, .64f);
                shadows[i].transform.localScale = new Vector3(1.38f, .45f, 1);
                impacts[i] = Make("Điểm trúng", owner, null, 10);
            }
        }

        private static SpriteRenderer Make(string name, Transform parent, Sprite sprite, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        // Training posts spring back to the same collision point. Only the
        // sprite, hit sparks and its nameplate follow the knockback.
        private static Vector3 BloodSlide(SectCombat.Post post,SkillMotion reaction,float t)
        {
            bool final=post.Move==BloodStorm.LastBeat;
            float u=Mathf.InverseLerp(final?.087f:.015f,final?.68f:.52f,t);
            float push=(1-Mathf.Pow(1-u,3))*(1-Mathf.SmoothStep(0,1,(t-.66f)/.34f));
            return new Vector3(post.Knock.x,post.Knock.y*.5f)*(reaction.Push*push/TrialState.PixelsPerMetre);
        }

        internal static Vector3 PresentedFeet(SectCombat.Post post) =>
            post.Foe ? post.Ground+Vector3.up*post.Foe.Lift :
            (post.Seal.Held ? post.Ground : KnockFeet(post))+Vector3.up*post.AirHeight;

        private static Vector3 KnockFeet(SectCombat.Post post)
        {
            if(post.Source is not (HeavenScroll.Id or ScrollWeapon.Source or CrimsonArts.Prison))
                return post.Ground+Vector3.up*post.LaunchHeight;
            var reaction=SkillMotion.For(post.Source,post.Move);
            float t=post.Age/reaction.Span;
            if(t>=1 || t<0)return post.Ground;
            if(post.Source==CrimsonArts.Prison)
            {
                // Briefly pin the post, launch it from the epicentre, then let
                // the weighted base pull it upright after the landing bounce.
                bool final=post.Move==BloodStorm.LastBeat;
                float u=Mathf.InverseLerp(final?.087f:.015f,final?.68f:.52f,t);
                float arc=4*u*(1-u);
                float hop=Mathf.InverseLerp(.68f,.88f,t);
                if(final) arc+=.61f*hop*(1-hop);
                return post.Ground+BloodSlide(post,reaction,t)+Vector3.up*(reaction.Lift*arc/TrialState.PixelsPerMetre);
            }
            float drive=(1-Mathf.Pow(1-Mathf.Clamp01(t/.46f),3))*
                (1-Mathf.SmoothStep(0,1,(t-.55f)/.45f));
            float air=Mathf.InverseLerp(.032f,.71f,t);
            float bounce=Mathf.InverseLerp(.71f,.94f,t);
            float height=(4*air*(1-air)+.41f*bounce*(1-bounce))*reaction.Lift/TrialState.PixelsPerMetre;
            var along=new Vector3(post.Knock.x,post.Knock.y*.5f,0);
            return post.Ground+along*(reaction.Push*drive/TrialState.PixelsPerMetre)+Vector3.up*height;
        }

        public void Draw(SectCombat combat, SkillRadiance light)
        {
            float pressure=combat.Skill?.id==ThanhQuang.EmperorId ? ThanhQuang.EmperorPressure(combat.Age) : 0;
            for (int i = 0; i < posts.Length; i++)
            {
                var post = posts[i];
                var body = bodies[i];
                var spark = impacts[i];
                // Quái tự vẽ thân và bóng (Enemy.Look), ở đây chỉ vẽ tia trúng đòn.
                shadows[i].enabled = body.enabled = post.Placed && !post.Foe;
                spark.enabled = false;
                if (!post.Placed) continue;
                bool inSeal=combat.Skill?.id==HeavenScroll.Id &&
                    Vector2.Distance(post.Feet,combat.Goal)<=combat.Skill.radius;
                int order=inSeal ? SectSkillView.ScrollOrder : 0;
                body.sortingOrder=7+order;
                shadows[i].sortingOrder=1+order;
                spark.sortingOrder=10+order;
                float pressAtGoal=pressure>0 && post.Hp>0 && (post.Feet-combat.Goal).sqrMagnitude<=1.06f
                    ? pressure*(combat.Aim.x<0?-1:1) : 0;
                if (post.Foe)
                {
                    post.Foe.StageOrder=order;
                    post.Foe.StagePressure=pressAtGoal;
                }

                float age = post.Age;
                SkillMotion reaction=post.Source==null ? default :
                    SkillMotion.For(post.Source,post.Move,post.Source==TrialRelics.Myriad && post.Move!=2);
                float span=reaction.Span>0?reaction.Span:.46f;
                float phase=age/span;
                float hit = phase<1 ? Mathf.Sin(phase*(reaction.Pulses>0?reaction.Pulses*6.28f:12)) * Mathf.Exp(-phase * 3.2f) : 0;
                float side = post.Knock.x < 0 ? -1 : 1;
                float fall = post.Hp == 0 ? Mathf.SmoothStep(0, 1, age / .28f)
                    * Mathf.InverseLerp(post.StandAfter,post.StandAfter-.32f,age) : 0;
                float lean = hit * (reaction.Span>0?reaction.Tilt*1.75f:post.Move == 2 ? 32 : 18) * (1 - fall) + fall * 78;
                float rise=post.LaunchHeight;
                Vector3 slide = new Vector3(post.Knock.x, post.Knock.y * .5f, 0) *
                    (hit * (reaction.Span>0?Mathf.Clamp(reaction.Push*.012f,-.3f,.65f):.14f));
                shadows[i].transform.position = post.Ground + new Vector3(0, .025f, -.14f);
                shadows[i].transform.localScale = new Vector3(1.38f,.45f,1)*Mathf.Max(.53f,1-post.AirHeight*.18f);
                var scale=Vector3.one;
                if(!post.Foe && post.Damage>0 && phase<1 && post.Hp>0)
                {
                    // Heavy slams briefly pin the post. Lightning jolts it in
                    // pulses. Neither changes the target's ground position.
                    if(post.Source is "CP14-1" or "CP49-2" || (post.Source==ThanhQuang.EmperorId && post.Move==0))
                    {
                        float press=1-Mathf.SmoothStep(0,1,phase/.31f);
                        float rebound=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.18f,.64f,phase));
                        float squash=.29f*press-.09f*rebound;
                        scale=new Vector3(1+.57f*squash,1-squash,1);
                        lean+=reaction.Tilt*rebound;
                    }
                    else if(post.Source is "CP23-2" or "CP29-2")
                    {
                        float jolt=Mathf.Sin(phase*10*Mathf.PI)*(1-phase);
                        scale=new Vector3(1-.09f*jolt,1+.14f*jolt,1);
                        lean+=11*jolt;
                    }
                }
                if(post.Source==MountainArt.Id && phase<1)
                {
                    // Brief compression against the ground before the post springs back.
                    float crush=1-Mathf.SmoothStep(0,1,age/.18f);
                    scale=new Vector3(1+.18f*crush,1-.38f*crush,1);
                    rise*=1-crush;
                }
                bool scripture=post.Source is HeavenScroll.Id or ScrollWeapon.Source;
                if(post.Source==CrimsonArts.Prison && phase<1)
                {
                    bool final=post.Move==BloodStorm.LastBeat;
                    slide=KnockFeet(post)-post.Ground;
                    rise=0;
                    float press=1-Mathf.SmoothStep(0,1,phase/(final?.115f:.10f));
                    float ground=final ? Mathf.Max(0,1-Mathf.Abs(phase-.68f)*12f) : 0;
                    float squash=.32f*press+.21f*ground;
                    scale=new Vector3(1+.47f*squash,1-squash,1);
                    float bend=Mathf.SmoothStep(0,1,phase/.21f)*(1-Mathf.SmoothStep(0,1,(phase-.46f)/.36f));
                    lean=(bend*reaction.Tilt-15*ground-11*press)*(1-fall)+78*fall;
                    shadows[i].transform.position+=BloodSlide(post,reaction,phase);
                }
                if(scripture && phase<1)
                {
                    Vector3 offset=KnockFeet(post)-post.Ground;
                    slide=offset;
                    rise=0;
                    float bend=Mathf.SmoothStep(0,1,phase/.14f)*(1-Mathf.SmoothStep(0,1,(phase-.23f)/.48f));
                    float recoil=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.54f,1,phase));
                    lean=reaction.Tilt*(bend-.38f*recoil)*(1-fall)+78*fall;
                    float squash=reaction.Lift>0 ? Mathf.Max(0,1-Mathf.Abs(phase-.71f)*10) : bend;
                    scale=new Vector3(1+.105f*squash,1-.18f*squash,1);
                }
                if(pressAtGoal!=0)
                {
                    float amount=Mathf.Abs(pressAtGoal);
                    scale=new Vector3(1+.059f*amount,1-.115f*amount,1);
                    lean+=side*pressAtGoal*12;
                }
                if(post.Seal.Held) { slide=Vector3.zero; rise=0; }
                rise+=post.AirHeight;
                if(post.Foe) { slide=Vector3.zero; rise=post.Foe.Lift; }
                TongMonView.Stand(body.transform, post.Ground + slide + Vector3.up * rise, scale);
                body.transform.rotation *= Quaternion.Euler(0, 0, -side * lean);
                Color baseColor=post.SlowUntil>Time.time ? new Color(.53f,.9f,1) :
                    post.WeakenUntil>Time.time ? new Color(.8f,.61f,1) : Color.white;
                var flash=scripture ? new Color(.32f,1,.94f) : new Color(1,.41f,.24f);
                body.color = Color.Lerp(flash, baseColor, age / .14f);
                if(pressAtGoal!=0)body.color=Color.Lerp(body.color,flash,.48f*Mathf.Abs(pressAtGoal));

                float frame = age / (post.Move == 2 ? .4f : .32f);
                if (frame >= 1 || post.Damage<=0) continue;
                light.Shade(spark);
                spark.enabled = true;
                int effect=scripture ? 3 : post.Source!=null ? 0 : post.Move;
                spark.transform.localScale=Vector3.one*(post.Source==HeavenScroll.Id?1.12f+.29f*post.Move:1);
                spark.sprite = frames[effect][Mathf.FloorToInt(frame * 16)];
                Vector2 forward = new Vector2(post.Knock.x, post.Knock.y * .5f);
                float angle = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
                spark.transform.SetPositionAndRotation(post.Ground + new Vector3(0, .68f + rise, -.86f) + slide,
                    Quaternion.Euler(0, 0, angle));
            }
        }

        // Đọc các khung PixelFX lần lượt từ góc trên trái, tâm xoay ngay điểm trúng.
        private static Sprite[] Clip(string name, float x, float y, float ppu)
        {
            var sheet = Resources.Load<Texture2D>("SkillTrial/PixelFX/" + name);
            int w = sheet.width / 4, h = sheet.height / 4;
            var pivot = new Vector2(x / w, 1 - y / h);
            var sprites = new Sprite[16];
            for (int i = 0; i < sprites.Length; i++)
                sprites[i] = Sprite.Create(sheet, new Rect(i % 4 * w, (3 - i / 4) * h, w, h),
                    pivot, ppu, 0, SpriteMeshType.FullRect);
            return sprites;
        }

        private static Sprite StrawDummy()
        {
            string[] rows =
            {
                "           ## #",
                "         ##yy#y##",
                "        #ywygygyb#",
                "        #gygybygb#",
                "       ##rrrrrrrd###",
                "     ##rdrrryrrrd#dr#",
                "    #rd##dddddddd# ##",
                "   #rd# #ygbgbygb#",
                "   ##   #gygygybb#",
                "         #bbgbbb#",
                "  ###   ##ddddddd##   ###",
                " #gyg###bgyyyyyyygb###gyg#",
                "#gybyggbyyyrrrrryyybggbyyg#",
                "#bybybggyyrrwwwrryyggbybyb#",
                "#bbgbbbgyyrwrrrwryygbbbgbb#",
                " ##### #gyrwryrwrbg# #####",
                "       #gyrwrrrwrbg#",
                "       #bgrrwwwrrgb#",
                "        #bgrrrrrgb#",
                "        #bbggggbbb#",
                "        #gyyyyyyyg#",
                "        #bggggggbb#",
                "         #bbbbbbb#",
                "          ##ggb##",
                "           #ygb#",
                "           #ggb#",
                "           #bgb#",
                "        ####bgb####",
                "       #gyyyggggggb#",
                "      #gg#########bb#",
                "      ###         ###"
            };
            Color32 Pixel(char c) => c switch
            {
                '#' => new Color32(47, 28, 31, 255), 'b' => new Color32(115, 61, 41, 255),
                'g' => new Color32(181, 112, 50, 255), 'y' => new Color32(246, 185, 83, 255),
                'w' => new Color32(255, 240, 189, 255), 'r' => new Color32(205, 49, 42, 255),
                'd' => new Color32(128, 27, 36, 255), _ => default
            };
            const int w = 27;
            int h = rows.Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    pixels[(h - y - 1) * w + x] = Pixel(rows[y][x]);
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, 0),
                h / TongMonView.CharacterHeight, 0, SpriteMeshType.FullRect);
        }

        public void Dispose()
        {
            foreach (var clip in frames)
                foreach (var sprite in clip) Object.Destroy(sprite);
            Object.Destroy(straw.texture);
            Object.Destroy(straw);
        }
    }
}

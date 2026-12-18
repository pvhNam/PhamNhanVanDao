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
            Clip("thrust", 110, 42, 44)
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

        public void Draw()
        {
            for (int i = 0; i < posts.Length; i++)
            {
                var post = posts[i];
                var body = bodies[i];
                var spark = impacts[i];
                shadows[i].enabled = body.enabled = post.Placed;
                spark.enabled = false;
                if (!post.Placed) continue;

                float age = post.Age;
                SkillMotion reaction=post.Source==null ? default :
                    SkillMotion.For(post.Source,post.Move,post.Source==TrialRelics.Myriad && post.Move!=2);
                float span=reaction.Span>0?reaction.Span:.46f;
                float phase=age/span;
                float hit = phase<1 ? Mathf.Sin(phase*(reaction.Pulses>0?reaction.Pulses*6.28f:12)) * Mathf.Exp(-phase * 3.2f) : 0;
                float side = post.Knock.x < 0 ? -1 : 1;
                float fall = post.Hp == 0 ? Mathf.SmoothStep(0, 1, age / .28f) * Mathf.InverseLerp(2, 1.68f, age) : 0;
                float lean = hit * (reaction.Span>0?reaction.Tilt*1.75f:post.Move == 2 ? 32 : 18) * (1 - fall) + fall * 78;
                float rise = reaction.Span>0 ? Mathf.Max(0,reaction.Lift)*.011f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(phase)) :
                    post.Move == 1 && age < .26f ? .18f * Mathf.Sin(age * Mathf.PI / .26f) : 0;
                Vector3 slide = new Vector3(post.Knock.x, post.Knock.y * .5f, 0) *
                    (hit * (reaction.Span>0?Mathf.Clamp(reaction.Push*.012f,-.3f,.65f):.14f));
                shadows[i].transform.position = post.Ground + new Vector3(0, .025f, -.14f);
                var scale=Vector3.one;
                if(post.Source==MountainArt.Id && phase<1)
                {
                    // Brief compression against the ground before the post springs back.
                    float crush=1-Mathf.SmoothStep(0,1,age/.18f);
                    scale=new Vector3(1+.18f*crush,1-.38f*crush,1);
                    rise*=1-crush;
                }
                TongMonView.Stand(body.transform, post.Ground + slide + Vector3.up * rise, scale);
                body.transform.rotation *= Quaternion.Euler(0, 0, -side * lean);
                Color baseColor=post.SlowUntil>Time.time ? new Color(.53f,.9f,1) :
                    post.WeakenUntil>Time.time ? new Color(.8f,.61f,1) : Color.white;
                body.color = Color.Lerp(new Color(1, .41f, .24f), baseColor, age / .14f);

                float frame = age / (post.Move == 2 ? .4f : .32f);
                if (frame >= 1 || post.Damage<=0) continue;
                spark.enabled = true;
                spark.sprite = frames[post.Source!=null?0:post.Move][Mathf.FloorToInt(frame * 16)];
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

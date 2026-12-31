using PhamNhanVanDao.World;
using UnityEngine;

namespace PhamNhanVanDao.Enemies
{
    /// <summary>
    /// Phần hình của quái: chọn khung theo việc đang làm và hướng quay, dựng hình đứng vào cảnh như nhân vật, bóng nằm
    /// theo thân, vòng đỏ báo chỗ sắp cắn hay sắp trúng nọc, chớp đỏ khi trúng đòn, mờ dần lúc biến mất và hiện lại.
    /// </summary>
    internal sealed partial class Enemy
    {
        private static readonly Color ShadeTint = new(0.62f, 0.66f, 0.78f);
        private static readonly Color HurtTint = new(1f, 0.42f, 0.36f);
        private static readonly Color ShadowColor = new(0.045f, 0.063f, 0.10f, 0.55f);
        private static readonly Color WarnColor = new(1f, 0.16f, 0.09f);

        private EnemySheet sheet;
        private SpriteRenderer body, shadow, warnRing, warnFill;
        private DayNightCycle sky;
        private Vector3 headAnchor;
        private int order, facing;
        private float height, stride, flashUntil, fadeFrom, sunlight = 1f, sunNow = 1f, nextSun, top = 1f, realSun;
        private bool placed;
        // Signed visual recoil of the breath and small swords. Keep AI, collider and HP untouched.
        internal float StagePressure;

        /// <summary>Điểm trong cảnh ngay trên đầu, để đặt thanh máu và số sát thương.</summary>
        internal Vector3 HeadAnchor => headAnchor;

        private void BuildLook(Material lit, Material glow, int heroOrder)
        {
            sheet = EnemySheet.For(kind);
            order = heroOrder;
            sky = FindAnyObjectByType<DayNightCycle>();
            body = NewSprite("Hình", null, lit);
            shadow = NewSprite("Bóng", AmbienceSprites.SoftDot, lit);
            warnFill = NewSprite("Vòng báo • nền", AmbienceSprites.SoftDot, glow);
            warnRing = NewSprite("Vòng báo • viền", AmbienceSprites.Ripple, glow);
            warnFill.enabled = warnRing.enabled = false;
            // đứng sau bờ dốc, gốc cây: phần thân bị che hiện thành bóng mờ như nhân vật
            HinhXuyen.Attach(body);
            WorldSun.Cast(body);
        }

        private SpriteRenderer NewSprite(string label, Sprite sprite, Material material)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var image = go.AddComponent<SpriteRenderer>();
            image.sprite = sprite;
            image.sortingOrder = order;
            if (material != null)
                image.sharedMaterial = material;
            return image;
        }

        private void Flash() => flashUntil = Time.time + 0.16f;

        private void FadeIn()
        {
            fadeFrom = Time.time;
            placed = false;
        }

        private void LateUpdate()
        {
            if (TongMonView.Active == null)
                return;
            bool shown = mood != Mood.Gone && !Burrowed;
            body.enabled = shown && !Hidden;
            shadow.enabled = shown;
            Warn();
            DrawVenom();
            DrawRoots();
            DrawDust();
            DrawSpores();
            DrawWave();
            if (!shown)
                return;

            var cell = Pick();
            if (cell.Sprite == null)
                return;
            body.sprite = cell.Sprite;
            float ground = TongMonView.HeightAt(feet);
            height = placed && Mathf.Abs(ground - height) < 1.5f ? Mathf.MoveTowards(height, ground, 8f * Time.deltaTime) : ground;
            placed = true;
            transform.position = feet;

            float hop = kind.Flies ? Altitude() : mood == Mood.Leap && !kind.Steady ? 0.32f * Mathf.Sin(Mathf.Clamp01(Age / LeapSeconds) * Mathf.PI) : 0f;
            Vector3 at = TongMonView.ToView(feet, height + hop + aloft) + new Vector3(0f, Lift, 0f);
            float press=mood==Mood.Dead ? 0f : StagePressure;
            float amount=Mathf.Abs(press)*(kind.Steady ? .32f : 1f);
            TongMonView.Stand(body.transform, at, new Vector3(1+.05f*amount,1-.105f*amount,1));
            if(press!=0 && !kind.Steady)
                body.transform.rotation*=Quaternion.Euler(0,0,-9f*press);
            if (hop + aloft < 0.25f)
                WorldSun.Tread(TongMonView.ToView(feet, height), 0.45f + 0.42f * kind.shadow.x);
            // Thân dài quay về phía camera thì chân gần camera nằm thấp hơn tâm hình. Kéo cả hình lại gần camera vừa đủ
            // để mặt đất phía trước không cắt mất chân (hình nghiêng 30°, mặt đất dốc 60° theo hướng nhìn).
            body.transform.position += new Vector3(0f, 0f, -2.31f * cell.Below);
            top = Mathf.Lerp(top, cell.Above, 1f - Mathf.Exp(-10f * Time.deltaTime));
            headAnchor = at + new Vector3(0f, top + 0.08f, 0f);

            // Gần nhân vật thì xếp trước sau theo chỗ đứng, vì độ sâu của hình đã bị kéo lệch
            int layer = order;
            if (pack.Hero != null)
            {
                Vector2 d = feet - (Vector2)pack.Hero.transform.position;
                if (d.sqrMagnitude < 16f)
                    layer += d.y < 0f ? 3 : -1;
            }
            body.sortingOrder = layer + StageOrder;
            shadow.sortingOrder = order - 2 + StageOrder;

            float angle = Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg;
            shadow.transform.SetPositionAndRotation(TongMonView.ToView(feet, height + 0.03f) + new Vector3(0f, 0f, -0.05f),
                TongMonView.GroundRotation * Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, 0f, angle));
            float small = 1f - 0.4f * High;
            shadow.transform.localScale = new Vector3(kind.shadow.x * small, kind.shadow.y * small, 1f);
            Tint();
            DrawSilk(at);
        }

        /// <summary>Đang ở trên sợi tơ cao chừng nào: 0 là dưới đất, 1 là chỗ nấp.</summary>
        private float High => kind.Ambushes ? Mathf.Clamp01(aloft / kind.perch) : 0f;

        /// <summary>Khung hình của lúc này.</summary>
        private EnemySheet.Cell Pick()
        {
            // đổi hướng hình khi đã quay quá nửa ô thêm 7°, để khỏi nhấp nháy giữa hai hướng
            float turn = EnemySheet.FacingOf(heading);
            if (Mathf.Abs(Mathf.DeltaAngle(turn, facing * 45f)) > 29.5f)
                facing = Mathf.RoundToInt(turn / 45f) % EnemySheet.Facings;

            body.flipX = false;
            if (DisguiseFrame() is { } still)
                return still;
            if (HangFrame() is { } hang)
                return sheet.Get(EnemySheet.Hang, facing, hang);
            if (FlightFrame() is { } flying)
                return flying;
            if (MeekFrame() is { } meek)
                return meek;
            if (ThreatFrame() is { } coiled)
                return coiled;
            if (ShellFrame() is { } shelled)
                return shelled;
            switch (mood)
            {
                // phun: 0–2 thu mình, 3 phun, 4–5 thu về
                case Mood.Spit:
                    return sheet.Get(EnemySheet.Spit, facing, Mathf.Min(2, (int)(Age / kind.spitWindup * 4f)));
                case Mood.Spat:
                    return sheet.Get(EnemySheet.Spit, facing, 3 + Mathf.Min(2, (int)(Age / SpatSeconds * 3f)));
                // cắn: 0–2 thu mình, 3–4 lao, 5 khép hàm, 6–7 giằng, 8–9 thu về
                case Mood.Windup:
                    return sheet.Get(EnemySheet.Bite, facing, Mathf.Min(2, (int)(Age / kind.windup * 4f)));
                case Mood.Leap:
                    return sheet.Get(EnemySheet.Bite, facing, Age < LeapSeconds * 0.5f ? 3 : 4);
                case Mood.Recover:
                    int rest = Mathf.Max(1, sheet.Count(EnemySheet.Bite) - 5);
                    return sheet.Get(EnemySheet.Bite, facing, 5 + Mathf.Min(rest - 1, (int)(Age / kind.recover * rest)));
                // gọi rễ: 0–2 vươn tay, 3 cắm xuống đất, 4 ghì ở đó
                case Mood.Delve:
                    return sheet.Get(EnemySheet.Spit, facing, Mathf.Min(2, (int)(Age / kind.rootWindup * 3f)));
                case Mood.Rooted:
                    return sheet.Get(EnemySheet.Spit, facing, Age < 0.16f ? 3 : 4);
                // bị khoá lâu hơn dáng trúng đòn thì đứng thở tại chỗ, đang bị nhấc lên thì giữ dáng co người
                case Mood.Hurt when Lift > 0.1f:
                    return sheet.Get(EnemySheet.Hurt, facing, 1);
                case Mood.Hurt when Age < HurtSeconds + 0.1f:
                    return sheet.Get(EnemySheet.Hurt, facing, Mathf.Min(2, (int)(Age / HurtSeconds * 3f)));
                case Mood.Dead:
                    // quay sang đông thì ngã phơi bụng về camera, trông như đang nhảy: dùng hình phía tây lật lại, thấy lưng
                    body.flipX = facing is 1 or 2 or 3;
                    int last = sheet.Count(EnemySheet.Die) - 1;
                    return sheet.Get(EnemySheet.Die, body.flipX ? EnemySheet.Facings - facing : facing,
                        Mathf.Min(last, (int)(Age / FallSeconds * (last + 1))));
            }
            if (speed < 0.15f)
            {
                int n = Mathf.Max(1, sheet.Count(EnemySheet.Idle));
                // mỗi con thở lệch nhịp nhau
                float beat = Time.time * 5f + (id.GetHashCode() & 0xff) * 0.37f;
                return sheet.Get(EnemySheet.Idle, facing, (int)Mathf.Repeat(beat, n));
            }
            // loài hiền nhảy cóc từng nhịp nên không đoán theo tốc độ được: chỉ lúc bỏ chạy mới phi
            bool run = (kind.Timid ? mood == Mood.Flee : speed > (kind.walkSpeed + kind.runSpeed) * 0.33f) && sheet.Count(EnemySheet.Run) > 0;
            stride = Mathf.Repeat(stride + speed * Time.deltaTime / (run ? kind.runStride : kind.walkStride), 1f);
            string clip = run ? EnemySheet.Run : EnemySheet.Walk;
            return sheet.Get(clip, facing, (int)(stride * Mathf.Max(1, sheet.Count(clip))));
        }

        private void Tint()
        {
            if (Time.time >= nextSun)
            {
                nextSun = Time.time + 0.1f;
                sunlight = Mathf.InverseLerp(0.25f, 0.85f, TongMonView.SunAt(feet));
            }
            sunNow = Mathf.MoveTowards(sunNow, sunlight, 2.5f * Time.deltaTime);
            float night = sky != null ? sky.Darkness : 0f;
            realSun = WorldSun.WeightAt(TongMonView.ToView(feet, height));
            Color tint = ShadeInk();
            if (Time.time < flashUntil)
                tint = Color.Lerp(tint, HurtTint, 0.85f);
            else if (StagePressure!=0 && mood!=Mood.Dead)
                tint = Color.Lerp(tint, HurtTint, .45f*Mathf.Abs(StagePressure));
            float alpha = Mathf.Clamp01((Time.time - fadeFrom) / 0.7f);
            if (mood == Mood.Dead)
                alpha *= 1f - Mathf.Clamp01((Age - FallSeconds - LieSeconds) / FadeSeconds);
            else if (mood == Mood.Hide)
                alpha *= 1f - Mathf.Clamp01(Age / BurrowSeconds);
            // lên gần chỗ nấp thì khuất dần vào tán lá
            tint.a = alpha * (1f - Mathf.InverseLerp(0.8f, 1f, High)) * Veil();
            body.color = tint;
            Color dark = ShadowColor;
            dark.a *= alpha * Mathf.Lerp(0.45f, 1f, sunNow) * Mathf.Lerp(1f, 0.5f, night) * (1f - 0.45f * High) * (1f - realSun);
            shadow.color = dark;
        }

        /// <summary>Màu của hình trong bóng râm lúc này; chỗ có nắng và bóng thật (<see cref="WorldSun"/>) thì để trắng.</summary>
        private Color ShadeInk() => Color.Lerp(ShadeTint, Color.white,
            Mathf.Lerp(Mathf.Lerp(sunNow, 1f, sky != null ? sky.Darkness : 0f), 1f, realSun));

        /// <summary>
        /// Vòng đỏ dưới đất ở chỗ sắp cắn: viền đứng yên, nền đỏ loang từ giữa ra, đầy viền là cắn. Phun nọc thì đầy viền là
        /// phun, vòng còn đó tới lúc nọc rơi xuống.
        /// </summary>
        private void Warn()
        {
            if (WarnShell())
                return;
            bool bite = mood is Mood.Windup or Mood.Leap, on = bite || venomFlying || mood == Mood.Spit;
            warnRing.enabled = warnFill.enabled = on;
            if (!on)
                return;
            float t = mood == Mood.Windup ? Mathf.Clamp01(Age / kind.windup) : mood == Mood.Spit ? Mathf.Clamp01(Age / kind.spitWindup) : 1f;
            DrawRing(warnRing, warnFill, bite || mood == Mood.Spit ? goal : venomTo, bite ? kind.biteRadius : kind.spitRadius, t);
        }

        /// <summary>Đặt một vòng báo bán kính <paramref name="radius"/> mét xuống đất, <paramref name="t"/> từ 0 tới 1 là lúc đòn tới.</summary>
        private void DrawRing(SpriteRenderer ring, SpriteRenderer fill, Vector2 centre, float radius, float t)
        {
            // kéo về phía camera để mặt đất gồ ghề không nuốt mất một phần vòng; vẫn vẽ dưới chân mọi người
            Vector3 at = TongMonView.ToView(centre, TongMonView.HeightAt(centre) + 0.04f) + new Vector3(0f, 0f, -0.6f);
            Quaternion flat = TongMonView.GroundRotation * Quaternion.Euler(90f, 0f, 0f);
            float across = radius * 2f / 0.95f;         // mép ngoài của hình vòng nằm ở 0,95 nửa cạnh
            // cỏ rạp xuống trong vòng, không che mất chỗ sắp bị đánh
            WorldSun.Flatten(TongMonView.GroundPoint(centre), radius);
            ring.transform.SetPositionAndRotation(at, flat);
            fill.transform.SetPositionAndRotation(at, flat);
            ring.transform.localScale = new Vector3(across, across, 1f);
            // hình chấm mờ dần ra mép nên phóng to hơn viền một chút
            float spread = across * Mathf.Lerp(0.25f, 1.25f, t);
            fill.transform.localScale = new Vector3(spread, spread, 1f);
            ring.sortingOrder = fill.sortingOrder = order - 3;
            Color ink = WarnColor;
            ink.a = Mathf.Lerp(0.55f, 1f, t);
            ring.color = ink;
            ink.a = Mathf.Lerp(0.3f, 0.75f, t);
            fill.color = ink;
        }
    }
}

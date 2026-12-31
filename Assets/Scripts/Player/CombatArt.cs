using PhamNhanVanDao.SkillTrial;
using PhamNhanVanDao.World;
using UnityEngine;
using static PhamNhanVanDao.Player.Gesture;
using Row = PhamNhanVanDao.Player.PlayerSpriteAnimation.Row;

namespace PhamNhanVanDao.Player
{
    internal enum Gesture
    {
        Draw, High, Cut, Thrust, Seal, Spread, Invoke, Push, Guard, Ground, Rise, Follow,
        None
    }

    internal static class CombatArt
    {
        private static readonly Sprite[,] sprites = new Sprite[8,(int)None];
        private static readonly Vector4[,] hands =
        {
            { new(33,69,90,57), new(40,111,87,59), new(43,67,100,56), new(71,57,105,69), new(62,66,70,66), new(25,69,103,69), new(31,102,97,102), new(50,70,85,70), new(62,68,80,57), new(61,26,97,61), new(49,110,88,66), new(82,39,102,86) },
            { new(87,64,42,59), new(86,117,38,60), new(100,80,33,59), new(109,78,44,54), new(83,73,46,73), new(102,78,24,78), new(93,115,35,115), new(89,99,40,99), new(88,58,85,83), new(93,28,34,62), new(89,121,47,69), new(99,51,31,64) },
            { new(43,69,91,62), new(67,110,97,60), new(101,69,44,64), new(118,64,42,62), new(87,73,91,73), new(50,65,97,75), new(65,100,96,110), new(90,69,100,78), new(66,55,87,69), new(76,26,97,45), new(95,112,89,71), new(100,41,38,64) },
            { new(52,65,89,64), new(89,115,92,61), new(106,74,37,65), new(120,72,45,60), new(91,83,88,83), new(99,77,27,73), new(98,114,34,114), new(87,92,104,89), new(78,59,90,82), new(90,27,31,62), new(94,120,58,78), new(101,49,30,68) },
            { new(34,71,94,59), new(54,109,94,62), new(71,67,100,62), new(113,59,53,61), new(78,67,84,67), new(29,66,98,74), new(44,102,98,106), new(72,71,97,75), new(59,56,78,69), new(69,26,102,62), new(63,109,92,69), new(91,41,102,89) },
        };

        internal static PlayerSpriteAnimation.BodyFrame Frame(Row direction, Gesture pose)
        {
            ref var sprite = ref sprites[(int)direction,(int)pose];
            if (!sprite)
            {
                var texture = Resources.Load<Texture2D>("SkillTrial/CombatHero");
                var rect = new Rect((int)pose*168,(7-(int)direction)*144,168,144);
                sprite = Sprite.Create(texture,rect,new Vector2(64f/168,20f/144),112,0,SpriteMeshType.FullRect);
                sprite.name = $"{direction}_{pose}";
            }
            Vector4 grip = Grip(direction,pose);
            return new PlayerSpriteAnimation.BodyFrame(sprite,new Vector2(grip.x,grip.y),new Vector2(grip.z,grip.w));
        }

        internal static Vector4 Grip(Row direction, Gesture pose)
        {
            int view = direction < Row.Left ? (int)direction : (int)direction/2+1;
            var grip = hands[view,(int)pose];
            if (direction is Row.Left or Row.UpLeft or Row.DownLeft)
            {
                grip.x = 128-grip.x;
                grip.z = 128-grip.z;
            }
            return grip;
        }

        internal static bool UsesWeapon(TrialSkill skill) => skill.IsWeapon || skill.Crimson || skill.id == "CP15-1";

        internal static Gesture Myriad(float age)
        {
            if (age < 1.47f) return Cast(TrialRelics.Myriad,age*8/1.47f);
            float first = TrialRelics.Launch(TrialRelics.Opening);
            if (age < first) return Push;
            if (age < TrialRelics.Launch(TrialRelics.SilverCount))
            {
                float phase = Mathf.Repeat((age-first)*5/5.38f,1);
                return phase < .27f ? Push : phase < .5f ? Spread : phase < .78f ? Seal : Invoke;
            }
            if (age < TrialRelics.Launch(TrialRelics.Last)) return age < 8.4f ? Seal : Invoke;
            if (age < TrialRelics.Finish) return Push;
            return Cast(TrialRelics.Myriad,Mathf.Lerp(10,15,(age-TrialRelics.Finish)/.68f));
        }

        internal static Gesture Summon(float age) =>
            age < .28f ? Seal : age < .76f ? Spread : age < 1.2f ? Invoke : age < 1.5f ? Guard : None;

        internal static Gesture Swing(HandStyle style, int move, float t)
        {
            if (style is not (HandStyle.Sword or HandStyle.Saber or HandStyle.Twin or HandStyle.Heavy) ||
                t <= 0 || t >= .91f) return None;
            if (style == HandStyle.Twin)
                return t < .18f ? Draw : t < .38f ? Cut : t < .49f ? Follow : t < .68f ? Thrust : Guard;
            if (t < .09f || t >= .78f) return Guard;
            if (move == 1)
                return t < .24f ? Ground : t < .34f ? Follow : t < .49f ? Cut : t < .64f ? Rise : High;
            if (move == 2 && style == HandStyle.Sword)
                return t < .26f ? Draw : t < .35f ? Cut : t < .59f ? Thrust : t < .69f ? Cut : Draw;
            if (style == HandStyle.Heavy || move == 2)
                return t < .22f ? Draw : t < .36f ? High : t < .48f ? Cut : t < .66f ? Ground : Follow;
            return t < .19f ? Draw : t < .32f ? High : t < .50f ? Cut : t < .65f ? Follow : Ground;
        }

        internal static Gesture Cast(SectCombat combat)
        {
            if (!combat.Casting) return combat.Manifesting ? Summon(combat.Mountain.Age) : None;
            if (combat.Myriad) return Myriad(combat.Age);
            float t = combat.Age-combat.Release;
            if (combat.Skill.mode == "Combo" && t >= -.04f && t < .54f)
                return t < .09f ? Cut : t < .17f ? Follow : t < .29f ? Rise : t < .39f ? Draw : Thrust;
            if (combat.PairGap > 0 && t >= 0 && t < combat.PairGap+.08f)
                return t < combat.PairGap*.5f ? Cut : Thrust;
            return Cast(combat.Skill.id,combat.Frame);
        }

        internal static Gesture Cast(string id, float frame)
        {
            if (frame < .4f || frame >= 14.6f) return None;
            Gesture Sequence(Gesture start, Gesture windup, Gesture impact, Gesture follow, Gesture recover) =>
                frame < 2.4f ? start : frame < 6.8f ? windup : frame < 9.6f ? impact : frame < 12.3f ? follow : recover;
            return id switch
            {
                "CP01-1" => Sequence(Guard, Seal, Invoke, Spread, Seal),
                "CP01-2" => Sequence(Spread, Seal, Push, Guard, Seal),
                "CP02-1" => Sequence(Guard, Ground, Thrust, Rise, Guard),
                "CP02-2" => Sequence(Thrust, Guard, Draw, Ground, Guard),
                "CP03-1" => Sequence(Guard, Draw, Cut, Follow, Ground),
                "CP03-2" => Sequence(Guard, Ground, Rise, High, Draw),
                "CP04-1" => Sequence(Ground, Guard, Seal, Invoke, Spread),
                "CP04-2" => Sequence(Guard, Seal, Spread, Push, Guard),
                "CP05-1" => Sequence(Seal, Spread, Invoke, Spread, Guard),
                "CP05-2" => Sequence(Guard, Seal, Push, Spread, Seal),
                "CP06-1" => Sequence(Ground, Draw, Cut, Follow, Guard),
                "CP06-2" => Sequence(Guard, Draw, Thrust, Follow, Guard),
                "CP07-1" => Sequence(Guard, Seal, High, Spread, Push),
                "CP07-2" => Sequence(Seal, Spread, High, Push, Seal),
                "CP08-1" => Sequence(Spread, Guard, Seal, Push, Guard),
                "CP08-2" => Sequence(Guard, Ground, Seal, Guard, Spread),
                "CP09-1" => Sequence(Push, Spread, Seal, Invoke, Guard),
                "CP09-2" => Sequence(Spread, Seal, Ground, Guard, Seal),
                "CP10-1" => Sequence(Guard, Spread, Invoke, Seal, Guard),
                "CP10-2" => Sequence(Guard, Ground, Push, Spread, Guard),
                "CP11-1" => Sequence(Guard, High, Cut, Follow, Draw),
                "CP11-2" => Sequence(Guard, Draw, Thrust, Rise, High),
                "CP12-1" => Sequence(Guard, Draw, Cut, Thrust, Guard),
                "CP12-2" => Sequence(Draw, High, Cut, Ground, Guard),
                "CP13-1" => Sequence(Draw, High, Cut, Rise, Guard),
                "CP13-2" => Sequence(Guard, Draw, Rise, Cut, Follow),
                "CP14-1" => Sequence(Draw, High, Follow, Ground, Guard),
                "CP14-2" => Sequence(Ground, Draw, Thrust, Cut, Guard),
                "CP15-1" => Sequence(Guard, Ground, Thrust, Rise, High),
                "CP15-2" => Sequence(Guard, High, Rise, Follow, Ground),
                "CP16-1" => Sequence(Seal, Push, Spread, Invoke, Guard),
                "CP16-2" => Sequence(Spread, Guard, Seal, Push, Spread),
                "CP17-1" => Sequence(Guard, Seal, High, Invoke, Seal),
                "CP17-2" => Sequence(Ground, High, Push, Spread, Follow),
                "CP18-1" => Sequence(Spread, Seal, Invoke, Push, Seal),
                "CP18-2" => Sequence(Ground, Seal, Spread, Guard, Seal),
                "CP19-1" => Sequence(Ground, Guard, Invoke, Spread, Push),
                "CP19-2" => Sequence(Guard, Seal, Push, Ground, Guard),
                "CP20-1" => Sequence(Seal, Invoke, Spread, Push, Guard),
                "CP20-2" => Sequence(Guard, Spread, Seal, Invoke, Seal),
                "CP21-1" => Sequence(Guard, High, Ground, Push, Guard),
                "CP21-2" => Sequence(Spread, Push, Seal, Ground, Guard),
                "CP22-1" => Sequence(Draw, High, Ground, Guard, Seal),
                "CP22-2" => Sequence(Guard, Ground, Draw, Spread, Seal),
                "CP23-1" => Sequence(Ground, Seal, Spread, Push, Ground),
                "CP23-2" => Sequence(Guard, Invoke, Ground, Follow, Guard),
                "CP24-1" => Sequence(Guard, Ground, Push, Guard, Spread),
                "CP24-2" => Sequence(Guard, Spread, Push, Seal, Ground),
                "CP25-1" => Sequence(Seal, Ground, Spread, Invoke, Push),
                "CP25-2" => Sequence(Seal, Invoke, Push, Ground, Draw),
                "CP26-1" => Sequence(Guard, Ground, High, Guard, Seal),
                "CP26-2" => Sequence(Guard, Draw, Cut, Thrust, Follow),
                "CP27-1" => Sequence(Guard, Seal, Push, High, Guard),
                "CP27-2" => Sequence(Push, Draw, Seal, Spread, Guard),
                "CP28-1" => Sequence(Guard, Draw, Thrust, Follow, High),
                "CP28-2" => Sequence(Cut, Thrust, High, Draw, Guard),
                "CP29-1" => Sequence(Ground, Guard, High, Invoke, Spread),
                "CP29-2" => Sequence(Ground, High, Push, Ground, Seal),
                "CP30-1" => Sequence(Ground, Guard, Seal, Spread, High),
                "CP30-2" => Sequence(Guard, Draw, Invoke, Spread, Ground),
                "CP31-1" => Sequence(Guard, Ground, High, Push, Seal),
                "CP31-2" => Sequence(Guard, Spread, Push, Guard, Seal),
                "CP32-1" => Sequence(Seal, Guard, High, Push, Spread),
                "CP32-2" => Sequence(High, Push, Draw, Guard, Seal),
                "CP33-1" => Sequence(Guard, Ground, Thrust, Cut, Guard),
                "CP33-2" => Sequence(Draw, Ground, Thrust, Follow, Guard),
                "CP34-1" => Sequence(Ground, Seal, Push, Guard, Ground),
                "CP34-2" => Sequence(Guard, Spread, Seal, Push, Draw),
                "CP35-1" => Sequence(Guard, Seal, Invoke, Push, High),
                "CP35-2" => Sequence(Ground, Spread, Invoke, Push, Seal),
                "CP36-1" => Sequence(Guard, Draw, Ground, Guard, Draw),
                "CP36-2" => Sequence(Ground, Guard, Draw, Rise, Ground),
                "CP37-1" => Sequence(Guard, Draw, Spread, Follow, Ground),
                "CP37-2" => Sequence(Ground, Draw, Thrust, Guard, Ground),
                "CP38-1" => Sequence(Guard, Ground, Thrust, Follow, Draw),
                "CP38-2" => Sequence(Draw, Thrust, Ground, Guard, Draw),
                "CP39-1" => Sequence(Ground, Draw, Thrust, Follow, Ground),
                "CP39-2" => Sequence(Guard, Seal, Spread, Draw, Ground),
                "CP40-1" => Sequence(Draw, Ground, Seal, Spread, Draw),
                "CP40-2" => Sequence(Ground, Guard, Draw, Seal, Ground),
                "CP41-1" => Sequence(Guard, Seal, High, Push, Guard),
                "CP41-2" => Sequence(Spread, Seal, Push, Ground, Seal),
                "CP42-1" => Sequence(Guard, Seal, Spread, Follow, Guard),
                "CP42-2" => Sequence(Guard, Ground, Push, Seal, Guard),
                "CP43-1" => Sequence(Draw, Guard, Seal, Push, High),
                "CP43-2" => Sequence(Push, Draw, High, Follow, Ground),
                "CP44-1" => Sequence(Guard, Push, Draw, Seal, Guard),
                "CP44-2" => Sequence(Draw, High, Thrust, Cut, Ground),
                "CP45-1" => Sequence(Seal, Spread, High, Invoke, Guard),
                "CP45-2" => Sequence(Guard, High, Ground, Seal, Push),
                "CP46-1" => Sequence(Draw, Ground, Guard, Seal, Ground),
                "CP46-2" => Sequence(Guard, Draw, Thrust, Push, Guard),
                "CP47-1" => Sequence(High, Guard, Ground, Draw, Guard),
                "CP47-2" => Sequence(Guard, Ground, Follow, Push, Ground),
                "CP48-1" => Sequence(Guard, Seal, Spread, Push, Ground),
                "CP48-2" => Sequence(Ground, Guard, Invoke, Push, Spread),
                "CP49-1" => Sequence(Ground, Guard, Seal, Ground, Draw),
                "CP49-2" => Sequence(Ground, Seal, Push, Follow, Ground),
                "CP50-1" => Sequence(Guard, Ground, Spread, Invoke, Seal),
                "CP50-2" => Sequence(Guard, Spread, Invoke, Guard, Ground),
                "VK01-1" => Sequence(Guard, Ground, Invoke, Push, Seal),
                "PT01-1" => Sequence(Guard, Seal, Push, Ground, Spread),
                "HA01-1" => Sequence(Guard, Draw, Thrust, Cut, Draw),
                "HA01-2" => Sequence(Draw, High, Cut, Follow, Rise),
                "HA01-3" => Sequence(Guard, High, Ground, Invoke, Draw),
                "HA01-4" => Sequence(Draw, Thrust, Cut, Draw, Ground),
                "HA01-5" => Sequence(Guard, High, Rise, Cut, Ground),
                _ => None
            };
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void CheckAnimations()
        {
            foreach (var skill in SectArts.Catalog.skills)
                Debug.Assert(Cast(skill.id,8) != None, $"Missing combat pose for {skill.id}");
        }
#endif
    }
}

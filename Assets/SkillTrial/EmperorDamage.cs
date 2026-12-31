using System;

namespace PhamNhanVanDao.SkillTrial
{
    // Shared with the duel server. Beat numbers follow impact order, not launch order.
    internal static class EmperorDamage
    {
        internal const string Id = "CP45-2";
        internal const int Breaths = 5, Blades = 168, Slam = Breaths + Blades;
        internal const float SealPower = 95f;
        internal const float DragonRise = 1.32f, DragonRate = 75f, RainStart = 4.67f;
        internal const int EntryCels = 12;
        internal const float Exhale = DragonRise + (EntryCels + 94) / DragonRate;
        internal const float BreathContact = Exhale + .20f, BreathStop = DragonRise + (EntryCels + 141) / DragonRate;
        internal const float Fall = 524 / DragonRate;

        // 1440% at centre: five 24% pulses, 168 individual 3% hits and one 816% plunge.
        // The lingering field and the trial mark keep their own original strength.
        internal static float PowerAt(float total, int beat)
        {
            if (beat < 0) return 0;
            if (beat < Breaths) return total / 60f;
            if (beat < Slam) return total / 480f;
            return beat == Slam ? total * 17f / 30f : SealPower;
        }

        internal readonly struct Contact
        {
            internal readonly float At, X, Y, Radius;
            internal readonly int Blade;

            internal Contact(float at, int blade, float x, float y, float radius)
            {
                At = at;
                Blade = blade;
                X = x;
                Y = y;
                Radius = radius;
            }
        }

        private static readonly Contact[] swords = new Contact[Blades];
        private static readonly Contact[] impacts = BuildImpacts();
        internal static Contact AtBeat(int beat) => impacts[beat];

        // Each cast owns a cursor. Consume every crossed contact once even on a slow frame.
        internal static bool TryNext(float elapsed, ref int cursor, out Contact contact)
        {
            contact = default;
            if (cursor >= Slam || elapsed < impacts[cursor].At) return false;
            contact = impacts[cursor++];
            return true;
        }

        internal static float LaunchAt(int i) => RainStart + .71f * ((i * 71) % Blades) / (Blades - 1);
        internal static float DiveTime(int i) => .237f + .123f * Hash(929 + i);

        private static float Hash(int n)
        {
            uint u = unchecked((uint)n * 2654435761u);
            u = unchecked((u ^ (u >> 16)) * 2246822519u);
            return ((u ^ (u >> 13)) & 65535) / 65535f;
        }

        internal static Contact Sword(int i) => swords[i];

        private static Contact MakeSword(int i)
        {
            // Ground coordinates in metres. Sprite height is added only when drawing.
            float r = i % 7 == 0 ? 0 : .15f + .92f * Hash(i + 234);
            return new Contact(LaunchAt(i) + DiveTime(i), i,
                MathF.Cos(i * 2.4f) * r, MathF.Sin(i * 2.4f) * r * .32f, 1.08f);
        }

        private static Contact[] BuildImpacts()
        {
            var result = new Contact[Slam];
            for (int i = 0; i < Breaths; ++i)
                result[i] = new Contact(BreathContact + i * (BreathStop - BreathContact) / Breaths, -1, 0, 0, 1f);
            for (int i = 0; i < Blades; ++i) result[Breaths + i] = swords[i] = MakeSword(i);
            Array.Sort(result, (a, b) => a.At != b.At ? a.At.CompareTo(b.At) : a.Blade.CompareTo(b.Blade));
            return result;
        }
    }
}

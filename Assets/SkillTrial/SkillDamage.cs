namespace PhamNhanVanDao.SkillTrial
{
    // Shared by Unity and the standalone server. This file has no Unity dependencies.
    internal static partial class HeavenScroll
    {
        internal const string Id="CP25-2";
        internal static float Power(float total,int beat) => total*(beat==2 ? .7f : beat==1 ? .2f : .1f);
    }

    internal static partial class CrimsonArts
    {
        internal const string Fang="HA01-1", Wheel="HA01-2", Triad="HA01-3", Ward="HA01-4", Prison="HA01-5";
        internal const float PierceBonus=1.18f;
        private const int RainBeats=11;
        private static int ExtraWeight(string id,int hits) => id switch
        {
            Triad => hits-2,
            Ward => 3,
            _ => 1
        };

        // Eleven showers, two walls of blades, one final impact.
        private static int PrisonWeight(int hits) => hits<=RainBeats ? hits*50 :
            hits<=RainBeats+2 ? 550+(hits-RainBeats)*55 : 1320;

        // Round cumulative damage so the contacts add up to the full cast.
        internal static int Portion(string id,int hits,int beat,int total)
        {
            int Cumulative(int count) => count==hits ? total : (int)System.Math.Round(id==Prison ?
                total*(PrisonWeight(count)/1320f) : count*((float)total/(hits+ExtraWeight(id,hits))));
            return Cumulative(beat+1)-Cumulative(beat);
        }
    }
}

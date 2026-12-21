using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.SkillTrial
{
    // Render in projected metres so the blade point, the wave and the hit
    // centre coincide even during camera kicks and on the masked trial stage.
    internal sealed class BloodStorm
    {
        public const int RainBeats=11, LastBeat=RainBeats+2;
        public const float Span=18;
        public const float DropTime=.32f;
        public const float Echo=.56f;
        private static readonly int CageId=Shader.PropertyToID("_Cage");
        private static readonly int ClockId=Shader.PropertyToID("_Strike");
        private static readonly int FallId=Shader.PropertyToID("_Fall");
        private Material material;

        public static float Drop(float dt)
        {
            float u=Clamp01(1+dt/DropTime);
            return u*u*u;
        }

        public static float Lift(float t,float end)
        {
            float dt=t-end;
            float rise=SmoothStep(0,1,(t-2.32f)/.51f);
            float charge=SmoothStep(0,1,(dt+1.61f)/1.15f);
            return rise*(.71f+.087f*Sin(6*t)+.98f*charge)*(1-Drop(dt));
        }

        // A sharp downward kick and a decaying rebound. No global time scaling.
        public static Vector2 Recoil(float dt,float magnitude,float elapsed)
        {
            if(dt<0)
                return new Vector2(.42f*Sin(elapsed*97),Cos(elapsed*81))*magnitude*.122f;
            float t=Max(0,dt-.035f);
            float rebound=Exp(-7.9f*t)*(1-SmoothStep(0,1,(dt-.38f)/.23f));
            float echo=Max(0,dt-Echo);
            float kick=SmoothStep(0,1,echo/.043f)*Exp(-5.62f*echo);
            return new Vector2(.19f*Sin(61*t),-.38f*Cos(46*t))*rebound+
                new Vector2(.118f*Sin(74*echo),.19f*Cos(53*echo))*kick;
        }

        // Expose the hilt first, then follow the point down. Both cameras use
        // the same envelope, independent of player zoom and canvas units.
        public static float Reveal(float dt) =>
            SmoothStep(0,1,(dt+2.87f)/1.58f)*(1-SmoothStep(0,1,(dt+.35f)/.45f));
        public static float Blast(float dt) =>
            SmoothStep(0,1,(dt-.034f)/.22f)*(1-SmoothStep(0,1,(dt-.93f)/.91f));
        public static float ContactFrame(float dt) =>
            SmoothStep(0,1,(dt+.27f)/.33f)*(1-SmoothStep(0,1,(dt-.14f)/.38f));

        public Material At(TrialSkill s,float t)
        {
            if(s?.id!=CrimsonArts.Prison || t<CrimsonArts.IntroEnd-.26f || t>=s.span) return null;
            if(!material)
            {
                var shader=Resources.Load<Shader>("SkillTrial/BloodRupture");
                if(!shader || !shader.isSupported) return null;
                material=new Material(shader);
                material.SetTexture("_BladeTex",Resources.Load<Texture2D>("SkillTrial/PixelFX/BloodDragon"));
            }
            float dt=t-s.contacts[^1];
            int beat=0;
            while(beat<RainBeats-1 && t>=s.contacts[beat+1]) beat++;
            float pulse=t-s.contacts[beat];
            // Each fourth wave drives another split into the court.
            float heavy=t-s.contacts[beat-beat%4];
            material.SetVector(ClockId,new Vector4(dt,t-s.contacts[0],pulse,heavy));
            material.SetVector(CageId,new Vector4(t-s.contacts[RainBeats-1],
                t-s.contacts[RainBeats],t-s.contacts[RainBeats+1],dt-Echo));
            material.SetVector(FallId,new Vector4(Drop(dt),s.span-t,s.radius,beat));
            return material;
        }

        public void Dispose()
        {
            if(material) Object.Destroy(material);
        }
    }
}

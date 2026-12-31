using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.SkillTrial
{
    internal sealed partial class ThanhQuang
    {
        // Only the two numbered moves of each original manual. Specials and
        // normal weapon attacks keep their own timelines in both scenes.
        internal static bool Supports(string id)
        {
            if (id is not { Length: 6 } || id[0]!='C' || id[1]!='P' || id[4]!='-' ||
                id[5] is not ('1' or '2') || id[2] is <'0' or >'5' || id[3] is <'0' or >'9')
                return false;
            int manual=(id[2]-'0')*10+id[3]-'0';
            return manual is >=1 and <=50 && id is not ("CP15-2" or HeavenScroll.Id);
        }

        internal static Color Radiance(string id) => Rgb(Tint(id));

        private static uint Tint(string id) => id switch
        {
            "CP01-1" => 0x4debd9,
            "CP01-2" => 0x89d9ff,
            "CP02-1" => 0x58fdea,
            "CP02-2" => 0x58bcff,
            "CP03-1" => 0x69f498,
            "CP03-2" => 0xa2f75c,
            "CP04-1" => 0x4bb6ff,
            "CP04-2" => 0x80ffef,
            "CP05-1" => 0x58ee91,
            "CP05-2" => 0xa7ffe5,
            "CP06-1" => 0x94deff,
            "CP06-2" => 0xe2aeff,
            "CP07-1" => 0xffba4c,
            "CP07-2" => 0xf78043,
            "CP08-1" => 0x6ecfff,
            "CP08-2" => 0x6bfce9,
            "CP09-1" => 0x856dff,
            "CP09-2" => 0x3cc8fc,
            "CP10-1" => 0x71fce0,
            "CP10-2" => 0x56bfff,
            "CP11-1" => 0x3df8de,
            "CP11-2" => 0x728cff,
            "CP12-1" => 0xafbeff,
            "CP12-2" => 0x8feaff,
            "CP13-1" => 0x428dff,
            "CP13-2" => 0xf7a644,
            "CP14-1" => 0xa57cff,
            "CP14-2" => 0x54a6ff,
            "CP15-1" => 0x68faff,
            "CP16-1" => 0x81ec59,
            "CP16-2" => 0xb8fe91,
            "CP17-1" => 0xff9034,
            "CP17-2" => 0xff521e,
            "CP18-1" => 0x43fadd,
            "CP18-2" => 0x41c3f7,
            "CP19-1" => 0xffb962,
            "CP19-2" => 0xffdf69,
            "CP20-1" => 0xffae6c,
            "CP20-2" => 0x67eaff,
            "CP21-1" => 0x4defde,
            "CP21-2" => 0x85adff,
            "CP22-1" => 0xf2ce73,
            "CP22-2" => 0x8799ff,
            "CP23-1" => 0x997dff,
            "CP23-2" => 0xffb29b,
            "CP24-1" => 0xd6954f,
            "CP24-2" => 0xb872ff,
            "CP25-1" => 0xffc058,
            "CP26-1" => 0xffab4e,
            "CP26-2" => 0x97aaff,
            "CP27-1" => 0xbe68ff,
            "CP27-2" => 0x85ffee,
            "CP28-1" => 0xffbd43,
            "CP28-2" => 0xc297ff,
            "CP29-1" => 0x7665ff,
            "CP29-2" => 0xffb756,
            "CP30-1" => 0x67e7ff,
            "CP30-2" => 0xffb489,
            "CP31-1" => 0xf0d35b,
            "CP31-2" => 0xa9ee6c,
            "CP32-1" => 0x7cd6ff,
            "CP32-2" => 0xe3ccff,
            "CP33-1" => 0xffab3b,
            "CP33-2" => 0xff7054,
            "CP34-1" => 0x4fd3ac,
            "CP34-2" => 0x55caff,
            "CP35-1" => 0xd8a3ff,
            "CP35-2" => 0xffa954,
            "CP36-1" => 0x7852de,
            "CP36-2" => 0xb57ffa,
            "CP37-1" => 0x8f7bff,
            "CP37-2" => 0xc48aff,
            "CP38-1" => 0x7188ff,
            "CP38-2" => 0xb865ff,
            "CP39-1" => 0xde4eff,
            "CP39-2" => 0x8b60f3,
            "CP40-1" => 0x9968ff,
            "CP40-2" => 0xb975ff,
            "CP41-1" => 0xffcb52,
            "CP41-2" => 0xf89b45,
            "CP42-1" => 0xff7441,
            "CP42-2" => 0xffd678,
            "CP43-1" => 0xff9479,
            "CP43-2" => 0xff4c27,
            "CP44-1" => 0xffbb5b,
            "CP44-2" => 0xed729e,
            "CP45-1" => 0xffa66c,
            "CP45-2" => 0xf64513,
            "CP46-1" => 0x53bdff,
            "CP46-2" => 0xffba60,
            "CP47-1" => 0xf6ad47,
            "CP47-2" => 0xff953b,
            "CP48-1" => 0xff9e6f,
            "CP48-2" => 0xf59c46,
            "CP49-1" => 0xf9ce71,
            "CP49-2" => 0xfda23e,
            "CP50-1" => 0xf7cb68,
            "CP50-2" => 0x739bff,
            _ => 0x75eeff
        };

        // All times are relative to the start of the cast in SkillTempo units.
        // The two combat controllers supply the actual release and contact beats.
        internal void Cast(TrialSkill skill,Vector2 start,Vector2 hero,Vector2 target,Vector2 heading,
            float t,float release,float impact,float length,float[] beats=null,float gap=0,
            Vector2? disc=null,string petKind=null)
        {
            if(!Supports(skill?.id) || t<0 || t>=length)return;
            caster=hero; foot=start; at=target;
            source=foot+Up*.65f; toward=at+Up*.65f;
            axis=(at-foot).sqrMagnitude>.0001f ? (at-foot).normalized : heading;
            if(axis.sqrMagnitude<.01f)axis=Right;
            age=t; span=length; dt=t-impact;
            load=Ramp(t/Max(.001f,impact));
            flight=InverseLerp(Max(0,Min(release,impact-.11f)),impact,t);
            after=InverseLerp(impact,length,t);
            salt=(skill.id[2]-'0')*20+(skill.id[3]-'0')*2+skill.id[5]-'1';
            // A lingering guard takes over at the current angle and brightness.
            float sustain=skill.id is "CP46-1" or "CP48-1" ? .75f : 0;
            opacity=Ramp(t/.065f)*Lerp(1,sustain,Ramp((after-.58f)/.42f));
            if(skill.id=="CP23-1")
                opacity=Ramp(t/.065f)*(1-Ramp((age/span-.915f)/.085f));
            layer=front;
            Colour(Tint(skill.id));
            float turn=age*3.7f;
            float open=.26f+.74f*load;
            float r=Clamp(skill.radius>0?skill.radius:skill.range,1.35f,3.45f);
            float bearing=Atan2(axis.y,axis.x);
            float lead=Clamp01(age/Max(.001f,impact));
            if(t<impact)
            {
                layer=back;
                Glow(caster+Up*.59f,.68f,.92f,Alpha(hue,.59f*load));
                layer=front;
                Glint(caster+Up*.67f+heading*.34f,.11f+.13f*Sin(load*PI));
            }
            if(skill.id=="CP23-1")Pressure(.94f,age-.592f*span,r);
            else if(skill.id=="CP13-1")
                Pressure(.77f,beats is {Length:>=3}?age-beats[2]:dt-.44f,r);
            else if(skill.id is not ("CP46-1" or "CP48-1"))
                Pressure(Force(skill.id),dt,r);
            // CP41-1 through CP45-2 share the scripture and sword atlas.
            if(skill.group=="rune" && salt is >=82 and <=91)
            {
                RuneArt(salt-2,lead);
                if(gap>0)Cut(toward,bearing+Side*.69f,.98f,dt-gap,-3.45f,.86f);
                return;
            }
            switch(skill.id)
            {
                case "CP01-1":
                    Gather(7,1.86f,.7f,3.8f);
                    Currents(3,1.55f,1.7f,4.1f,true);
                    Ripple(1.18f,2);
                    break;
                case "CP01-2":
                    Arc(toward,open*.79f,1,turn,Tau,.047f);
                    Currents(2,1.2f,2.45f,-5.4f);
                    Burst(14,1.26f,1);
                    break;
                case "CP02-1":
                    Dash(3,.31f,false);
                    SilkTrail(source,toward,.71f,.2f,Ramp(age/(impact+.11f)),.092f,1-after);
                    break;
                case "CP02-2":
                    Dash(2,-.44f,false);
                    Cut(source,bearing,.82f,dt,3.21f,.48f);
                    SilkTrail(source,toward,-.56f,.9f,Ramp(age/(impact+.12f)),.074f,1-after);
                    break;
                case "CP03-1":
                    Slashes(1,-.31f,3.94f,1.26f,beats);
                    Bamboo(5,2.51f,1.4f);
                    break;
                case "CP03-2":
                    Cut(toward,bearing+.29f*Side,1.14f,dt,3.24f,1.32f);
                    Bamboo(3,1.33f,2.17f);
                    break;
                case "CP04-1":
                    WaterBreak(at,age/span,2.21f);
                    Currents(4,1.91f,1.22f,2.5f);
                    Ripple(1.6f,3);
                    break;
                case "CP04-2":
                    Currents(2,2.37f,1.79f,-3.86f,true);
                    Orbit(caster,3,open,.79f,turn*1.55f,false);
                    Ripple(2.34f,2);
                    break;
                case "CP05-1":
                    Bloom(at,6,open*1.46f,turn*.34f,.28f);
                    Currents(6,1.6f,2.54f,1.73f);
                    break;
                case "CP05-2":
                    Orbit(at,5,open*.91f,.25f+after*1.26f,turn,false);
                    Currents(4,1.24f,2.78f,-2.67f);
                    break;
                case "CP06-1":
                    Slashes(1,.42f,3.1f,1.26f,beats);
                    Cut(toward,bearing-.3f*Side,.96f,dt-.085f,-3,.71f);
                    Bamboo(4,2.89f,.92f,true);
                    break;
                case "CP06-2":
                    Bamboo(3,1.7f,1.81f,true);
                    Cut(toward,bearing+PI*.5f,1.44f,dt,2.64f,.39f);
                    Burst(10,1.45f,.62f);
                    break;
                case "CP07-1":
                    Seal(at,1.53f*open,5,-turn,.82f,true);
                    Gates(4,1.38f,1.1f,true,1.4f);
                    break;
                case "CP07-2":
                    Seal(at,r*open,8,turn,.87f);
                    Gates(8,r*.84f,2.12f,false,-.56f);
                    Ripple(r,3);
                    break;
                case "CP08-1":
                    Shell(5,.87f*open,-turn);
                    Currents(3,1.72f,2.14f,5.24f,true);
                    break;
                case "CP08-2":
                    Seal(at,open*1.3f,8,turn,1);
                    Gates(6,1.26f,1.74f,false,.27f);
                    break;
                case "CP09-1":
                    Orbit(at,3,1.58f*(1-load)+.18f,.76f,turn*2,false);
                    Currents(5,2.36f,2.28f,5.66f,true);
                    Burst(14,1.07f,1.1f);
                    break;
                case "CP09-2":
                    Shell(8,open,-turn*.27f);
                    Gates(3,1.48f,2.6f,true,1.18f);
                    break;
                case "CP10-1":
                    Currents(7,2.05f,3.18f,3.92f);
                    Bloom(at,7,open*1.5f,turn*.24f);
                    Spirits(18,1,2.46f,4);
                    break;
                case "CP10-2":
                    Seal(at,r*open,10,-turn*.4f,.91f,true);
                    Thunder(4,r*.71f,2.84f,false);
                    ElectricCoil(8,r*1.89f,.95f);
                    break;
                case "CP11-1":
                    Slashes(1,.1f,4.36f,1.57f,beats);
                    Cut(toward,bearing+.59f*Side,1.11f,dt-.046f,-3.21f,.66f);
                    Bamboo(7,3.58f,1.83f);
                    break;
                case "CP11-2":
                    Cut(caster+Up*.71f,bearing-.44f*Side,1.27f,dt+.14f,-4.16f,.57f);
                    SwordFan(3,3,3.07f,2.04f);
                    Slashes(1,.68f,3.35f,1.36f,beats);
                    break;
                case "CP12-1":
                    CrescentVolley(impact-release);
                    Shards(toward,13,1.12f,.52f,after);
                    break;
                case "CP12-2":
                    SwordFan(5,1,2.14f,-1.76f);
                    Rain(6,1.04f,2.85f);
                    Shards(at,29,1.24f,1.83f,after);
                    break;
                case "CP13-1":
                    SwordFlower(impact,beats);
                    break;
                case "CP13-2":
                    Slashes(1,-.29f,3.78f,1.57f,beats);
                    SwordFan(8,2,4.47f,2.66f);
                    Bloom(at,8,open*1.7f,turn*.24f);
                    break;
                case "CP14-1":
                    FallingSword(at,Clamp01(age/Max(.001f,impact)),Clamp01(dt/SwordHold));
                    break;
                case "CP14-2":
                    FrostRain();
                    break;
                case "CP15-1":
                    Dash(4,.39f,true);
                    SilkTrail(source,toward,.12f,1.13f,Ramp(age/(impact+.12f)),.115f,1-after,3);
                    Cut(toward,bearing,1.32f,dt,4.41f,.48f);
                    break;
                case "CP16-1":
                    Spirits(37,r,1.56f,3.5f);
                    Currents(6,r,2.47f,3.27f);
                    Ripple(r,2);
                    break;
                case "CP16-2":
                    Wings(6,1.58f,1.24f,false);
                    Currents(4,1.72f,3.44f,-3.48f,true);
                    Bloom(at,4,open,turn);
                    break;
                case "CP17-1":
                    Currents(3,1.65f,2.68f,4.81f);
                    layer=back;
                    Paint(StrokeArt.Fire,Repeat(age*1.8f,1),at+Up*.66f,Right,2.05f,2.3f,Pearl);
                    layer=front;
                    Shards(at,24,1.48f,1.91f,after);
                    break;
                case "CP17-2":
                    Seal(at,r*open,7,-turn,1,true);
                    PhoenixFeathers();
                    PhoenixWake();
                    Burst(31,r,1.76f);
                    break;
                case "CP18-1":
                    Dragons(.58f,1.87f,2);
                    Currents(2,1.75f,2.29f,-5.77f);
                    Ripple(1.54f,3);
                    break;
                case "CP18-2":
                    Shell(10,r*open,turn*.4f);
                    Gates(8,r*.92f,2.38f,false,-1.2f);
                    break;
                case "CP19-1":
                    Bloom(at,8,open*1.54f,turn*.24f,.56f);
                    Currents(4,2.07f,2.48f,2.15f);
                    break;
                case "CP19-2":
                    Seal(at,open*1.5f,12,-turn,.89f);
                    Currents(2,1.43f,2.12f,6.27f,true);
                    Shell(4,.96f,turn);
                    break;
                case "CP20-1":
                    Bloom(at,9,r*open*.77f,turn*.26f,.14f);
                    Currents(9,r*.83f,3.83f,-1.84f);
                    break;
                case "CP20-2":
                    Seal(at,r*open,9,turn*.45f,1,true);
                    Currents(5,r*.97f,3.14f,4.49f,true);
                    Spirits(29,r,1.43f,-3,true);
                    break;
                case "CP21-1":
                    Seal(at,r*open,5,-turn,1,true);
                    Gates(5,r*.84f,2.77f,true,-.78f);
                    Spirits(16,r,.73f,6,true);
                    break;
                case "CP21-2":
                    Seal(at,r*open,8,turn,1,true);
                    Gates(8,r*.63f,1.63f,false,1.82f);
                    Ripple(r+.75f,3);
                    break;
                case "CP22-1":
                    Seal(at,1.23f*open,6,turn,.9f,true);
                    Gates(3,1.51f,2.01f,true,2.2f);
                    Orbit(at,1,1.13f,.65f,turn,false);
                    break;
                case "CP22-2":
                    Seal(foot,1.3f,5,turn,1,true);
                    SilkTrail(source,toward,2.01f,1.08f,load,.092f,1-after);
                    SilkTrail(source,toward,-1.88f,1.08f,load,.092f,1-after);
                    Seal(at,1.3f,5,-turn,1,true);
                    break;
                case "CP23-1":
                    Seal(at,r*open,8,turn*.4f,1,true);
                    DragonStorm(r);
                    Ripple(r,3);
                    break;
                case "CP23-2":
                    LightningRods(lead);
                    break;
                case "CP24-1":
                    Pillars(8,r*.88f,1.54f,true);
                    Seal(at,r*open,8,turn*.64f,.86f);
                    StoneWave(8,r,1.36f,.065f);
                    break;
                case "CP24-2":
                    ThunderCage(r);
                    break;
                case "CP25-1":
                    Seal(at,r*open,8,turn*.25f,1,true);
                    Gates(12,.87f*r,2.83f,false,-.61f);
                    Ripple(r+.28f,3);
                    break;
                case "CP26-1":
                    ElectricCoil(4,2.62f,.83f);
                    Ripple(1.19f,2);
                    Burst(18,1.58f,1.58f);
                    break;
                case "CP26-2":
                    if(flight>.07f && dt<=.075f)
                        Bolt(source,Vector2.Lerp(source,toward,flight),.037f,1-after,salt+FloorToInt(age*23));
                    if(dt>=0)Thunderfall(at,after,Min(RoomAbove(at)*.85f,3.82f),1,16);
                    break;
                case "CP27-1":
                    OrbitingPearls(lead);
                    break;
                case "CP27-2":
                    Gather(3,2.96f,.67f,5);
                    Currents(3,2.56f,2.38f,-6.11f,true);
                    Spire(3,.86f,1.52f,false);
                    break;
                case "CP28-1":
                    Disc(disc,false);
                    Cut(toward,bearing,1.04f,dt,4.36f,.61f);
                    break;
                case "CP28-2":
                    Disc(disc,true);
                    Waves(2,-.38f,.72f);
                    break;
                case "CP29-1":
                    Seal(at,r*open,3,-turn,.93f,true);
                    ElectricCoil(6,r,1);
                    Thunder(1,0,3.16f,false);
                    break;
                case "CP29-2":
                    SkyArray(r,lead);
                    break;
                case "CP30-1":
                    Orbit(at,4,open*1.24f,.83f,turn,true);
                    Gates(7,1.21f,1.97f,false,.92f);
                    Seal(at,1.51f,7,turn,.94f,true);
                    break;
                case "CP30-2":
                    SwordInflow();
                    break;
                case "CP31-1":
                    Seal(at,1.28f*open,3,turn,1);
                    SilkTrail(source,toward,1.41f,.68f,load,.052f,1-after);
                    break;
                case "CP31-2":
                    Ripple(2.23f,4,-.13f);
                    Orbit(at,2,.87f*open,.65f,turn,false);
                    Currents(3,1.38f,2.16f,-2.32f,true);
                    break;
                case "CP32-1":
                    CraneTrail();
                    SilkTrail(source,toward,.4f,3.77f,lead,.079f,1-after);
                    break;
                case "CP32-2":
                    Currents(4,2.36f,3.73f,2.87f,true);
                    Shell(3,.97f*open,turn);
                    break;
                case "CP33-1":
                    if(dt>=0)Fracture(5,1.18f);
                    Talons(bearing-.71f*Side,dt,3);
                    Bamboo(3,1.18f,1.37f);
                    break;
                case "CP33-2":
                    Talons(bearing-.74f*Side,dt,3);
                    Talons(bearing+.74f*Side,dt-.14f,3);
                    StoneWave(7,1.73f,.89f,.119f);
                    break;
                case "CP34-1":
                    Shell(6,open*1.23f,-turn*.21f);
                    Gates(6,1.61f,1.67f,false,-1.17f);
                    break;
                case "CP34-2":
                    Shell(4,open*1.62f,-turn*.36f);
                    Ripple(2.62f,4,-.11f);
                    WaterBreak(at,after,5.16f);
                    break;
                case "CP35-1":
                    Orbit(caster,3,1.32f*open,.86f,-turn,false);
                    Currents(3,2.0f,3.09f,5.07f);
                    break;
                case "CP35-2":
                    if(petKind=="Crane")Currents(7,2.52f,3.51f,4.34f);
                    else if(petKind=="Turtle")Gates(9,2.38f,2.29f,false,1.77f);
                    else
                    {
                        Talons(bearing+.69f*Side,dt,4);
                        Roar();
                            StoneWave(13,3.08f,1.29f,.048f);
                    }
                    Burst(33,2.24f,1.77f);
                    break;
                case "CP36-1":
                    Currents(3,1.87f,2.19f,-5.38f,true);
                    Seal(at,1.24f*(1-after),6,-turn,.74f);
                    Spirits(19,1.71f,1.28f,-3,true);
                    break;
                case "CP36-2":
                    ShadowStep(4,1.49f,-2.07f,false);
                    Seal(foot,1.16f,7,-turn,.81f);
                    Cut(source,bearing-.22f,1.32f,dt,4.83f,.51f);
                    break;
                case "CP37-1":
                    Spire(5,.65f,1.69f,false);
                    Currents(4,1.35f,2.63f,4.92f,true);
                    Seal(at,1.04f,6,-turn,.89f,true);
                    break;
                case "CP37-2":
                    ShadowStep(3,2.61f,2.32f,true);
                    Orbit(at,2,1.31f*(1-after),.74f,turn*2,false);
                    Burst(11,1.53f,1.47f);
                    break;
                case "CP38-1":
                    ShadowStep(2,1.14f,-1.31f,false);
                    Cut(toward,bearing,1.64f,dt,-3.83f,.49f);
                    break;
                case "CP38-2":
                    Claw(2,1.48f,0);
                    Currents(2,1.65f,1.13f,5.61f,true);
                    Spirits(27,1.33f,1.84f,-5);
                    break;
                case "CP39-1":
                    ShadowStep(3,.52f,-1.9f,false);
                    Claw(1,bearing+.59f*Side,-.036f);
                    Claw(1,bearing-.63f*Side,.061f);
                    Burst(17,1.97f,.76f);
                    break;
                case "CP39-2":
                    Arc(toward,open,1,turn,4.92f,.083f);
                    Orbit(at,3,.87f,.6f,-turn*1.5f,false);
                    Currents(6,1.74f,2.47f,-2.6f,true);
                    break;
                case "CP40-1":
                    Seal(foot,1.38f*open,7,-turn,.89f,true);
                    Wings(8,1.87f,1.17f,false);
                    ShadowStep(5,2.31f,1.92f,false);
                    break;
                case "CP40-2":
                    Seal(foot,1.07f,7,turn,.97f,true);
                    ShadowStep(6,1.74f,-2.71f,true);
                    Spire(6,1.12f,2.69f,false);
                    Burst(19,1.88f,1.42f);
                    break;
                case "CP46-1":
                    GuardArt(true,at,Key(lead,after),open);
                    break;
                case "CP46-2":
                    Dash(4,.23f,false);
                    Gates(4,1.4f,2.36f,false,.36f);
                    Shell(4,open*1.21f,turn*.38f);
                    break;
                case "CP47-1":
                    Pillars(5,1.14f,.91f,true);
                    Gates(5,1.56f,2.15f,true,-.26f);
                    Seal(at,1.43f,5,turn,.94f,true);
                    break;
                case "CP47-2":
                    Fracture(8,r);
                    StoneWave(13,r,1.07f,0);
                    Burst(46,r,1.39f);
                    Ripple(r+.43f,3,.064f);
                    break;
                case "CP48-1":
                    GuardArt(false,caster,Key(lead,after),open);
                    if((toward-caster).sqrMagnitude>1)Ray(caster+Up*.72f,toward,.024f,hue,.62f);
                    break;
                case "CP48-2":
                    Ripple(r,4,-.13f);
                    Orbit(caster,3,1.23f,.69f,turn,true,true);
                    Gates(6,2.16f,2.54f,true,.39f);
                    break;
                case "CP49-1":
                    Shell(12,1.32f*open,turn*.13f);
                    Seal(at,1.73f*open,8,-turn,.87f,true);
                    StoneWave(8,1.73f,1.68f,.08f);
                    break;
                case "CP49-2":
                    Fracture(10,r);
                    Seal(at,r*open,8,turn,1,true);
                    StoneWave(17,r*.76f,1.91f,0);
                    StoneWave(21,r*1.22f,1.48f,.127f);
                    Ripple(r+.44f,3,.12f);
                    Burst(42,r,1.64f);
                    break;
                case "CP50-1":
                    Seal(at,r*open,10,turn*.35f,1,true);
                    Gates(10,r*.92f,3.38f,false,-.45f);
                    Shell(6,r*.81f*open,turn*.45f);
                    break;
                case "CP50-2":
                    Shell(9,r*open,-turn*.22f);
                    Gates(12,r*.86f,3.12f,true,1.22f);
                    Ripple(r,3);
                    break;
            }
            SchoolMotion(skill.id,impact,beats,petKind);
            // Dual wielders land a second, opposed cut at the actual offhand beat.
            if(gap>0)Cut(toward,bearing+Side*.69f,.98f,dt-gap,-3.45f,.86f);
        }

        // An actual hit, including delayed ticks and multiple enemies, is attached
        // to the struck body. Target previews and misses do not call this method.
        internal void Contact(string id,Vector2 pos,float elapsed)
        {
            if(elapsed<0 || elapsed>=.29f || !Supports(id))return;
            float k=elapsed/.29f;
            layer=front; opacity=1-Ramp(k);
            Colour(Tint(id));
            salt=(id[3]-'0')*2+id[5];
            Vector2 centre=pos+Up*.63f;
            float size=1.44f+.84f*Force(id);
            if(ImpactArt(id,centre,k))return;
            Paint(StrokeArt.Spark,k,centre,Dir(salt),size,size,Alpha(light,.77f));
            Glint(centre,.57f*(1-k));
            Shards(centre,11,1.06f,.67f,k);
            Arc(centre,.17f+.58f*Ease(k),.77f,salt+2*k,4.8f,.032f,1-k);
        }

        internal void Field(TrialSkill skill,Vector2 pos,float radius,float clock)
        {
            if(!Supports(skill?.id) || radius<=.01f)return;
            Colour(Tint(skill.id));
            age=clock;
            opacity=.43f+.13f*Sin(clock*3);
            float turn=clock*.52f;
            if(skill.id=="CP45-2")
            {
                // The seal persists for exactly the lifetime of the domain.
                FireCourt(pos,radius,turn,.66f,1,24);
                return;
            }
            Seal(pos,radius,skill.group=="rune"?6:8,turn,1,skill.mode is "SlowZone" or "DamageZone");
            if(skill.id=="CP23-1")Bloom(pos,6,radius*.71f,-turn);
            else FieldArt(skill.id,pos,radius,clock);
            if(skill.id=="CP25-1")Orbit(pos,6,radius*.88f,.64f,-turn,true);
            if(skill.id=="CP29-1")Orbit(pos,3,radius*.64f,.6f,turn*3,false);
        }

        internal void Ward(string id,Vector2 hero,float elapsed,float remaining)
        {
            if(remaining<=0 || id is not ("CP46-1" or "CP48-1"))return;
            Colour(Tint(id));
            age=elapsed; caster=hero; layer=front;
            load=1; after=1;
            opacity=.75f*Ramp(remaining*3);
            // The six blades continue orbiting the protected actor, not the cast origin.
            int frame=15-RoundToInt(PingPong(elapsed*13,9));
            GuardArt(id=="CP46-1",hero,frame,1);
        }

        private void Fracture(int count,float radius,bool fiery=false)
        {
            if(dt<0)return;
            float open=Ease(dt/.18f);
            layer=back;
            float w=radius*2.67f;
            Paint(StrokeArt.Fault,dt/.65f,at+Up*(w*.096f),Right,w,w*.8f,Alpha(fiery?Cinder:Color.white,.95f));
            for(int i=0;i<count;i++)
            {
                float a=Tau*i/count+.19f*Hash(i+salt);
                Vector2 d=Oval(a,radius*open);
                for(int j=0;j<=6;j++)
                    path[j]=at+d*(j/6f)+Normal(d)*(.12f*(Hash(i*13+j)-.5f));
                Stroke(7,.041f,Alpha(Night,.75f),hue,.93f);
                Stroke(7,.016f,hue,light,.97f);
                Vector2 basePt=at+d*.44f;
                float length=open*(.56f+.53f*Hash(salt+i))*(1-Ramp(after))*.82f;
                Vector2 peak=basePt+(Up+Oval(a,1))*length;
                Vector2 flank=Normal(peak-basePt).normalized*(length*.18f);
                Quad(basePt,basePt+flank,peak,basePt-flank,hue,light,Pearl,hue);
            }
            layer=front;
        }

        private void Ripple(float radius,int count,float delay=0)
        {
            layer=back;
            for(int i=0;i<count;i++)
            {
                float u=Clamp01((dt-delay-i*.067f)/.42f);
                if(u<=0 || u>=1)continue;
                float a=salt+i*2+age;
                float r=radius*Ease(u);
                Arc(at,r,.49f,a,Tau,.039f,1-u*u);
                Arc(at,r*.92f,.49f,-a,PI,.014f,1-u);
                Glow(at,r,r*.48f,Alpha(hue,.33f*(1-u)));
            }
            layer=front;
        }

        private void Burst(int count,float radius,float height,float delay=0)
        {
            float u=Clamp01((dt-delay)/.52f);
            if(u<=0 || u>=1)return;
            Glint(at+Up*.36f,(1-u)*(height*.52f+.29f));
            Shards(at+Up*.09f,count,radius,height,u);
            Ripple(radius,2,delay);
        }

        private void Claw(int n,float angle,float delay)
        {
            Vector2 normal=Normal(Dir(angle));
            for(int i=0;i<n;i++)
            {
                float offset=(i-(n-1)*.5f)*.225f;
                Cut(toward+normal*offset,angle,.96f,dt-delay-.019f*i,-2.38f,1.16f);
            }
        }

        private void Pillars(int n,float radius,float height,bool stone,bool fire=false)
        {
            for(int i=0;i<n;i++)
            {
                float a=Tau*i/n+salt;
                float u=Ramp((dt+.21f-.11f*Hash(salt+i))/.25f);
                Vector2 basePt=at+Oval(a,radius);
                Vector2 rise=Up*(u*height*(.73f+.27f*Sin(age*8+i))*(1-.44f*after));
                Vector2 tip=basePt+rise+Right*(stone?.13f*Cos(a):.09f*Sin(age*14+i));
                layer=Sin(a)>0 ? back:front;
                if(stone)
                {
                    Vector2 v=Right*.23f;
                    Quad(basePt-v,basePt+v,tip+v*.75f,tip-v*.75f,Night,hue,light,hue);
                    Gem(tip,Up*.15f,.18f,Gold,Pearl);
                }
                else if(fire)
                {
                    float h=rise.y*1.54f;
                    Paint(StrokeArt.Fire,Repeat(age*1.57f+i*.37f,1),basePt+Up*(.29f*h),Right,
                        .66f*h,h,Alpha(Color.white,layer==back?1:.87f));
                }
                else
                {
                    Glow(basePt+rise*.43f,.46f,rise.y,Alpha(hue,.65f));
                    Gem(basePt+rise*.47f,tip-basePt-rise*.45f,.17f,Alpha(hue,.18f),Gold);
                    Ray(basePt,tip,.075f,hue);
                }
                Glint(tip,.22f*u);
            }
            layer=front;
        }

        private void Shell(int n,float r,float turn)
        {
            Seal(at,r,n,turn,.93f);
            for(int i=0;i<n;i++)
            {
                float a=i*Tau/n+turn;
                Vector2 p=at+Oval(a,r)+Up*.13f;
                layer=Sin(a)>0?back:front;
                for(int j=0;j<=16;j++)
                {
                    float u=PI*.5f*j/16;
                    path[j]=at+(p-at)*Cos(u)+Up*(1.73f*Sin(u));
                }
                Stroke(17,.028f,Alpha(hue,.48f),light,.73f);
                Gem(p,Up*.16f,.07f,light,hue);
            }
            layer=front;
        }

        private void Disc(Vector2? live,bool redirected)
        {
            if(!live.HasValue && dt>.28f)return;
            float t=dt<0?flight:1-Clamp01(dt/.28f);
            Vector2 p=live.HasValue ? live.Value+Up*.65f :
                Vector2.Lerp(source,toward,t)+Normal(axis)*(Sin(PI*t)*(redirected?.67f:-.32f));
            layer=front;
            float size=(redirected?2.17f:1.97f)*(live.HasValue?1:1-Ramp((dt-.17f)/.11f));
            for(int i=0;i<3;i++)
            {
                float spin=(redirected?-1:1)*age*10+Tau*i/3;
                Vector2 rim=p+Dir(spin)*(size*.32f);
                Arc(p,size*.32f,1,spin-1.33f,1.33f,.053f);
                Glint(rim,.106f);
            }
            SchoolFrame(redirected?55:54,FloorToInt(Repeat(age*25,16)),p,Right,size,size);
            Arc(p,.69f,.97f,-age*9,2.93f,.027f);
            if(redirected) Bolt(caster+Up*.58f,p,.024f,.68f,FloorToInt(age*18),false);
        }
    }
}

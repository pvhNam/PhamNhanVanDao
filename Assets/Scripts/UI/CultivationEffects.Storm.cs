using PhamNhanVanDao.Core;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.UI
{
    internal sealed partial class CultivationEffects
    {
        private RawImage canopy;
        private Material skyMaterial;
        private RawImage witnesses;
        private Material cliffMaterial;
        private bool skyChecked;

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if (session != null && isActiveAndEnabled) PlaceSpirits();
        }

        protected override void OnDestroy()
        {
            if (skyMaterial) Destroy(skyMaterial);
            if (cliffMaterial) Destroy(cliffMaterial);
            if (spiritMaterial) Destroy(spiritMaterial);
            if (pixelMaterial) Destroy(pixelMaterial);
            if (mirrorMaterial) Destroy(mirrorMaterial);
            if (reflectionMaterial) Destroy(reflectionMaterial);
            if (aspectMaterial) Destroy(aspectMaterial);
            if (glyphMaterial) Destroy(glyphMaterial);
            base.OnDestroy();
        }

        private void PrepareSky()
        {
            bool active=session.Path.Major && Unfold>0;
            if (active && !skyChecked)
            {
                skyChecked=true;
                var shader=Resources.Load<Shader>("SkillTrial/RealmSky");
                var sky=Resources.Load<Texture2D>("SkillTrial/PixelFX/RealmSkyline");
                if (sky && shader && shader.isSupported)
                {
                    skyMaterial=new Material(shader);
                    MaskPlayer(skyMaterial,spirits[0].sprite);
                    canopy=UiKit.Covering("Vân hải",transform.parent).gameObject.AddComponent<RawImage>();
                    canopy.transform.SetSiblingIndex(pixelStage ? pixelStage.GetSiblingIndex() : transform.GetSiblingIndex());
                    canopy.raycastTarget=false;
                    canopy.texture=sky;
                    canopy.material=skyMaterial;
                    var near=Resources.Load<Shader>("SkillTrial/RealmWitnesses");
                    var ledges=Resources.Load<Texture2D>("SkillTrial/PixelFX/RealmWitnesses");
                    if(near && near.isSupported && ledges)
                    {
                        cliffMaterial=new Material(near);
                        witnesses=UiKit.Covering("Vọng đài",transform).gameObject.AddComponent<RawImage>();
                        witnesses.texture=ledges;
                        witnesses.material=cliffMaterial;
                        witnesses.raycastTarget=false;
                    }
                }
            }
            if (!canopy) return;
            canopy.enabled=active;
            if(witnesses) witnesses.enabled=active && session.Finale>0;
            if (!active) return;
            if (session.SpiritTrial && PrepareMirror())
            {
                if (witnesses) witnesses.enabled=false;
                return;
            }
            if (canopy.material!=skyMaterial) canopy.material=skyMaterial;
            bool trial=session.Phase==CultivationPhase.Thunder;
            float charge=trial ? session.BoltProgress : 0;
            float afterglow=session.Manifesting ? 1-SmoothStep(0,1,(Triumph-1.1f)/1.7f) :
                1-SmoothStep(0,1,Triumph/(.78f+.65f*session.Path.Intensity));
            Color hue=RealmColor(session.Path.To);
            skyMaterial.SetVector("_Hero",new Vector4(anchor.x,anchor.y,relativeHeight,session.Path.Intensity));
            skyMaterial.SetVector("_Cloud",new Vector4(time,session.Path.Major ? Unfold*afterglow : 0,charge,
                session.Flash*session.Flash*session.ImpactStrength));
            skyMaterial.SetVector("_Reveal",new Vector4(Unfold,session.BodyFocus,session.AscensionLift,
                session.Path.Major ? SmoothStep(0,1,Triumph/1.4f) : 0));
            skyMaterial.SetVector("_Tone",new Vector4(hue.r,hue.g,hue.b,session.Path.To==Realm.NguyenAnh ? 1 : 0));
            // Keep the blast epicentre locked to the moving sprite rather than the screen centre.
            float age=session.Revelation ? session.CrestAge : -10;
            float rise=session.Revelation ? Triumph : session.Impact ? -session.Flash*Cultivation.ImpactSeconds : -1;
            float finale=session.Finale;
            Vector2 source=session.Path.To switch
            {
                Realm.KetDan => GoldenSeat,
                Realm.NguyenAnh => LotusSoul,
                Realm.HoaThan => SpiritCenter+Vector2.up*(.142f*SpiritHeight),
                Realm.TrucCo => new Vector2(0,-59),
                Realm.ChanTien => GateSeat,
                Realm.LuyenHu => new Vector2(0,76),
                _ => Vector2.zero
            };
            float aspect=rectTransform.rect.width/Max(rectTransform.rect.height,1);
            float x=anchor.x+source.x*relativeHeight/(166*Max(.1f,aspect));
            float y=anchor.y+(83+source.y)*relativeHeight/166;
            float surge=trial && session.LastWave ? session.Impact ? session.Flash : charge*charge : 0;
            skyMaterial.SetVector("_Focus",new Vector4(x,y,session.SpiritTrial ? session.BodyGrowth : Return,surge));
            skyMaterial.SetVector("_Crest",new Vector4(rise,age,finale,session.Path.Major ? (int)session.Path.To : 0));
            if (witnesses && witnesses.enabled)
            {
                cliffMaterial.SetVector("_Stage",new Vector4(finale,age,session.Path.Intensity,session.BodyFocus));
                cliffMaterial.SetVector("_Light",new Vector4(hue.r,hue.g,hue.b,session.Flash*session.ImpactStrength+session.Recoil));
            }
        }

        private void FallbackClouds(Rect screen,float charge,float flash,Color element)
        {
            float force = session.Path.Intensity;
            Color cloud = Color.Lerp(Violet,element,.78f);
            var ceiling = new Vector2(heart.x,screen.yMax);
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<10;i++)
                {
                    float f = Repeat(.618f*i + time*(.023f+.01f*force),1);
                    float fall = Sin(f*PI);
                    Vector2 p = ceiling + new Vector2(side*(204+f*screen.width*.46f),
                        -(38+Noise(19+i)*104+fall*52*force+Sin(time+i)*14));
                    float r = (100+133*Noise(i+38)+70*force)*unit;
                    Band(p,0,r,.48f,Alpha(cloud,fall*(.10f+charge*.15f+flash*.28f)),Alpha(cloud,0),24);
                    p.y += 45*unit;
                    Band(p,0,r,.52f,Alpha(new Color(.013f,.015f,.06f),.57f*fall),Alpha(cloud,0),24);
                }
            }
        }

        private void StormFront(Rect screen,float charge,float flash,Color element)
        {
            float force = session.Path.Intensity;
            float final = session.LastWave ? 1 : 0;
            if (!canopy) FallbackClouds(screen,charge,flash,element);
            // Updraft of stones, growing in size near the final wave.
            for(int i=0;i<12+(int)(58*force);i++)
            {
                float a = Repeat(Noise(i+271) + time*(.15f+.19f*Noise(i)+.14f*force),1);
                float x = (i%2==0 ? -1 : 1) * (128+487*Noise(i+235)+19*Sin(time+i));
                Vector2 p = feet+new Vector2(x,-202+a*576)*unit;
                float r = unit*(1.4f+(5+final*2)*force)*Sin(a*PI)*(.4f+Noise(i+123));
                Vector2 u = Point(time*1.9f+i,r);
                Vector2 v = Vector2.Perpendicular(u)*.52f;
                Color rim = Alpha(element, .48f+.46f*flash);
                Quad(p-u,p+v,p+u,p-v,UiKit.Ink,rim,rim,UiKit.Ink);
                Streak(p-u,p+v,1.25f,Alpha(Ice,.5f*Sin(a*PI)));
            }
            if (flash>0) Band(heart,0,screen.size.magnitude,1,Alpha(Ice,flash*(.035f+.065f*force)),Alpha(element,0),36);
        }

        private void Thunder(Rect screen,float charge,float flash,Color element)
        {
            float force = session.Path.Intensity;
            float final = session.LastWave ? 1 : 0;
            float progress = (float)session.CurrentWave/session.Path.Bolts;
            int tier = (int)session.Path.To;
            int seed = 241*session.CurrentWave+29*tier;
            // Fixed leaders grow along their future strike path. Only the fine branches flicker.
            int streams = 1+RoundToInt((tier-1)*(.56f+.44f*progress));
            float side = session.CurrentWave%2==0 ? 1 : -1;
            float y = session.Guarded ? 112 : 63;
            var hit = heart+Vector2.up*y*unit;
            Color aura = Color.Lerp(element,Ice,.16f);
            float strength = .34f + .52f*force + .14f*progress;
            // Thin leaders point at the guard before the main PixelFX stroke makes contact.
            float width = unit*(1.3f+3.5f*strength+final*(1+2*force));
            float glow = session.Impact ? Sqrt(flash) : charge*.91f;
            for(int i=streams-1;i>=0;i--)
            {
                int rank = i/2;
                float direction = (i%2==0 ? side : -side);
                float gap = 240+Min(screen.width*.29f,390)*((rank+.2f+Noise(seed+i)*.48f)/Ceil(streams*.5f));
                var from = new Vector2(heart.x+direction*gap, screen.yMax + 35 - rank*32f);
                if (canopy)
                {
                    float x=(129+141*force)*(.51f+.26f*rank+.18f*Noise(i+seed));
                    from=heart+new Vector2(direction*x,244+rank*11-32*Noise(seed+31*i))*unit;
                    // Later trials also strike from the rift, the twin spirits and the rim of the sword array.
                    if (i>=2 && session.Path.To==Realm.LuyenHu)
                        from=At(direction*232,direction*Sin(time*1.47f)*38);
                    if (i>=4 && session.Path.To==Realm.HopThe)
                        from=heart+TwinSoul((int)direction)*unit;
                    if (i>=4 && tier>=8)
                        from=At(direction*(387+81*(rank-2)),148-63*(rank-2));
                    if (tier==9 && i==0) from=At(0,269);
                }
                float angle = direction*(.27f+.21f*rank);
                if (tier==9 && i==0) angle=0;
                if (tier>=6 && i>=4) angle=direction*(1.16f+.24f*(rank-2));
                var end = hit;
                if(session.Guarded)
                    end = heart+new Vector2(Sin(angle),Cos(angle))*112*unit;
                else end.x += (i==0 ? 0 : direction*Noise(i)*19)*unit;
                float reveal = session.Impact ? 1 : .90f*InverseLerp(.036f*i,1,charge);
                if (reveal<=0) continue;
                float w = width*(i==0 ? 1 : i==1 ? .78f : .42f-.028f*rank);
                float focus = i<2 ? .85f : .63f;
                if (tier>=8 && i>=4)
                {
                    // Return strokes propagate from the tips all the way to the ground.
                    float surge=InverseLerp(.51f,1,charge);
                    var earth=At(direction*(337+91*(rank-2)),-146);
                    Arc(from,earth,seed+141*i,surge,glow*.78f,w*.77f,aura,tier-3);
                    if (session.Impact) Glow(earth,87,.39f,element,glow);
                }
                Arc(from,end,seed+73*i,reveal,glow*focus,w*(session.Impact ? 1 : .46f),aura,tier);
            }
            if(!session.Impact) return;

            float age=1-session.Flash;
            Band(hit,0,unit*(79+78*strength),.82f,Alpha(Color.white,flash),Alpha(element,0),48);
            Spark(hit,unit*glow*(21+32*strength),Alpha(Color.white,glow));
            float shock = 1-session.Flash*session.Flash;
            float blast = unit*(183+186*strength+final*88);
            for(int i=0;i<5+tier*2;i++)
            {
                float a = Noise(i+seed)*Turn;
                float speed = .26f+Noise(i+13)*.74f;
                var dir = Point(a,1,.68f);
                Vector2 p = hit+dir*(21+blast*speed*shock);
                p.y-=210*age*age;
                if (Abs(p.x-heart.x)<60*unit && p.y<hit.y) continue;
                Streak(p,p+dir*(glow*speed*78),unit*(1+3*speed),Alpha(i%2==0 ? Ice : element,glow));
            }
            if (tier>=6)
            {
                for (int i=0;i<6;i++)
                {
                    Vector2 at = feet+new Vector2((i%2==0?1:-1)*(69+62*(i/2)),0)*unit;
                    Vector2 to = at+new Vector2((i%2==0?1:-1)*blast*.58f,(-30+85*(Noise(i+61)-.5f))*unit);
                    Arc(at,to,seed+7*i,Min(1,.45f+age*3),glow,.28f*width,aura,1);
                }
            }
        }

        private void Arc(Vector2 from,Vector2 to,int seed,float reveal,float alpha,float width,Color aura,int tier)
        {
            if (reveal<=0 || alpha<=0) return;
            Vector2 axis = to-from;
            Vector2 normal = Vector2.Perpendicular(axis.normalized);
            int n = tier<=2 ? 16 : 22;
            float scale = Min(1,axis.magnitude/400)*unit;
            Vector2 prev = from;
            Color core = Color.Lerp(aura,Color.white,.78f);
            for(int i=1;i<=n;i++)
            {
                float t = i/(float)n;
                Vector2 p = from+axis*t+normal*((Noise(seed+i)-.5f)*(51+4*tier)*Sin(t*PI)*scale);
                float limit=Clamp01(reveal*n-i+1);
                p=Vector2.Lerp(prev,p,limit);
                Streak(prev,p,width*5.7f,Alpha(aura,.14f*alpha));
                Streak(prev,p,width*2.15f,Alpha(aura,.71f*alpha));
                Streak(prev,p,width,Alpha(core,alpha));
                if (i%4==2 && limit==1)
                {
                    Vector2 twig=p;
                    float dir = i%8==2 ? 1 : -1;
                    int jitter = (int)(time*9);
                    int splits=3+tier/2;
                    for(int j=0;j<splits;j++)
                    {
                        float f = 1-(float)j/splits;
                        var tail=twig+new Vector2(dir*(Noise(seed+i-j+jitter)*38-6),-22*Noise(seed+i+j))*scale;
                        Streak(twig,tail,(width*.29f+1)*f,Alpha(core,alpha*f));
                        twig=tail;
                    }
                }
                prev=p;
                if (limit<1) break;
            }
            if(reveal<1 && width>1.4f)
            {
                Band(prev,0,54*unit,1,Alpha(aura,.78f*alpha),Alpha(aura,0),24);
                Spark(prev,12*unit*alpha,Alpha(Color.white,alpha));
            }
        }
    }
}

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using PhamNhanVanDao.World;

namespace PhamNhanVanDao.SkillTrial
{
    internal sealed partial class ThanhQuang
    {
        // Run with -batchmode -executeMethod PhamNhanVanDao.SkillTrial.ThanhQuang.CheckRuneArt.
        // No scene load, player controller, saved game or test account is required.
        public static void CheckRuneArt()
        {
            if(!Application.isBatchMode) throw new InvalidOperationException("Batch test only");
            var tex=Resources.Load<Texture2D>("SkillTrial/PixelFX/ThanhQuangFrames");
            var shader=Resources.Load<Shader>("SkillTrial/ThanhQuang");
            if(!tex || tex.width!=AtlasSize || tex.height!=AtlasSize ||
               tex.filterMode!=FilterMode.Point || tex.mipmapCount!=1 || !shader || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException($"Check ThanhQuang atlas and shader import: {tex}, {shader}");
            int moves=0, samples=0, largest=0;
            var uv=new List<Vector2>();
            foreach(bool canvas in new[]{false,true})
            {
                var root=new GameObject("Rune motion test",typeof(RectTransform));
                var frame=(RectTransform)root.transform;
                frame.sizeDelta=new Vector2(1280,720);
                var actor=new GameObject("Actor",typeof(RectTransform)).transform;
                var label=new GameObject("HUD",typeof(RectTransform)).transform;
                actor.SetParent(frame,false);
                label.SetParent(frame,false);
                var fx=canvas ? new ThanhQuang(frame,actor,label) : new ThanhQuang(frame);
                try
                {
                    foreach(var skill in SectArts.Catalog.skills)
                    {
                        if(skill.group!="rune") continue;
                        moves++;
                        float hit=skill.id switch {"CP43-2"=>SealIgnition,EmperorId=>EmperorFall,_=>.42f};
                        float duration=hit+Mathf.Max(.55f,RuneRecovery(skill.id));
                        int phase=0, brands=0, fiery=0;
                        bool dragon=false,sword=false;
                        for(int i=1;i<=80;i++)
                        {
                            float time=duration*i/81;
                            Vector2 origin=canvas?Vector2.zero:new Vector2(-34,67);
                            Vector2 target=origin+Vector2.right*3.75f;
                            fx.Clear();
                            if(time>=hit && skill.id==EmperorId)fx.Field(skill,target,skill.radius,time);
                            fx.Cast(skill,origin,origin,target,Vector2.right,time,hit,hit,duration);
                            brands=fiery=0;
                            dragon=sword=false;
                            fx.Submit();
                            samples++;
                            Inspect(fx.back);
                            Inspect(fx.front);
                            if(skill.id!=EmperorId)
                            {
                                if(dragon||sword||fiery>=StormBlades)
                                    throw new InvalidOperationException("Emperor art used by "+skill.id);
                                continue;
                            }
                            // Prove that one uninterrupted CP45-2 contains every beat in order.
                            if(phase==0 && brands>0 && brands<=SealLetters+InnerLetters && time<ColumnsStart && !dragon)phase++;
                            else if(phase==1 && brands>SealLetters+InnerLetters && time<DragonRise && !dragon)phase++;
                            else if(phase==2 && dragon && time>=BreathContact && fiery==0)phase++;
                            else if(phase==3 && time>VortexStart && fiery==StormBlades)phase++;
                            else if(phase==4 && time>RainStart && fiery>0 && fiery<StormBlades && sword)phase++;
                            else if(phase==5 && time<hit && sword && fiery==0)phase++;
                            else if(phase==6 && time>=hit+.46f)
                            {
                                CheckBreakers(fx,canvas,target,time-hit);
                                phase++;
                            }
                        }
                        if(skill.id==EmperorId)
                        {
                            if(phase!=7)throw new InvalidOperationException($"Emperor sequence stopped at {phase}");
                            CheckEdict(skill,frame,canvas);
                            CheckLetterTurn(fx,skill,canvas,duration);
                            CheckDragonFlight(fx,skill,canvas,duration);
                            if(!canvas) CheckEmperorDamage(skill);
                            CheckSwordContact(fx,skill,canvas,duration);
                        }
                        void Inspect(Layer pass)
                        {
                            if(pass.Pen.currentVertCount==0)return;
                            var mesh=pass.Mesh;
                            if(!float.IsFinite(mesh.bounds.size.sqrMagnitude)||mesh.vertexCount>=65000)
                                throw new InvalidOperationException("Invalid mesh "+skill.id);
                            largest=Math.Max(largest,mesh.vertexCount);
                            mesh.GetUVs(0,uv);
                            for(int j=0;j<uv.Count;j++)
                            {
                                var v=uv[j];
                                if(!(v.x>=0&&v.x<=1&&v.y>=0&&v.y<=1))
                                    throw new InvalidOperationException("Invalid UV "+skill.id);
                                // TileUV emits bottom-left, top-left, top-right, bottom-right.
                                // Count a sprite at its top-left vertex once, never a shared edge.
                                if(j==0 || j+1>=uv.Count || uv[j-1].y>=v.y || uv[j+1].x<=v.x)continue;
                                float x=v.x*AtlasSize,y=(1-v.y)*AtlasSize;
                                if(x<1536 && y>=2048 && y<3584)
                                {
                                    if(x%DragonCell!=0 || (y-2048)%DragonCell!=0)
                                        throw new InvalidOperationException("Off-grid dragon cel");
                                    dragon=true;
                                }
                                sword|=x==3328 && (1-uv[j-1].y)*AtlasSize==4027 &&
                                        (uv[j+1].x-v.x)*AtlasSize==443;
                                if(y!=3584)continue;
                                if(x<2048)brands++;
                                if(x==3840)fiery++;
                            }
                        }
                    }
                }
                finally
                {
                    fx.back.Pen.Dispose();
                    fx.front.Pen.Dispose();
                    UnityEngine.Object.DestroyImmediate(root);
                    UnityEngine.Object.DestroyImmediate(fx.back.Mesh);
                    UnityEngine.Object.DestroyImmediate(fx.front.Mesh);
                    if(fx.ink)UnityEngine.Object.DestroyImmediate(fx.ink);
                }
            }
            if(moves!=20)throw new InvalidOperationException("Expected ten Huyen Van moves per renderer");
            Debug.Log($"Huyen Van verified: {tex.width}px {tex.filterMode}, {samples} samples, peak {largest} vertices, {DragonFrames} dragon poses and {StormBlades} diving swords, world + canvas");
        }

        private static void CheckBreakers(ThanhQuang fx,bool canvas,Vector2 target,float elapsed)
        {
            var vertices=new List<Vector3>();
            float scale=canvas?TrialState.PixelsPerMetre:1;
            int found=0;
            foreach(var layer in new[]{fx.back,fx.front})
            {
                layer.Mesh.GetVertices(vertices);
                for(int j=0;j<7;j++)
                {
                    float travel=Ease(BreakerPhase(j,elapsed-.058f));
                    var point=target+BreakerPoint(j,travel);
                    foreach(Vector2 vertex in vertices)
                    {
                        if((vertex/scale-point).sqrMagnitude>.000016f)continue;
                        found|=1<<j;
                        break;
                    }
                }
            }
            if(found!=127)throw new InvalidOperationException("Missing shock front, mask "+found);
        }

        private static void CheckLetterTurn(ThanhQuang fx,TrialSkill skill,bool canvas,float duration)
        {
            float scale=canvas?TrialState.PixelsPerMetre:1;
            float radius=Mathf.Min(3.83f,fx.RoomAbove(Vector2.zero)*.9f);
            var uv=new List<Vector2>();
            var points=new List<Vector3>();
            // The first floor glyph is behind the character. The corresponding
            // upright glyph traverses the near arc throughout this interval.
            float FirstX(Layer layer)
            {
                layer.Mesh.GetUVs(0,uv);
                layer.Mesh.GetVertices(points);
                for(int k=1;k+2<uv.Count;k++)
                    if(uv[k].x==0 && (1-uv[k].y)*AtlasSize==3584 && uv[k-1].y<uv[k].y)
                        return (points[k].x+points[k+2].x)*.5f/scale;
                throw new InvalidOperationException("Missing rotating glyph");
            }
            for(int j=0;j<=30;j++)
            {
                float t=1.38f+j*.05f,turn=SealTurn(t);
                fx.Clear();
                fx.Cast(skill,Vector2.zero,Vector2.zero,Vector2.right*6,Vector2.right,t,EmperorFall,EmperorFall,duration);
                fx.Submit();
                if(Mathf.Abs(FirstX(fx.back)-radius*1.217f*Mathf.Cos(turn))>.01f ||
                   Mathf.Abs(FirstX(fx.front)-radius*Mathf.Cos(turn*ScrollSpeed))>.01f)
                    throw new InvalidOperationException("Letter orbit is out of sync");
            }
            float rate=(SealTurn(2.88f)-SealTurn(1.38f))/1.5f;
            if(rate<.6f || rate>1.25f)throw new InvalidOperationException("Unexpected seal velocity");
        }

        private static void CheckEmperorDamage(TrialSkill skill)
        {
            // Replay a whole cast, including a hitch that crosses all sword impacts.
            foreach(int fps in new[]{120,30,7,0})
            {
                int cursor=0, fire=0;
                float power=0, previous=0;
                var blades=new HashSet<int>();
                for(int frame=0;;frame++)
                {
                    float t=fps==0?EmperorFall:SkillTempo.FromSeconds((float)frame/fps);
                    while(EmperorDamage.TryNext(t,ref cursor,out var contact))
                    {
                        if(contact.At<previous || contact.At>t || contact.At>=EmperorFall ||
                            new Vector2(contact.X,contact.Y).magnitude>contact.Radius)
                            throw new InvalidOperationException("Emperor contact out of sequence or missed centre");
                        previous=contact.At;
                        int i=contact.Blade;
                        float hit=EmperorDamage.PowerAt(skill.power,cursor-1);
                        if(i<0)
                        {
                            fire++;
                            if(contact.At<BreathContact || contact.At>=BreathStop || hit!=24)
                                throw new InvalidOperationException("Long breath damage outside the flame");
                        }
                        else
                        {
                            if(!blades.Add(i)) throw new InvalidOperationException("Duplicate blade "+i);
                            float arrival=LaunchAt(i)+DiveTime(i);
                            if(Mathf.Abs(contact.At-arrival)>.000001f || hit!=3)
                                throw new InvalidOperationException($"Blade {i} at {contact.At:R} vs {arrival:R}, power {hit}");
                        }
                        power+=hit;
                    }
                    if(t>=EmperorFall) break;
                }
                if(fire!=5 || blades.Count!=StormBlades || power!=624 ||
                    power+EmperorDamage.PowerAt(skill.power,cursor)!=skill.power ||
                    EmperorDamage.PowerAt(skill.power,cursor+1)!=95)
                    throw new InvalidOperationException("Emperor damage changed at "+fps+" fps");
            }
        }

        private static void CheckDragonFlight(ThanhQuang fx,TrialSkill skill,bool canvas,float duration)
        {
            Vector2 origin=canvas?Vector2.zero:new Vector2(-31,63);
            float scale=canvas?TrialState.PixelsPerMetre:1;
            var uv=new List<Vector2>();
            var points=new List<Vector3>();
            var tiles=new HashSet<(int,int)>();
            for(int i=0;i<DragonFrames;i++)
            {
                DragonTile(i,out int x,out int y);
                if(x<0||y<0||x+DragonSize(i)>AtlasSize||y+DragonSize(i)>AtlasSize||!tiles.Add((x,y)))
                    throw new InvalidOperationException("Invalid Kim Long tile "+i);
            }
            foreach(var offset in new[]{Vector2.right*5,Vector2.left*5,Vector2.up*.47f})
            {
                Vector2 goal=origin+offset;
                Vector2 previous=default;
                float unit=0,rotation=0;
                Vector2 radial=default;

                for(int i=0;i<DragonFrames;i++)
                {
                    float time=DragonRise+(i+.5f)/DragonRate;
                    fx.Clear();
                    fx.Cast(skill,origin,origin,goal,offset.normalized,time,EmperorFall,EmperorFall,duration);
                    fx.Submit();
                    fx.back.Mesh.GetUVs(0,uv);
                    fx.back.Mesh.GetVertices(points);
                    int count=0;
                    Vector2 mouth=default;
                    DragonTile(i,out int cellX,out int cellY);
                    for(int k=1;k+2<uv.Count;k++)
                    {
                        var x=uv[k].x*AtlasSize;
                        var y=(1-uv[k].y)*AtlasSize;
                        if(uv[k-1].y>=uv[k].y || (uv[k+1].x-uv[k].x)*AtlasSize!=DragonSize(i) ||
                           (uv[k].y-uv[k-1].y)*AtlasSize!=DragonSize(i))continue;
                        if(x!=cellX || y!=cellY)
                            throw new InvalidOperationException("Out-of-order dragon cel "+i);
                        count++;
                        Vector2 tl=points[k],tr=points[k+1],bl=points[k-1];
                        if((tr.x>tl.x)!=(offset.x>=0))
                            throw new InvalidOperationException("Kim Long facing away from target");
                        Vector2 centre=(tr+bl)*(.5f/scale)-origin;
                        float width=(tr-tl).magnitude/scale;
                        if(i==0)unit=width/240;
                        if(unit<=0 || Mathf.Abs(width-240*unit)>.001f ||
                           Mathf.Abs((tl-bl).magnitude/scale-width)>.001f)
                            throw new InvalidOperationException("Dragon scale changed at "+i);
                        if(i>0 && (centre-previous).magnitude>3.6f*unit)
                            throw new InvalidOperationException("Dragon path jumps at "+i);
                        previous=centre;
                        // Track the actual muzzle in the art through ascent,
                        // bank, dive and recovery, independently of the crop.
                        Vector2 Socket(float xPixel,float yPixel)=>
                            (tl+(tr-tl)*(xPixel/DragonCell)+(bl-tl)*(yPixel/DragonCell))/scale;
                        void CheckJaw(float px,float py,float forward,float up)
                        {
                            float sign=offset.x<0?-1:1;
                            var expected=origin+new Vector2(forward*sign,up)*unit;
                            // The centre snaps to the nearest subpixel on both axes.
                            if((Socket(px,py)-expected).magnitude>1f/DragonGrid)
                                throw new InvalidOperationException("Dragon jaw off course at "+i);
                        }
                        if(i==0)CheckJaw(77.472f,155.026f,-34.391f,12.217f);
                        if(i==10)CheckJaw(51.865f,103.415f,-71.169f,76.732f);
                        if(i==27)CheckJaw(120.000f,58.059f,26.000f,133.427f);
                        if(i==44)CheckJaw(144.800f,113.896f,69.000f,63.630f);
                        if(i==61)CheckJaw(96.000f,145.243f,-4.000f,24.446f);
                        if(i==78)CheckJaw(49.677f,106.615f,-74.098f,81.613f);
                        if(i==106)CheckJaw(148,87,offset.x==0?0:39,110.25f);
                        // The neck encircles the casting point once before the jet.
                        if(i>=10 && i<=78)
                        {
                            var next=(fx.DragonCrest(i,unit)-origin)/unit-Vector2.up*85;
                            if(i>10)rotation+=Vector2.SignedAngle(radial,next);
                            radial=next;
                            if(i==78 && (Mathf.Abs(Mathf.Abs(rotation)-360)>22 || time>=Exhale))
                                throw new InvalidOperationException("Expected a single circuit "+rotation);
                        }
                        mouth=Socket(148,87);
                    }
                    if(count!=1)throw new InvalidOperationException("Expected one dragon on frame "+i);
                    if(time<BreathContact || time>=BreathStop-.018f)continue;
                    // Centre samples of the first and last rows of the fire mesh.
                    int found=0;
                    foreach(Vector3 p in points)
                    {
                        var q=(Vector2)p/scale;
                        if((q-mouth).sqrMagnitude<.000025f)found|=1;
                        if((q-goal-Vector2.up*.42f).sqrMagnitude<.000025f)found|=2;
                    }
                    if(found!=3)throw new InvalidOperationException("Detached dragon breath on frame "+i);
                }
                var full=fx.FunnelAt(RainStart);
                var rising=fx.FunnelAt(VortexStart+.2f);
                if(full.root.x!=origin.x || full.root.y<=origin.y || full.wide<=rising.wide*1.4f)
                    throw new InvalidOperationException("Storm did not expand above summoner");
                if(EmperorPressure(BreathContact+.2f)<=0 || EmperorPressure(BreathContact-.01f)!=0 ||
                    EmperorPressure(EmperorFall)!=0)
                    throw new InvalidOperationException("Wrong breath recoil timing");
                float lastSword=float.NegativeInfinity;
                var launches=new HashSet<float>();
                for(int j=0;j<StormBlades;j++)
                {
                    float launch=LaunchAt(j),arrival=launch+DiveTime(j);
                    launches.Add(launch);
                    var point=fx.StormPoint(fx.FunnelAt(arrival),j,out _,out _,out _);
                    if((point-fx.RainPoint(j)).sqrMagnitude>.00001f || (point-goal).magnitude>1.31f)
                        throw new InvalidOperationException("Sword rain missed the target "+j);
                    if(j%7==0 && EmperorPressure(arrival+.032f)<.8f)
                        throw new InvalidOperationException("Golden sword missed its reaction");
                    lastSword=Mathf.Max(lastSword,arrival);
                }
                if(launches.Count!=StormBlades || lastSword>EmperorFall || lastSword<=BladeReveal)
                    throw new InvalidOperationException("Incorrect sword rain timing");
            }
        }

        private static void CheckEdict(TrialSkill skill,RectTransform owner,bool compact)
        {
            var shader=Resources.Load<Shader>("SkillTrial/ImperialEdict");
            if(!shader || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException("ImperialEdict shader missing or failed to compile");
            var mountain=new MountainForm();
            UltimateSequence At(float age)=>new(false,mountain,false,age,skill);
            var start=At(.52f);
            if(!start.Emperor || !start.Visible || start.Portrait>=1 || start.Finishing ||
                At(DragonRise+.5f).Visible || !At(EmperorFall-.62f).Finishing ||
                At(EmperorFall).Contact!=0 || At(EmperorFall+.56f).Visible)
                throw new InvalidOperationException("Wrong emperor portrait or impact clock");

            var view=new UltimateCinematic(compact);
            view.Draw(owner,start,compact?owner:null);
            var plate=owner.Find("Uy thế tuyệt kỹ/Huyền Văn • Long ấn").GetComponent<UnityEngine.UI.RawImage>();
            var material=plate.material;
            bool gpu=SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null;
            if(!plate.isActiveAndEnabled || !plate.texture || !Resources.Load<Texture2D>("SkillTrial/PixelFX/ImperialDragon") ||
               !Resources.Load<Texture2D>("SkillTrial/PixelFX/ScriptureWheel") ||
               (gpu && (material.shader!=shader || !material.GetTexture("_DragonTex") ||
                        !material.GetTexture("_WheelTex") || !Mathf.Approximately(material.GetFloat("_Phase"),start.Portrait))))
                throw new InvalidOperationException("Emperor portrait was not bound");
            view.Draw(owner,At(DragonRise+.5f),compact?owner:null);
            if(plate.isActiveAndEnabled)throw new InvalidOperationException("Cut-in covered dragon flight");
            view.Draw(owner,At(EmperorFall),compact?owner:null);
            if(plate.isActiveAndEnabled || !plate.transform.parent.gameObject.activeInHierarchy)
                throw new InvalidOperationException("Expected only impact overlay at sword contact");
            view.Draw(owner,start,compact?owner:null);
            view.Draw(owner,new UltimateSequence(false,mountain,false,0),compact?owner:null);
            if(plate.isActiveAndEnabled)throw new InvalidOperationException("Cut-in survived cast cancellation");
            if(material.shader==shader)UnityEngine.Object.DestroyImmediate(material);
            UnityEngine.Object.DestroyImmediate(plate.transform.parent.gameObject);
        }

        private static void CheckSwordContact(ThanhQuang fx,TrialSkill skill,bool canvas,float duration)
        {
            var origin=canvas ? Vector2.zero : new Vector2(-31,63);
            float scale=canvas ? TrialState.PixelsPerMetre : 1;
            var uv=new List<Vector2>();
            var points=new List<Vector3>();
            foreach(var offset in new[]{Vector2.right*4,Vector2.left*4,Vector2.up*.47f})
            {
                var target=origin+offset;
                float previous=float.PositiveInfinity;
                int lastRows=0;
                for(int i=-114;i<=0;i++)
                {
                    fx.Clear();
                    fx.Cast(skill,origin,origin,target,offset.normalized,EmperorFall+i/60f,EmperorFall,EmperorFall,duration);
                    fx.Submit();
                    fx.front.Mesh.GetUVs(0,uv);
                    fx.front.Mesh.GetVertices(points);
                    int blades=0;
                    for(int k=1;k+2<uv.Count;k++)
                    {
                        if(uv[k].x*AtlasSize!=3328 || (1-uv[k-1].y)*AtlasSize!=4027 ||
                            (uv[k+1].x-uv[k].x)*AtlasSize!=443 || uv[k-1].y>=uv[k].y)continue;
                        blades++;
                        Vector2 tl=points[k],tr=points[k+1],bl=points[k-1];
                        int rows=Mathf.RoundToInt((uv[k].y-uv[k-1].y)*AtlasSize);
                        float aspect=(tr-tl).magnitude/(bl-tl).magnitude*(rows/443f);
                        if(Mathf.Abs(aspect-.254f)>.035f || rows<lastRows || rows>443 || (i>=-20 && rows!=443))
                            throw new InvalidOperationException("Distorted emperor sword");
                        lastRows=rows;
                        Vector2 tip=(tl+(tr-tl)*(222f/443f)+(bl-tl)*(1-7f/rows))/scale;
                        var delta=tip-target;
                        if(i==-114 && (rows>=100 || delta.y<.68f*Mathf.Min(7.5f,fx.RoomAbove(target)-.29f)))
                            throw new InvalidOperationException("Missing sword point at the cloud break");
                        if(Mathf.Abs(delta.x)>.01f || delta.y>previous+.01f || delta.y<-.01f ||
                            (i==0 && Mathf.Abs(delta.y)>.01f))
                            throw new InvalidOperationException($"Sword missed at {i} with offset {delta}");
                        previous=delta.y;
                    }
                    if(i==-89)
                    {
                        int clouds=0;
                        for(int k=1;k+1<uv.Count;k++)
                            if(uv[k].x*AtlasSize>=2560 && uv[k].x*AtlasSize<3328 &&
                               (1-uv[k].y)*AtlasSize==3840 && (uv[k+1].x-uv[k].x)*AtlasSize==256)clouds++;
                        if(clouds!=4)throw new InvalidOperationException("Missing foreground clouds");
                    }
                    if(i==-60 && (lastRows<210 || lastRows>420))
                        throw new InvalidOperationException("Blade should still be emerging at mid-descent");
                    if(blades!=1)throw new InvalidOperationException("Expected one descending emperor sword");
                }
            }
        }
    }
}
#endif

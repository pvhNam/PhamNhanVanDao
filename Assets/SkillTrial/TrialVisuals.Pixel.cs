using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.SkillTrial
{
    internal sealed partial class TrialVisuals
    {
        [Serializable] private sealed class Sheet
        {
            public string name, skill, family;
            public int grid, w, h, x, y;
            public float duration;
        }
        [Serializable] private sealed class Library { public Sheet[] clips; }
        private readonly Dictionary<string, Sheet> sheets = new();

        public void LoadPixelBook(TrialSkill[] skills)
        {
            var data = Resources.Load<TextAsset>("SkillTrial/PixelFX/clips");
            var names = new HashSet<string>();
            foreach (var item in JsonUtility.FromJson<Library>(data.text).clips)
            {
                if (!names.Add(item.name)) throw new InvalidOperationException("Trùng hiệu ứng " + item.name);
                sheets.Add(item.skill, item);
            }
            foreach (var skill in skills)
                if (!sheets.ContainsKey(skill.id)) throw new InvalidOperationException("Thiếu hiệu ứng " + skill.id);
        }

        // Anchor the authored point on the actor, including off-centre mirrored attacks.
        public void Pixel(string id, Vector2 at, float start, float size = 1f, bool flip = false,
            Vector2? ray = null, float duration = 0, Vector2? end = null)
        {
            var s = sheets[id];
            float scale = Mathf.Min(2.65f, Mathf.Min(428f/s.w, 382f/s.h)) * size;
            float life = duration > 0 ? duration : s.name switch
            {
                "sword-rain" => 2.6f, "resurrection" => 2.55f, "flame-pillar" => 2.45f,
                "lightning-strike" => 1.65f, "ice-spikes" => 1.36f,
                "dagger-flurry" => 1.06f, "heavy-cleave" => .74f,
                _ => Mathf.Clamp(s.duration * .57f, .37f, 1.72f)
            };
            // Contact positions measured inside the unscaled PixelFX cells.
            float contactX=s.name switch
            {
                "double-slash"=>34, "uppercut"=>17, "heavy-cleave"=>29,
                "sword-slash"=>37, "thrust"=>70, "dagger-flurry"=>37, "spin-slash"=>42, _=>0
            };
            at.x-=contactX*scale*(flip?-1:1);
            if(s.name=="uppercut") at.y-=22;
            float angle = 0, sx=scale;
            if (ray.HasValue)
            {
                Vector2 d=ray.Value;
                flip=d.x<0;
                angle=Mathf.Atan2(d.y,Mathf.Abs(d.x))*Mathf.Rad2Deg*(flip?-1:1);
                float reach=s.name=="arcane-beam" ? 183 : s.name=="ice-spikes" ? 172 : 152;
                sx=Mathf.Max(.45f,d.magnitude/reach);
            }
            if (s.name is "sunburst" or "eclipse" or "zap-hit" or "feather-burst" or "bird" or "butterfly")
                at += Vector2.up * 62;
            var offset=new Vector2((s.w*.5f-s.x)*(flip?-sx:sx), (s.y-s.h*.5f)*scale);
            if(ray.HasValue)
            {
                float lift=s.name=="ice-spikes" ? 0 : 23*scale;
                offset=(Vector2)(Quaternion.Euler(0,0,angle)*(offset-Vector2.up*lift))+Vector2.up*lift;
            }
            Spawn("PixelFX/"+s.name,at+offset,(end??at)+offset,s.w*sx,s.h*scale,Color.white,start,life,
                angle,sheetGrid:s.grid,mirror:flip);
        }
    }

    public sealed partial class SkillTrialArena
    {
        private RawImage fieldCue, markCue, runeCue, guardCue, discCue, gateCue, echoCue, innerSeal;
        private RawImage avatarCue, palmCue, awakeningCue;
        private readonly UltimateCinematic cinematic = new(compact:true);
        private void OnDestroy()
        {
            storm.Dispose();
            cinematic.Dispose();
        }
        private PixelVolley flying;
        private void BuildPixelCues()
        {
            awakeningCue=Actor("Linh khí khai chiêu","PixelFX/"+UltimateSequence.Lotus,420,420);
            awakeningCue.rectTransform.pivot=new Vector2(.5f,1-UltimateSequence.Feet/256f);
            awakeningCue.enabled=false;
            avatarCue=Actor("Pháp Tướng","PixelFX/"+MountainArt.Body,365,365);
            avatarCue.rectTransform.pivot=new Vector2(.5f,1-MountainArt.Feet/(float)MountainArt.CellSize);
            avatarCue.enabled=false;
            visuals.LoadPixelBook(catalog.skills);
            fieldCue=Actor("Phạm vi trận","PixelFX/Reticle",1,1);
            markCue=Actor("Mốc","PixelFX/HaloDisc",60,35);
            runeCue=Actor("Ấn","PixelFX/HaloDisc",42,42);
            guardCue=Actor("Hộ thể","PixelFX/Reticle",123,155);
            discCue=Actor("Phi hoàn","PixelFX/HaloDisc",80,80);
            gateCue=Actor("Vạn kiếm","PixelFX/MyriadSeal",330,506);
            innerSeal=Actor("Kiếm tâm","PixelFX/Gate",168,168);
            var batch=new GameObject($"Vạn kiếm · {TrialRelics.Count}",typeof(RectTransform),typeof(PixelVolley));
            flying=batch.GetComponent<PixelVolley>();
            flying.rectTransform.SetParent(gateCue.transform.parent,false);
            flying.rectTransform.sizeDelta=new Vector2(1440,810);
            flying.raycastTarget=false;
            flying.texture=visuals.Texture("PixelFX/MyriadJian");
            flying.enabled=false;
            echoCue=Actor("Kiếm ảnh","PixelFX/SpiritBlade",127,20);
        }

        private static void Cue(RawImage image, bool visible, Vector2 pos, float angle, Color tint)
        {
            image.enabled=visible;
            if(!visible) return;
            image.color=tint;
            image.rectTransform.anchoredPosition=pos;
            image.rectTransform.localRotation=Quaternion.Euler(0,0,angle);
        }

        private void UpdatePixelCues()
        {
            var mountain=state.Mountain;
            bool palm=form==ArtForm.Mountain && Now<recovery;
            float phase=palm ? Mathf.Clamp01((Now-swingAt)/mountain.Length) : 0;
            var grid=new Vector2Int(MountainArt.Grid,MountainArt.Grid);
            avatarCue.enabled=mountain.Active;
            palmCue.enabled=palm;
            if(avatarCue.enabled)
            {
                avatarCue.uvRect=TrialVisuals.Tile(mountain.AvatarCell(phase),grid);
                avatarCue.color=new Color(1,1,1,Mathf.Min(1,mountain.Remaining*3));
                avatarCue.rectTransform.anchoredPosition=player+Vector2.up*8;
                avatarCue.rectTransform.sizeDelta=Vector2.one*Mathf.Min(365*mountain.AvatarScale,(arena.rect.height*.5f-player.y-8)*1.15f);
            }
            if(palm)
            {
                int count=grid.x*grid.y;
                palmCue.uvRect=TrialVisuals.Tile(Mathf.Min(count-1,Mathf.FloorToInt(phase*count)),grid);
                palmCue.rectTransform.anchoredPosition=focus;
                bool front=MountainArt.InFront(phase);
                int actors=stage.FirstActor.GetSiblingIndex();
                if(front!=(palmCue.transform.GetSiblingIndex()>actors))
                    palmCue.transform.SetSiblingIndex(front ? dummyLabel.transform.GetSiblingIndex()-1 : actors);
            }
            bool field=zone!=null && zone.Placed<=Now && Now<zone.Until;
            if(field) fieldCue.rectTransform.sizeDelta=Vector2.one*(zone.Radius*64/26);
            Cue(fieldCue,field,zone?.Point??default,Now*12,new Color(.4f,1,.87f,.56f));
            Cue(markCue,mark.HasValue && markUntil>Now,mark??default,0,Gold);
            Cue(runeCue,runeUntil>Now,Dummy+Vector2.up*119,Now*60,Red);
            Cue(guardCue,targetGuard>0,Dummy+ActorHeight,0,Gold);
            Cue(discCue,discActive && Now>=discAt,discPoint+ActorHeight,Now*420,redirected?Gold:Color.white);
            Cue(echoCue,swordEchoUntil>Now,swordEcho+ActorHeight,-90,Blue);
            var relics=stage.Relics;
            var intro=new UltimateSequence(relics.MyriadActive,mountain,palm,
                relics.MyriadActive ? relics.CastAge : Now-swingAt,scrollSkill ?? crimsonSkill);
            cinematic.Draw(transform,intro,stageFrame);
            awakeningCue.enabled=intro.Rise<1;
            if(awakeningCue.enabled)
            {
                const int n=UltimateSequence.Grid;
                awakeningCue.texture=visuals.Texture("PixelFX/"+(intro.Sword?UltimateSequence.Gale:UltimateSequence.Lotus));
                awakeningCue.uvRect=TrialVisuals.Tile(Mathf.FloorToInt(intro.Rise*n*n),new Vector2Int(n,n));
                awakeningCue.rectTransform.anchoredPosition=player;
            }
            Vector4 seal=relics.Seal;
            Cue(gateCue,seal.w>0,new Vector2(seal.x,seal.y),0,new Color(1,1,1,seal.w));
            Cue(innerSeal,seal.w>0,new Vector2(seal.x,seal.y),-seal.z*48,new Color(.43f,1,.8f,seal.w));
            if(seal.w>0)
            {
                float pulse=1+.035f*Mathf.Sin(seal.z*8);
                float gather=Mathf.SmoothStep(.18f,1,Mathf.Clamp01(seal.z/.87f));
                gateCue.rectTransform.sizeDelta=Vector2.one*(2*TrialRelics.SealRadius*gather);
                innerSeal.rectTransform.sizeDelta=Vector2.one*(166*gather*pulse);
            }
            flying.enabled=relics.SideCast;
            if(flying.enabled)
                flying.Refresh(relics,nextContact,nextLaunch,bladeTargets,formation,ActorHeight);
        }

        private void PixelArt(TrialSkill skill, Vector2 at, float when)
        {
            if(skill.id==MountainArt.Id) return; // Both layers already follow the cast clock.
            Vector2? ray=null;
            float life=0;
            switch(skill.id)
            {
                case "CP15-2": when-=.38f; break;
                case "CP23-2": when-=.42f; break;
                case "CP17-2": when-=.32f; break;
                case "CP28-1": case "CP31-2": case "CP04-2": at=player; break;
                case "CP28-2": at=discPoint; break;
                case "CP26-2": ray=at-player; at=player; break;
                case "CP33-1": at-=look*69; break;
            }
            visuals.Pixel(skill.id,at,Mathf.Max(Now,when),1,look.x<0,ray,life);
        }
    }
}

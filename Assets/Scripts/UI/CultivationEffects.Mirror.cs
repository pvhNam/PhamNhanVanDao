using PhamNhanVanDao.Core;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.UI
{
    internal sealed partial class CultivationEffects
    {
        private Texture sectTexture;
        private Material mirrorMaterial, reflectionMaterial, aspectMaterial, glyphMaterial;
        private RawImage reflection;
        private readonly RawImage[] aspects = new RawImage[8];
        private readonly RawImage[] pedestals = new RawImage[8];
        private static readonly Color Starlight = new Color32(125,182,255,255);
        private static readonly Color[] Aspects =
        {
            new Color32(255,104,42,255), new Color32(255,195,55,255),
            new Color32(255,236,164,255), new Color32(221,225,255,255),
            new Color32(64,199,255,255), new Color32(255,63,102,255),
            new Color32(143,177,255,255), new Color32(78,255,182,255)
        };

        private bool PrepareMirror()
        {
            if (!mirrorMaterial)
            {
                var shader=Resources.Load<Shader>("SkillTrial/MirrorHeaven");
                if (!shader || !shader.isSupported) return false;
                mirrorMaterial=new Material(shader);
                MaskPlayer(mirrorMaterial,spirits[0].sprite);
                mirrorMaterial.SetTexture("_Court",Atlas("InnerCourt"));
                mirrorMaterial.SetTexture("_Stars",Atlas("ScriptureSky"));
                mirrorMaterial.SetTexture("_Paths",Atlas("SectPlan"));
            }
            if (canopy.material!=mirrorMaterial) canopy.material=mirrorMaterial;
            var r=session.Rite;
            mirrorMaterial.SetTexture("_Sect",sectTexture ? sectTexture : Atlas("InnerCourt"));
            mirrorMaterial.SetVector("_Hero",new Vector4(anchor.x,anchor.y,relativeHeight,0));
            mirrorMaterial.SetVector("_Flow",new Vector4(time,r.Time,Unfold*(1-r.Ramp(29,30.38f)),session.Flash*session.Flash));
            mirrorMaterial.SetVector("_Ring",new Vector4(r.Radius(2),r.Rotation,r.Array,r.CloseUp));
            mirrorMaterial.SetVector("_Shot",new Vector4(r.Panorama,r.Giant,ReturnShot,r.Strike(Cultivation.SpiritImpact,3)));
            return true;
        }

        private RawImage Echo(string label,Material mat)
        {
            var rect=UiKit.Rect(label,transform.parent,anchor,Vector2.one*.5f,Vector2.zero,Vector2.zero);
            rect.SetSiblingIndex(projection.transform.GetSiblingIndex());
            var image=rect.gameObject.AddComponent<RawImage>();
            image.texture=projection.texture;
            image.material=mat;
            image.raycastTarget=false;
            return image;
        }

        private void HideReflections()
        {
            if (reflection) reflection.enabled=false;
            foreach (var img in aspects) if (img) img.enabled=false;
            foreach (var pad in pedestals) if (pad) pad.enabled=false;
        }

        // Distance, colour and opacity are shared by each figure, its pedestal and the line to the seal.
        private Vector2 Seat(int index,out float height,out float alpha)
        {
            var r=session.Rite;
            float arrive=r.Appear(index), merge=r.Return(index);
            float angle=PI*.5f-index*Turn/8+r.Rotation-.38f*merge;
            float radius=ViewHeight*r.Radius(ViewAspect);
            alpha=arrive*(1-merge);
            height=ViewHeight*(.21f-.041f*Sin(angle))*(.42f+.58f*arrive)*(1-.7f*merge);
            return Point(angle,radius*1.043f*(1-merge),.492f)
                +Vector2.up*(.28f*height+ViewHeight*(.067f*merge-.075f*(1-arrive)) + Sin(3*time+index)*5);
        }

        private void PlaceReflections(bool evolving,float k)
        {
            if (!evolving || !session.Manifesting) { HideReflections(); return; }
            var r=session.Rite;
            float reflect=r.Mirror*session.BodyGrowth;
            if (reflect>.002f)
            {
                if (!reflection)
                {
                    reflectionMaterial=new Material(spiritMaterial);
                    reflectionMaterial.SetFloat("_Vision",2);
                    reflection=Echo("Ảnh dưới nước",reflectionMaterial);
                    reflection.uvRect=new Rect(0,1,1,-1);
                }
                reflectionMaterial.SetFloat("_Robe",session.Player.bag.robe);
                reflectionMaterial.SetVector("_SpiritLight",new Vector4(1,time,0,-10));
                var rect=reflection.rectTransform;
                rect.anchorMin=rect.anchorMax=anchor;
                rect.anchoredPosition=-projection.rectTransform.anchoredPosition;
                rect.sizeDelta=projection.rectTransform.sizeDelta;
                reflection.color=Alpha(Color.white,.78f*reflect);
                reflection.enabled=true;
            }
            else if (reflection) reflection.enabled=false;
            if (r.Array>0 && !aspectMaterial)
            {
                aspectMaterial=new Material(spiritMaterial);
                aspectMaterial.SetFloat("_Vision",3);
            }
            if(aspectMaterial)
            {
                aspectMaterial.SetFloat("_Robe",session.Player.bag.robe);
                aspectMaterial.SetVector("_SpiritLight",new Vector4(1,time,0,-10));
            }
            for(int i=0;i<8;i++)
            {
                Vector2 pos=Seat(i,out float h,out float alpha);
                var img=aspects[i];
                if (alpha<=.002f)
                {
                    if (img) img.enabled=false;
                    if (pedestals[i]) pedestals[i].enabled=false;
                    continue;
                }
                if (!img)
                {
                    pedestals[i]=Echo("Đài sen",pixelMaterial);
                    pedestals[i].texture=Atlas("RealmLotus");
                    img=aspects[i]=Echo("Bát tướng",aspectMaterial);
                }
                var pad=pedestals[i];
                pad.enabled=true;
                pad.color=Alpha(Aspects[i],alpha*.77f);
                pad.rectTransform.anchorMin=pad.rectTransform.anchorMax=anchor;
                pad.rectTransform.anchoredPosition=(pos-Vector2.up*h*.316f)*k;
                pad.rectTransform.sizeDelta=new Vector2(.87f,.302f)*(h*k);
                img.enabled=true;
                img.color=Alpha(Aspects[i],alpha);
                var rect=img.rectTransform;
                rect.anchorMin=rect.anchorMax=anchor;
                rect.anchoredPosition=pos*k;
                rect.sizeDelta=new Vector2(h*projection.texture.width/projection.texture.height,h)*k;
            }
        }
    }
}

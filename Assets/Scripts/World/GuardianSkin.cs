using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.World
{
    // The FBX files are generic skins. Origin, North and Zenith define a common
    // coordinate frame, independent of the FBX importer's unit and axis conversion.
    internal abstract class Guardian
    {
        protected readonly Transform root;
        readonly Dictionary<string,Transform> nodes=new();
        readonly Dictionary<string,Quaternion> rest=new();
        readonly Dictionary<string,Quaternion> basis=new();
        readonly SkinnedMeshRenderer skin;
        const string Path="SkillTrial/Celestials/";

        protected Guardian(Transform root, string asset, Dictionary<string,Material> palette)
        {
            this.root=root;
            var model=Object.Instantiate(Resources.Load<GameObject>(Path+asset),root,false);
            foreach(var t in model.GetComponentsInChildren<Transform>()) nodes[t.name]=t;
            var anchor=nodes["Origin"];
            var up=nodes["Zenith"].position-anchor.position;
            var forward=nodes["North"].position-anchor.position;
            model.transform.rotation=Quaternion.Euler(0,90,0)*Quaternion.Inverse(Quaternion.LookRotation(forward,up))*model.transform.rotation;
            model.transform.localScale/=forward.magnitude;
            model.transform.position+=root.position-anchor.position;
            foreach(var entry in nodes)
            {
                rest[entry.Key]=entry.Value.localRotation;
                basis[entry.Key]=Quaternion.Inverse(entry.Value.rotation)*root.rotation;
            }
            skin=model.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.quality=SkinQuality.Bone4;
            skin.sortingOrder=9;
            skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            skin.updateWhenOffscreen=true;
            var slots=skin.sharedMaterials;
            for(int i=0;i<slots.Length;i++)
            {
                var id=slots[i].name;
                if(!palette.TryGetValue(id,out var surface)) palette.Add(id,surface=NewMaterial(id));
                slots[i]=surface;
            }
            skin.sharedMaterials=slots;
        }

        static Material NewMaterial(string id)
        {
            var mat=new Material(Resources.Load<Shader>("SkillTrial/Guardian")){name=id};
            (string color,string normal,int tint,float metal,float mode)=id switch {
                "PearlScale"=>("east0","east1",0xe4e6ed,.36f,1f),
                "Ventral"=>("east2","east3",0xfbe3ac,.4f,0f),
                "Antlers"=>("east4","east5",0xf4d59b,.72f,0f),
                "Gold"=>("east4","east5",0xdeb066,.76f,0f),
                "Fang"=>(null,null,0xffeed0,.14f,0f),
                "Rose"=>(null,null,0x9a463f,.22f,0f),
                "Iris"=>("east6",null,0xffdfa1,.34f,2f),
                "SilverMane"=>("east7","east8",0xf9f2df,.24f,3f),
                "Silk"=>("horse0","horse2",0xfff9e5,.22f,4f),
                "Fire"=>("phoenix0","phoenix2",0xffffff,.28f,5f),
                _=>(null,null,0x62efd6,.82f,0f)
            };
            if(color!=null)mat.SetTexture("_MainTex",Resources.Load<Texture2D>(Path+color));
            if(normal!=null)mat.SetTexture("_Detail",Resources.Load<Texture2D>(Path+normal));
            if(id=="Silk") mat.SetTexture("_Brocade",Resources.Load<Texture2D>(Path+"east0"));
            mat.SetVector("_Tint",new Vector4(tint>>16,(tint>>8)&255,tint&255,255)/255);
            mat.SetFloat("_Metal",metal);
            mat.SetFloat("_Kind",mode);
            mat.SetFloat("_Mapped",normal!=null?1:0);
            return mat;
        }

        public Transform Bone(string name)=>nodes[name];
        protected void Turn(string name,float pitch,float yaw=0,float bank=0)
        {
            var q=basis[name];
            nodes[name].localRotation=rest[name]*q*Quaternion.Euler(bank,yaw,pitch)*Quaternion.Inverse(q);
        }
        public void Visible(bool yes) { if(skin.enabled!=yes)skin.enabled=yes; }
        public abstract void Pose(float t,float phase,float lift);
    }
}


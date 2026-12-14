using PhamNhanVanDao.Interaction;
using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.World
{
    public sealed class PeakStandard : Interactable
    {
        private SectPeaks order;
        private int index;
        private Text plate;
        private string title;
        private Transform textile;
        private Camera eye;
        private RectTransform overlay;
        public override string Title => title;
        public override string Verb => index==-3 ? "Tiếp tục" : index==-2 ? "Xem cơ duyên" : index<0 ? "Bái sư" : "Xem phong";
        public override Vector3 PromptAnchor => TongMonView.GroundPoint(Position) + Vector3.up * 3.35f;

        internal void Setup(SectPeaks owner, int slot, Text label, Material unlit)
        {
            order=owner;
            index=slot;
            plate=label;
            overlay=(RectTransform)plate.transform.parent;
            eye=TongMonView.Active.View;
            Vector3 foot=TongMonView.GroundPoint(Position);
            Color tint=slot<0 ? SectPeaks.Gold : Peak.All[slot].Color;
            var seal=new GameObject("Ấn dưới chân cờ").AddComponent<SpriteRenderer>();
            seal.transform.SetParent(transform,false);
            seal.transform.SetPositionAndRotation(foot+Vector3.back*.13f,TongMonView.GroundRotation*Quaternion.Euler(90,0,0));
            seal.transform.localScale=Vector3.one*1.65f;
            seal.sprite=AmbienceSprites.Ring;
            seal.sharedMaterial=unlit;
            seal.color=tint;
            seal.sortingOrder=7;

            // A thin pole and edged swallowtail fly above the projected ground.
            var staff=new GameObject("Cột cờ").transform;
            staff.SetParent(transform,false);
            TongMonView.Stand(staff,foot,Vector3.one);
            void Strip(Transform parent,string name,Vector2 pos,Vector2 size,Color color,int layer,float angle=0)
            {
                var r=new GameObject(name).AddComponent<SpriteRenderer>();
                r.transform.SetParent(parent,false);
                r.transform.localPosition=pos;
                r.transform.localScale=size;
                r.transform.localRotation=Quaternion.Euler(0,0,angle);
                r.sprite=owner.Pixel; r.sharedMaterial=unlit; r.sortingOrder=layer; r.color=color;
            }
            Strip(staff,"Thân",new(0,1.22f),new(.085f,2.44f),new Color(.32f,.17f,.1f),8);
            Strip(staff,"Đế",new(0,.1f),new(.36f,.2f),SectPeaks.Gold,9);
            Strip(staff,"Đỉnh",new(0,2.52f),new(.17f,.17f),tint,9,45);
            Strip(staff,"Xà",new(0,2.38f),new(1.13f,.075f),SectPeaks.Gold,9);
            textile=new GameObject("Phướn").transform;
            textile.SetParent(staff,false);
            textile.localPosition=Vector3.up*2.34f;
            Strip(textile,"Viền",new(0,-.64f),new(.83f,1.28f),tint,10);
            Strip(textile,"Lụa",new(0,-.64f),new(.74f,1.23f),Color.Lerp(Color.black,tint,.29f),11);
            for(int i=-1;i<=1;i+=2)
            {
                Strip(textile,"Đuôi",new(i*.25f,-1.38f),new(.18f,.36f),tint,10);
                Strip(textile,"Chỉ",new(i*.28f,-.64f),new(.022f,1.14f),tint,12);
            }
            Strip(textile,"Ấn",new(0,-.59f),new(.32f,.32f),tint,12,45);
            Strip(textile,"Tâm",new(0,-.59f),new(.16f,.16f),SectPeaks.Ink,13,45);
            Strip(textile,"Ngọc",new(0,-.59f),new(.09f,.09f),SectPeaks.Gold,14);
            Refresh();
        }

        internal void Refresh()
        {
            title=index==-3 ? "Nhiệm vụ" : index==-2 ? order.TaskTitle : index<0 ? "Đài Bái Sư" : order.VisibleName(index);
            plate.text=title;
        }

        private void OnDestroy()
        {
            if (plate) Destroy(plate.gameObject);
        }

        public override void Interact(PlayerInteractor who) => order.Open(index);

        private void LateUpdate()
        {
            if (!plate || !eye) return;
            textile.localRotation=Quaternion.Euler(0,0,4*Mathf.Sin(Time.time*2.3f+Position.x));
            Vector3 screen=eye.WorldToScreenPoint(PromptAnchor-Vector3.up*.45f);
            plate.enabled=order.LabelsVisible && screen.z>0 && screen.x>0 && screen.x<Screen.width &&
                screen.y>0 && screen.y<Screen.height && order.Interactor.Target!=this;
            if(!plate.enabled) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay,screen,null,out var local);
            plate.rectTransform.anchoredPosition=local;
        }
    }
}


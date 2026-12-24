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
        private SpriteRenderer banner;
        private int emblem = -99;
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
            seal.sprite=AmbienceSprites.FlagSeal;
            seal.sharedMaterial=unlit;
            seal.color=tint;
            seal.sortingOrder=7;

            // A thin pole and edged swallowtail fly above the projected ground.
            var staff=new GameObject("Cột cờ").transform;
            staff.SetParent(transform,false);
            TongMonView.Stand(staff,foot,Vector3.one);
            var pole=new GameObject("Trụ cờ").AddComponent<SpriteRenderer>();
            pole.transform.SetParent(staff,false);
            pole.transform.localPosition=Vector3.up*1.36f;
            pole.sharedMaterial=unlit;
            pole.sortingOrder=8;
            pole.sprite=AmbienceSprites.Staff;
            textile=new GameObject("Phướn").transform;
            textile.SetParent(staff,false);
            textile.localPosition=Vector3.up*2.34f;
            banner=new GameObject("Huy hiệu").AddComponent<SpriteRenderer>();
            banner.transform.SetParent(textile,false);
            banner.transform.localPosition=Vector3.down*.86f;
            banner.sharedMaterial=unlit;
            banner.sortingOrder=10;
            Refresh();
        }

        internal void Refresh()
        {
            title=index==-3 ? "Nhiệm vụ" : index==-2 ? order.TaskTitle : index<0 ? "Đài Bái Sư" : order.VisibleName(index);
            plate.text=title;
            int revealed = index>=0 && title==Peak.All[index].Name ? index : -1;
            if (revealed == emblem) return;
            ReleaseCloth();
            emblem=revealed;
            banner.sprite=AmbienceSprites.Banner(emblem,index<0 ? SectPeaks.Gold : Peak.All[index].Color);
        }

        private void ReleaseCloth()
        {
            if (!banner || !banner.sprite) return;
            Destroy(banner.sprite.texture);
            Destroy(banner.sprite);
        }

        private void OnDestroy()
        {
            ReleaseCloth();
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


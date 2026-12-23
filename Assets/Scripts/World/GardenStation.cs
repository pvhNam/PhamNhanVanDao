using PhamNhanVanDao.Core;
using PhamNhanVanDao.Interaction;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    // Measure from the closest edge. The path, bank and inside of the bed all work.
    public sealed class GardenStation : Interactable
    {
        private SectPeaks owner;
        private Rect bounds;
        internal int Index { get; private set; }
        internal bool Furnace => Index == HerbGarden.Plots;
        public override string Title => Furnace ? "Lò luyện đan" : "Linh điền";
        public override bool HasOwnPrompt => true;
        public override string Verb => Furnace ? "Luyện đan" :
            SaveGame.Current.garden.readyAt[Index] < 0 ? "Gieo hạt" : "Thu hoạch";

        internal void Setup(SectPeaks peaks, int index, Rect area)
        {
            owner = peaks;
            Index = index;
            bounds = area;
            transform.position = area.center;
            name = Title + (Furnace ? "" : " " + (index+1));
        }

        public override Vector2 Position
        {
            get
            {
                Vector2 p = owner.Interactor.transform.position;
                return new Vector2(Mathf.Clamp(p.x, bounds.xMin, bounds.xMax),
                    Mathf.Clamp(p.y, bounds.yMin, bounds.yMax));
            }
        }

        public override Vector3 PromptAnchor => TongMonView.GroundPoint(Position) + Vector3.up * 2.45f;
        public override bool CanInteract => base.CanInteract && owner && owner.CanTend(this);
        public override void Interact(PlayerInteractor who)
        {
            if (who == owner.Interactor) owner.Tend(this);
        }
    }
}

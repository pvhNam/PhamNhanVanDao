using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.SkillTrial
{
    // Let the arena's RectMask2D clip the same geometry used in the world.
    internal sealed class ThanhQuangLayer : MaskableGraphic
    {
        internal Mesh Source;
        internal Texture2D Sheet;
        public override Texture mainTexture => Sheet ? Sheet : Texture2D.whiteTexture;
        protected override void UpdateGeometry()
        {
            if (Source) canvasRenderer.SetMesh(Source);
        }
    }
}

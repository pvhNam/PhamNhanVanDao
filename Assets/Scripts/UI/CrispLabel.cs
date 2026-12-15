using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.UI
{
    // A small Game view can rasterise an 18 pt label at 8 px, losing Vietnamese marks.
    // Keep the atlas at least at design resolution and let the canvas scale its quads.
    [AddComponentMenu("")]
    internal sealed class CrispLabel : Text
    {
        private readonly UIVertex[] glyph=new UIVertex[4];

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            if (!font || !font.dynamic || pixelsPerUnit>=1)
            {
                base.OnPopulateMesh(mesh);
                return;
            }
            if(string.IsNullOrEmpty(text)){mesh.Clear();return;}
            var settings=GetGenerationSettings(rectTransform.rect.size);
            settings.scaleFactor=1;
            m_DisableFontTextureRebuiltCallback=true;
            try
            {
                bool ready=cachedTextGenerator.Populate(text,settings);
                // Populating new glyphs can recursively rebuild other labels using
                // the same VertexHelper. Clear it after that work, before our quads.
                mesh.Clear();
                if(!ready) return;
                var vertices=cachedTextGenerator.verts;
                for(int i=0; i+3<vertices.Count; i+=4)
                {
                    for(int j=0; j<4; j++) glyph[j]=vertices[i+j];
                    mesh.AddUIVertexQuad(glyph);
                }
            }
            finally
            {
                m_DisableFontTextureRebuiltCallback=false;
            }
        }
    }
}

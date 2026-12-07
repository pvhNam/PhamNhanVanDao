using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Remembers how a piece of scenery looked before its hand-painted sprite was swapped for the Blender render,
    /// so the swap can be re-run or undone (Phàm Nhân/Cảnh 3D menu). Holds data only; it does nothing in play.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SceneryArtSource : MonoBehaviour
    {
        /// <summary>A ground tile as it was before the swap changed it (e.g. the paving under a bridge).</summary>
        [Serializable]
        public struct TileChange
        {
            public Tilemap map;
            public Vector3Int cell;
            public TileBase tile;
            public Matrix4x4 matrix;
            public Color color;
        }

        public string asset;
        public Sprite originalSprite;
        public Material originalMaterial;
        public Color originalColor = Color.white;
        public Vector3 originalPosition;
        public Vector3 originalScale = Vector3.one;
        public bool originalFlipX;
        public int originalOrder;
        public bool originalEnabled = true;
        public bool originalHadCollider;
        public List<TileChange> tileChanges = new List<TileChange>();

        public void Remember(SpriteRenderer sr)
        {
            originalSprite = sr.sprite;
            originalMaterial = sr.sharedMaterial;
            originalColor = sr.color;
            originalPosition = transform.position;
            originalScale = transform.localScale;
            originalFlipX = sr.flipX;
            originalOrder = sr.sortingOrder;
            originalEnabled = sr.enabled;
            originalHadCollider = GetComponent<PolygonCollider2D>() != null;
        }

        /// <summary>Note a tile before changing it (only the first time, so the true original is kept).</summary>
        public void RememberTile(Tilemap map, Vector3Int cell)
        {
            foreach (TileChange change in tileChanges)
                if (change.map == map && change.cell == cell)
                    return;
            tileChanges.Add(new TileChange
            {
                map = map,
                cell = cell,
                tile = map.GetTile(cell),
                matrix = map.GetTransformMatrix(cell),
                color = map.GetColor(cell),
            });
        }

        /// <summary>Put every remembered tile back and forget them.</summary>
        public void RestoreTiles()
        {
            foreach (TileChange change in tileChanges)
            {
                if (change.map == null)
                    continue;
                change.map.SetTile(change.cell, change.tile);
                if (change.tile != null)
                    SetLook(change.map, change.cell, change.matrix, change.color);
            }
            tileChanges.Clear();
        }

        /// <summary>Give a placed tile a turned/tinted look; plain tiles are left alone so they keep their own flags.</summary>
        public static void SetLook(Tilemap map, Vector3Int cell, Matrix4x4 matrix, Color color)
        {
            if (matrix == Matrix4x4.identity && color == Color.white)
                return;
            map.SetTileFlags(cell, TileFlags.None);
            map.SetTransformMatrix(cell, matrix);
            map.SetColor(cell, color);
        }
    }
}

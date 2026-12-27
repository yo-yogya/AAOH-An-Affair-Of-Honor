using UnityEngine;
using UnityEngine.UI;

namespace AAOH.UI
{
    // One mesh for each brass opponent key.
    public sealed class PreviewDialGraphic : MaskableGraphic
    {
        public int direction;
        static readonly Color32 Ink = new(8, 12, 22, 246);
        static readonly Color32 Brass = new(177, 115, 54, 255);
        static readonly Color32 Gold = new(252, 208, 124, 255);
        static readonly Color32 Ivory = new(255, 244, 197, 255);

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            // Chamfered octagon with bronze shadow and a brighter top bevel.
            Plate(mesh, 48, -3, Ink, Ink);
            Plate(mesh, 46, 0, Gold, Brass);
            Plate(mesh, 43, 0, Ink, Ink);
            Plate(mesh, 39, 0, new Color32(64, 83, 108, 255), new Color32(34, 43, 62, 255));
            Plate(mesh, 37, 0, new Color32(29, 42, 63, 255), new Color32(13, 21, 35, 255));
            for (int side = -1; side <= 1; side += 2)
                Quad(mesh, -4, side * 32 - 2, 4, side * 32 + 2, Gold);
            for (int i = -5; i <= 5; i++)
            {
                float x = direction * (14 - 4 * Mathf.Abs(i));
                float y = i * 4;
                Quad(mesh, x - 10, y - 2, x + 10, y + 2, Brass);
                Quad(mesh, x - 7, y - 2, x + 7, y + 2, i < 0 ? Gold : Ivory);
                float echo = x - direction * 19;
                Quad(mesh, echo - 2, y - 2, echo + 2, y + 2, Brass);
            }
        }

        static void Plate(VertexHelper mesh, float radius, float y, Color32 top, Color32 bottom)
        {
            int start = mesh.currentVertCount;
            for (int i = 0; i < 8; i++)
            {
                float angle = (i + .5f) * Mathf.PI / 4;
                Vector2 point = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (radius / .92388f);
                mesh.AddVert(point + Vector2.up * y, point.y > 0 ? top : bottom, Vector2.zero);
                if (i >= 2) mesh.AddTriangle(start, start + i, start + i - 1);
            }
        }

        static void Quad(VertexHelper mesh, float left, float bottom, float right, float top, Color32 tint)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(new Vector2(left,bottom), tint, Vector2.zero);
            mesh.AddVert(new Vector2(left,top), tint, Vector2.zero);
            mesh.AddVert(new Vector2(right,top), tint, Vector2.zero);
            mesh.AddVert(new Vector2(right,bottom), tint, Vector2.zero);
            mesh.AddTriangle(i, i+1, i+2);
            mesh.AddTriangle(i, i+2, i+3);
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Draws its Image as a hill: its colour, from the rect's lower edge up to a smooth round top.
    [RequireComponent(typeof(Image))]
    [DisallowMultipleComponent]
    public sealed class HillShape : BaseMeshEffect
    {
        private const int Pieces = 48;
        private const float Feather = 1.4f;

        private float peak = 0.5f;
        private float drop = 200;

        // Where along the width the hill is highest, and how much lower it is a whole width away from there.
        public void Set(float peakAt, float dropBy)
        {
            peak = peakAt;
            drop = dropBy;
            if (graphic != null)
                graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            var image = graphic as Image;
            if (!IsActive() || image == null)
                return;

            var rect = image.rectTransform.rect;
            mesh.Clear();
            if (rect.width <= 0 || rect.height <= 0)
                return;

            Color32 colour = image.color;
            var clear = colour;
            clear.a = 0;
            for (var i = 0; i <= Pieces; i++)
            {
                var along = i / (float)Pieces;
                var x = Mathf.Lerp(rect.xMin, rect.xMax, along);
                var top = Mathf.Max(rect.yMin, rect.yMax - drop * (along - peak) * (along - peak));
                mesh.AddVert(new Vector3(x, rect.yMin), colour, Vector2.zero);
                mesh.AddVert(new Vector3(x, top), colour, Vector2.zero);
                // The edge fades out over about a pixel.
                mesh.AddVert(new Vector3(x, top + Feather), clear, Vector2.zero);
                if (i == 0)
                    continue;
                var at = i * 3;
                mesh.AddTriangle(at - 3, at - 2, at + 1);
                mesh.AddTriangle(at - 3, at + 1, at);
                mesh.AddTriangle(at - 2, at - 1, at + 2);
                mesh.AddTriangle(at - 2, at + 2, at + 1);
            }
        }
    }
}

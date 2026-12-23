using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Draws its Image as sunrays: wedges of its colour, every other one left out, around the middle of its rect and as long
    // as half its width. Turning the rect turns the rays without drawing them again.
    [RequireComponent(typeof(Image))]
    [DisallowMultipleComponent]
    public sealed class SunRays : BaseMeshEffect
    {
        private const int Rays = 20;
        private const float Feather = 1.4f;

        public override void ModifyMesh(VertexHelper mesh)
        {
            var image = graphic as Image;
            if (!IsActive() || image == null)
                return;

            var rect = image.rectTransform.rect;
            var reach = rect.width / 2;
            mesh.Clear();
            if (reach <= 0)
                return;

            Color32 colour = image.color;
            var clear = colour;
            clear.a = 0;
            var half = Mathf.PI / (2 * Rays);
            for (var i = 0; i < Rays; i++)
            {
                var middle = 2 * Mathf.PI * i / Rays;
                var from = Toward(middle - half);
                var to = Toward(middle + half);
                var first = mesh.currentVertCount;
                mesh.AddVert(rect.center, colour, Vector2.zero);
                mesh.AddVert(rect.center + from * reach, colour, Vector2.zero);
                mesh.AddVert(rect.center + to * reach, colour, Vector2.zero);
                mesh.AddTriangle(first, first + 2, first + 1);
                // Each long edge fades out over about a pixel.
                Fade(mesh, rect.center, from * reach, new Vector2(from.y, -from.x) * Feather, colour, clear);
                Fade(mesh, rect.center, to * reach, new Vector2(-to.y, to.x) * Feather, colour, clear);
            }
        }

        private static void Fade(VertexHelper mesh, Vector2 centre, Vector2 along, Vector2 aside, Color32 colour, Color32 clear)
        {
            var first = mesh.currentVertCount;
            mesh.AddVert(centre, colour, Vector2.zero);
            mesh.AddVert(centre + along, colour, Vector2.zero);
            mesh.AddVert(centre + along + aside, clear, Vector2.zero);
            mesh.AddVert(centre + aside, clear, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        private static Vector2 Toward(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }
}

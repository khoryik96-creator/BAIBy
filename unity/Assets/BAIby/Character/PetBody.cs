using System.Collections.Generic;
using UnityEngine;

namespace BAIby.Character
{
    // A pet's drawing on a soft grid instead of a flat card, so the body can bend: the head tilts and nods while the
    // paws stay planted, the feet waddle side to side on a walk, the chest rises with each breath, the body squishes
    // under a stroking finger, and a fish's body ripples as it swims. It draws whatever sprite its SpriteRenderer holds
    // (which keeps its bounds for hit tests, but no longer renders itself).
    public sealed class PetBody
    {
        private const int Columns = 8;
        private const int Rows = 12;

        private readonly SpriteRenderer source;
        private readonly MeshRenderer renderer;
        private readonly Mesh mesh;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private readonly List<Vector3> vertices = new List<Vector3>((Columns + 1) * (Rows + 1));
        private readonly List<Vector2> uvs = new List<Vector2>((Columns + 1) * (Rows + 1));
        private readonly List<Color> colors = new List<Color>((Columns + 1) * (Rows + 1));
        private Sprite built;

        // How the body bends this frame. Angles are in degrees, offsets in fractions of the drawing's width or height.
        public struct Bend
        {
            // The head turns about the neck (positive is anticlockwise); the paws stay where they are.
            public float Head;
            // Where the neck is, as a fraction of the height (the head is everything above it).
            public float Neck;
            // The top leans over the planted feet (a lean into a walk, or toward a treat).
            public float Lean;
            // The feet swing to one side under a steady head (a waddle on each step).
            public float Feet;
            // The chest widens (breathing in) or, lying down, the belly rises.
            public float Breath;
            public bool Lying;
            // A finger pressing down: the top sinks a little and the body widens.
            public float Squish;
            // A ripple along the body (a swimming fish).
            public float Ripple;
            public float RipplePhase;
        }

        public PetBody(SpriteRenderer source)
        {
            this.source = source;
            var body = new GameObject(source.name + " body");
            body.transform.SetParent(source.transform, false);
            mesh = new Mesh { name = source.name + " body" };
            mesh.MarkDynamic();
            body.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = body.AddComponent<MeshRenderer>();
            // The sprite's own material (Sprites/Default), so it draws exactly as the sprite did.
            renderer.sharedMaterial = source.sharedMaterial;
            renderer.sortingLayerID = source.sortingLayerID;
            renderer.sortingOrder = source.sortingOrder;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            source.forceRenderingOff = true;
        }

        // Draws the source's sprite, bent. Hidden while the source is disabled or has no sprite.
        public void Draw(Bend bend)
        {
            var sprite = source.sprite;
            bool shown = source.enabled && sprite != null && source.color.a > 0;
            renderer.enabled = shown;
            if (!shown)
                return;

            if (sprite != built)
            {
                built = sprite;
                Triangulate(sprite);
                block.SetTexture("_MainTex", sprite.texture);
                renderer.SetPropertyBlock(block);
            }

            var bounds = sprite.bounds;
            float width = bounds.size.x, height = bounds.size.y;
            float left = bounds.min.x, bottom = bounds.min.y;
            float centre = bounds.center.x;
            float neck = Mathf.Clamp(bend.Neck <= 0 ? .55f : bend.Neck, .2f, .9f);
            var pivot = new Vector2(centre, bottom + neck * height);
            float sin = Mathf.Sin(bend.Head * Mathf.Deg2Rad), cos = Mathf.Cos(bend.Head * Mathf.Deg2Rad);
            var tint = source.color;

            vertices.Clear();
            colors.Clear();
            for (int row = 0; row <= Rows; row++)
            {
                float v = (float)row / Rows;
                for (int column = 0; column <= Columns; column++)
                {
                    float u = (float)column / Columns;
                    float x = left + u * width, y = bottom + v * height;

                    if (bend.Lying)
                    {
                        // The belly rises in the middle of the body, most at the top of the outline.
                        float belly = Mathf.Sin(u * Mathf.PI);
                        y = bottom + (y - bottom) * (1 + bend.Breath * belly * belly);
                    }
                    else
                    {
                        // The chest is around a third of the way up.
                        float chest = Mathf.Exp(-(v - .35f) * (v - .35f) / .05f);
                        x = centre + (x - centre) * (1 + bend.Breath * chest);
                    }

                    // Squish: the top sinks and the middle widens, the paws stay put.
                    if (bend.Squish != 0)
                    {
                        y = bottom + (y - bottom) * (1 - .08f * bend.Squish * v);
                        x = centre + (x - centre) * (1 + .07f * bend.Squish * Mathf.Sin(v * Mathf.PI));
                    }

                    // The head turns about the neck, blending in over the shoulders.
                    float head = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(neck - .14f, neck + .16f, v));
                    if (head > 0 && bend.Head != 0)
                    {
                        float dx = x - pivot.x, dy = y - pivot.y;
                        float rx = pivot.x + dx * cos - dy * sin, ry = pivot.y + dx * sin + dy * cos;
                        x = Mathf.Lerp(x, rx, head);
                        y = Mathf.Lerp(y, ry, head);
                    }

                    x += bend.Lean * width * v * v;
                    x += bend.Feet * width * (1 - v) * (1 - v);
                    if (bend.Ripple != 0)
                        y += bend.Ripple * height * Mathf.Sin(u * Mathf.PI * 2 + bend.RipplePhase) * (.3f + .7f * Mathf.Abs(u - .5f) * 2);

                    vertices.Add(new Vector3(x, y, 0));
                    colors.Add(tint);
                }
            }

            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.RecalculateBounds();
        }

        public void Destroy()
        {
            if (mesh != null)
                Object.Destroy(mesh);
            if (renderer != null)
                Object.Destroy(renderer.gameObject);
            if (source != null)
                source.forceRenderingOff = false;
        }

        // The grid's texture coordinates and triangles for a sprite (its vertices are set each frame).
        private void Triangulate(Sprite sprite)
        {
            var texture = sprite.texture;
            var rect = sprite.textureRect;
            uvs.Clear();
            vertices.Clear();
            for (int row = 0; row <= Rows; row++)
                for (int column = 0; column <= Columns; column++)
                {
                    uvs.Add(new Vector2((rect.x + rect.width * column / Columns) / texture.width,
                        (rect.y + rect.height * row / Rows) / texture.height));
                    vertices.Add(Vector3.zero);
                }

            var triangles = new int[Columns * Rows * 6];
            int t = 0;
            for (int row = 0; row < Rows; row++)
                for (int column = 0; column < Columns; column++)
                {
                    int a = row * (Columns + 1) + column, b = a + 1, c = a + Columns + 1, d = c + 1;
                    triangles[t++] = a;
                    triangles[t++] = c;
                    triangles[t++] = b;
                    triangles[t++] = b;
                    triangles[t++] = c;
                    triangles[t++] = d;
                }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
        }
    }
}

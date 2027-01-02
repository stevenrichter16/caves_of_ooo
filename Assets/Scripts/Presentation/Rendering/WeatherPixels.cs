using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    // A reusable batch in native pixels. Coordinates start at the zone's
    // top left. Only the caller knows which cells a mark may touch.
    internal sealed class WeatherPixels : IDisposable
    {
        const int W = 16, H = 24;
        readonly MeshRenderer view;
        readonly Material material;
        readonly Mesh mesh;
        readonly List<Vector3> vertices;
        readonly List<Color32> colors;
        readonly List<int> indices;

        internal WeatherPixels(Transform grid, string label, int order = 3, int marks = 3072)
        {
            var go = new GameObject(label) { layer = GameplayRenderLayers.WorldLayer };
            go.transform.SetParent(grid, false);
            mesh = new Mesh { name = label, hideFlags = HideFlags.HideAndDontSave };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, mainTexture = Texture2D.whiteTexture };
            view = go.AddComponent<MeshRenderer>();
            view.sharedMaterial = material;
            view.sortingOrder = order;
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            view.receiveShadows = false;
            vertices = new List<Vector3>(marks*4);
            colors = new List<Color32>(marks*4);
            indices = new List<int>(marks*6);
        }

        internal void Hide() { if (view) view.enabled = false; }
        internal void Begin()
        {
            vertices.Clear();
            colors.Clear();
            indices.Clear();
        }

        internal void Rect(int x, int y, int w, int h, Color32 tint)
        {
            float left = x / (float)W, top = (Zone.Height * H - y) / (float)W;
            float right = left + w / (float)W, bottom = top - h / (float)W;
            int start = vertices.Count;
            vertices.Add(new Vector3(left, top));
            vertices.Add(new Vector3(right, top));
            vertices.Add(new Vector3(right, bottom));
            vertices.Add(new Vector3(left, bottom));
            for (int i = 0; i < 4; i++) colors.Add(tint);
            indices.Add(start); indices.Add(start+1); indices.Add(start+2);
            indices.Add(start); indices.Add(start+2); indices.Add(start+3);
        }

        internal void Submit()
        {
            if (vertices.Count > 65534 && mesh.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.Clear(false);
            if (vertices.Count != 0)
            {
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0, false);
                mesh.bounds = new Bounds(new Vector3(Zone.Width, Zone.Height * 1.5f) * .5f,
                    new Vector3(Zone.Width, Zone.Height * 1.5f, 1));
            }
            view.enabled = vertices.Count != 0;
        }

        internal static bool Exposed(Zone zone, Cell cell, bool canopies)
            => cell is { IsVisible: true, Explored: true, IsInterior: false }
                && !(canopies && ShadePart.VisibleFixtureFromAbove(zone, cell));

        internal static Texture2D MakeGrain(string label)
        {
            // Wrap the small random field, never the surface data. Sampling it
            // at several scales avoids repeated seams between adjacent tiles.
            var grain = new Texture2D(64,64,TextureFormat.RGBA32,false,true)
            {
                name = label, filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.HideAndDontSave
            };
            var noise = new Color32[64*64];
            for (uint i = 0; i < noise.Length; i++)
            {
                uint c = Mix(17 + i);
                noise[i] = new Color32((byte)c, (byte)(c>>8), (byte)(c>>16), (byte)(c>>24));
            }
            grain.SetPixels32(noise);
            grain.Apply(false, true);
            return grain;
        }

        // The sprite shader expects linear vertex channels in a linear project.
        // Convert the palette once, keeping sRGB ink consistent across pixel effects.
        static readonly byte[] channels = Palette();
        static byte[] Palette()
        {
            var table = new byte[256];
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            for (int i=0; i<table.Length; ++i)
                table[i] = (byte)(linear ? Mathf.RoundToInt(255*Mathf.GammaToLinearSpace(i/255f)) : i);
            return table;
        }

        internal static Color32 Ink(int rgb, float alpha) =>
            new Color32(channels[rgb>>16],channels[(rgb>>8)&255],channels[rgb&255],
                (byte)Mathf.RoundToInt(255*Mathf.Clamp01(alpha)));

        internal static uint Mix(uint value)
        {
            unchecked
            {
                value ^= value >> 16;
                value *= 0x7feb352d;
                value ^= value >> 15;
                value *= 0x846ca68b;
                return value ^ (value >> 16);
            }
        }

        public void Dispose()
        {
            if (view) Release(view.gameObject);
            if (material) Release(material);
            if (mesh) Release(mesh);
        }

        internal static void Release(Object obj)
        {
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }
    }
}

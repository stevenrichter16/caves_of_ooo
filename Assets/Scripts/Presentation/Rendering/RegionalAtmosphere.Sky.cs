using CavesOfOoo.Core;
using UnityEngine;
using static CavesOfOoo.Rendering.WeatherPixels;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class RegionalAtmosphere
    {
        // The shader takes only a static noise field, presentation time and
        // one visibility bit per cell. It cannot sample the world behind fog.
        enum Sky { Shade, Mist, Dust, Shafts, Cloud }
        SpriteRenderer sky;
        Sprite skySprite;
        Texture2D noise, mask;
        Material skyMaterial;
        bool maskDirty;
        static readonly int Clock = Shader.PropertyToID("_Seconds");

        void UpdateSky(bool changed, bool any)
        {
            maskDirty |= changed;
            if (!outside || !any)
            {
                if (sky) sky.enabled = false;
                return;
            }
            if (!sky)
            {
                noise = MakeGrain("Cloud grain");
                mask = new Texture2D(Zone.Width, Zone.Height, TextureFormat.RGBA32, false, true)
                {
                    name = "Open air", hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                };
                skyMaterial = new Material(Resources.Load<Shader>("RegionalSky")) { hideFlags = HideFlags.HideAndDontSave };
                skyMaterial.SetTexture("_Grain", noise);
                skySprite = Sprite.Create(mask, new Rect(0, 0, Zone.Width, Zone.Height), Vector2.zero, 1, 0, SpriteMeshType.FullRect);
                skySprite.hideFlags = HideFlags.HideAndDontSave;
                var go = new GameObject("Passing sky") { layer = GameplayRenderLayers.WorldLayer };
                go.transform.SetParent(grid, false);
                go.transform.localScale = new Vector3(1, H / (float)W, 1);
                sky = go.AddComponent<SpriteRenderer>();
                sky.sprite = skySprite;
                sky.sharedMaterial = skyMaterial;
                sky.sortingOrder = 3;
                maskDirty = true;
            }
            if (maskDirty)
            {
                mask.SetPixels32(exposure);
                mask.Apply(false, false);
                maskDirty = false;
            }

            var mode = region switch
            {
                BiomeType.Sodden => Sky.Mist,
                BiomeType.Beating when !raining => Sky.Dust,
                BiomeType.Grovelands when !raining => Sky.Shafts,
                BiomeType.Stump when mountain == StumpBand.Summit => Sky.Cloud,
                BiomeType.Stump when mountain == StumpBand.Foothills => Sky.Mist,
                _ => Sky.Shade
            };
            float strength = band switch
            {
                DayBand.Height => 1f, DayBand.Dawn => .82f, DayBand.Dusk => .64f, _ => .35f
            };
            if (mode == Sky.Mist) strength *= region == BiomeType.Sodden ? 1 : .55f;
            if (raining) strength *= .70f;
            bool heat = mode == Sky.Dust && band == DayBand.Height;
            skyMaterial.SetVector("_Air", new Vector4((float)mode, strength, heat ? 1 : 0, salt & 2047));
            skyMaterial.SetVector("_Wind", new Vector4(breeze.x, breeze.y, 0, 0));
            sky.enabled = band != DayBand.Dark || mode is Sky.Mist or Sky.Cloud or Sky.Dust;
        }
    }
}

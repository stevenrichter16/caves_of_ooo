using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using static CavesOfOoo.Rendering.WeatherPixels;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class RegionalAtmosphere
    {
        // Alpha is the visibility bit. In the grove RGB carries light from
        // disclosed columns only. The fen stores water, silhouettes and
        // living fire here. Neither pass samples the scene or the HUD.
        enum Sky { Shade, Mist, Dust, Shafts, Cloud, Fen, OpenDesert }
        SpriteRenderer sky;
        Sprite skySprite;
        Texture2D noise, mask;
        Material skyMaterial;
        bool maskDirty;
        static readonly int Clock = Shader.PropertyToID("_Seconds");
        static readonly int GroveLight = Shader.PropertyToID("_GroveLight");
        Vector4 fenRoom;
        static readonly int FenRoom=Shader.PropertyToID("_FenRoom");
        static readonly int FenLight = Shader.PropertyToID("_FenLight");
        static readonly int Wind = Shader.PropertyToID("_Wind");
        Color32[] columnLight;
        readonly List<(Cell cell, LightSourcePart lamp, int height)> streetLights = new();
        readonly List<(Cell cell, LightSourcePart lamp, uint seed)> columns = new();
        double skyDistance, skyTime, skySpeed;
        float cloudCover, reedLight;
        Vector2 previousBreeze;
        double driftX, driftY;

        void SetSkyLight(int tick)
        {
            // A weather change affects only future motion. Re-scaling the
            // whole presentation clock would teleport the clouds at every shower.
            const double wetSpeed = 4.2, drySpeed = 2.4;
            double speed = raining ? wetSpeed : drySpeed;
            double elapsed = seconds - skyTime;
            if (skySpeed == 0 || elapsed < 0)
            {
                skyDistance = seconds * speed;
                driftX = breeze.x * skyDistance;
                driftY = breeze.y * skyDistance;
                cloudCover = raining ? 1 : 0;
            }
            else
            {
                // Apply the elapsed interval to the previous weather, even if
                // this redraw changed it. Reversing mid-shower keeps the same sky.
                double travel = elapsed * skySpeed;
                skyDistance += travel;
                driftX += previousBreeze.x * travel;
                driftY += previousBreeze.y * travel;
                cloudCover = Mathf.MoveTowards(cloudCover, skySpeed == wetSpeed ? 1 : 0, (float)elapsed / 1.2f);
            }
            previousBreeze = breeze;
            skyTime = seconds;
            skySpeed = speed;
            // The sky takes as long to darken as the trees take to bend.
            var wind = new Vector4(breeze.x, breeze.y, Mathf.SmoothStep(0, 1, cloudCover), 0);
            skyMaterial.SetVector(Wind, wind);
            float night = PeatWorksRelief.LightStep(tick) / (float)PeatWorksRelief.DuskSteps;
            skyMaterial.SetFloat(ArchiveWater,feltTown && current.ZoneID==StillleafSaltVault.ZoneId?1+night:0);
            if(openDesert || feltTown) DesertLight(tick,night,wind.z);
            float setting = band is DayBand.Height or DayBand.Dusk ? 1 : 0;
            if (region == BiomeType.Sodden)
            {
                // Integrate the bearing too. A wind change should turn a
                // passing bank of mist in place, even after a long pause.
                skyMaterial.SetVector(FenLight, new Vector4(night, setting, (float)driftX, (float)driftY));
                reedLight = night * night * (1 - .85f * cloudCover);
            }
            else
            {
                var light = new Vector4(night, raining ? 1 : 0, setting, (float)skyDistance);
                var travel = new Vector4((float)driftX, (float)driftY, 0, 0);
                if (region==BiomeType.Grovelands && vegetation)
                {
                    travel.z=vegetation.GroveRayFilter*(1-night);
                    if (vegetation.GroveFloor is { Clearing: { z: > 0 } })
                        travel.w=GroveImprint.LowSun(tick);
                }
                if(townLight) travel.w=GroveImprint.LowSun(tick);
                skyMaterial.SetVector(GroveLight, light);
                skyMaterial.SetVector(GroveDrift, travel);
                if (region == BiomeType.Grovelands && vegetation && vegetation.TrunkLight is Material bark)
                {
                    bark.SetVector(GroveLight, light);
                    bark.SetVector(GroveDrift, travel);
                    bark.SetVector(Wind, wind);
                }
                if (groveBody)
                {
                    groveBody.SetVector(GroveLight, light);
                    groveBody.SetVector(GroveDrift, travel);
                    groveBody.SetVector(Wind, wind);
                    groveBody.SetFloat(Clock, (float)seconds);
                }
            }
        }

        void ClearColumnLight()
        {
            columnLight ??= new Color32[Count];
            System.Array.Clear(columnLight, 0, Count);
        }

        // The three-cell spread belongs to the artwork. Respect a smaller
        // or dimmer lamp. Nearby columns share a pool without stacking glare.
        void ProjectColumnLight(Cell cell, LightSourcePart lamp, uint seed, Vector2Int? tip = null)
        {
            int radius = Mathf.Min(3, lamp.Radius);
            float power = Mathf.Clamp01(lamp.Intensity * 2);
            int phase = (int)(seed & 3);
            for (int dy = -radius; dy <= radius; dy++)
            for (int dx = -radius; dx <= radius; dx++)
            {
                int x = cell.X + dx, y = cell.Y + dy;
                if ((uint)x >= Zone.Width || (uint)y >= Zone.Height) continue;
                float falloff = 1 - Mathf.Sqrt(dx * dx + dy * dy) / radius;
                if (falloff <= 0) continue;
                // At radius <= 3, a nonzero ray has at most one intermediate
                // square. Truncation toward the source matches LightMap's
                // Bresenham tie break. The destination wall itself can be lit.
                if (Mathf.Abs(dx) == 2 || Mathf.Abs(dy) == 2)
                {
                    int mx = cell.X + dx / 2, my = cell.Y + dy / 2;
                    if (exposure[(Zone.Height - 1 - my) * Zone.Width + mx].a == 0
                        || current.GetCell(mx, my).BlocksSight()
                        || current.TileState.ObscuresSight(mx, my)) continue;
                }
                ref var light = ref columnLight[(Zone.Height - 1 - y) * Zone.Width + x];
                byte strength = (byte)R(255 * power * falloff);
                if (tip is Vector2Int source)
                {
                    // Inhabited sites use this encoding. Keep the
                    // winning lamp's power and signed pixel displacement in
                    // RGB. A is scratch for the winner, never uploaded.
                    if (light.a >= strength) continue;
                    int u = dx*W + W/2 - source.x;
                    int v = dy*H + H/2 - source.y;
                    light = new Color32((byte)R(power*255), (byte)((phase == 0 ? 192 : 64)+u),
                        (byte)(128+v), strength);
                    continue;
                }
                if (light.r >= strength) continue;
                // Encode the two components of the four possible pulse phases.
                // Interpolation keeps the boundary between unlike beats smooth.
                byte half = (byte)(strength / 2);
                light.r = strength;
                light.g = phase == 0 ? strength : phase == 2 ? (byte)0 : half;
                light.b = phase == 1 ? strength : phase == 3 ? (byte)0 : half;
            }
        }

        // This settlement has no ambient column network. Project its actual
        // lights only after the exposure mask is complete. The first and
        // second tip both hang inside the lit pleat of the native drawing.
        static Vector2Int FoldTip(int x, int y) => (x,y) switch
        {
            (19,13) => new(4,12), (23,4) => new(10,14), (29,3) => new(7,15),
            (43,3) => new(7,15), (57,5) => new(11,13), (64,6) => new(5,11),
            (11,19) => new(6,13), (58,18) => new(11,17), (39,21) => new(12,13),
            (43,9) => new(6,14), (35,11) => new(8,14), (42,11) => new(6,14),
            (60,19) => new(11,19),
            _ => default
        };

        void LightVillage(GroveVillage plan)
        {
            var lamps = current.GetReadOnlyEntitiesWithPart<LightSourcePart>();
            for (int i=0; i<lamps.Count; i++)
            {
                Entity e = lamps[i];
                bool root = e.BlueprintName == "EarfoldShelf";
                bool awning = e.BlueprintName == plan.FixtureID;
                if (!root && !awning && (plan != GroveVillage.Theatre || e.BlueprintName != plan.FloorID)) continue;
                var c = current.GetEntityCell(e);
                if (c == null || !c.IsVisible || !c.Explored ||
                    exposure[(Zone.Height-1-c.Y)*Zone.Width+c.X].a == 0 ||
                    !FlatPixelFallbackCatalog.CurrentOwner(current,c,e,out _) ||
                    e.GetPart<LightSourcePart>() is not { Enabled:true, Radius:>0, Intensity:>0 } lamp ||
                    lamp.ParentEntity != e || !float.IsFinite(lamp.Intensity)) continue;
                var mount = plan.Lamp(c.X,c.Y);
                Vector2Int tip = plan == GroveVillage.Theatre ? FoldTip(c.X,c.Y) : new Vector2Int(mount.x,mount.y);
                if (tip == default) continue;
                if (c.Level == WalkLevel.Upper)
                {
                    if (plan != GroveVillage.Market || !awning ||
                        !plan.RaisedCanopy(plan.Mark(c.X,c.Y)) ||
                        !PeatWorksRelief.WarmLamp(current,e,out _) ||
                        c.GetTopVisibleObject() != e ||
                        current.GetCell(c.X,c.Y) is not { IsVisible:true, Explored:true } ||
                        current.GetCell(c.X,c.Y-1) is not { IsVisible:true, Explored:true }) continue;
                    tip.y -= ArchwayArt.Lift;
                    int u=c.X*W+tip.x, v=c.Y*H+tip.y;
                    sources.Add(new Source(u,v,(uint)(13*u+7*v),Detail.Gill,Flora.None));
                    ProjectColumnLight(c,lamp,0u,tip);
                    continue;
                }
                if (root || awning)
                {
                    if (plan.Mark(c.X,c.Y) != (awning ? 'a' : '#') ||
                        !PeatWorksRelief.WarmLamp(current,e,out _) ||
                        PeatWorksRelief.VisibleSource(current,c.X,c.Y) != e) continue;
                    int x = c.X*W+tip.x, y = c.Y*H+tip.y;
                    // Match FoldLamp's per-origin phase in both shaders.
                    sources.Add(new Source(x,y,(uint)(13*x+7*y),Detail.Gill,Flora.None));
                }
                else if (c.Y != 11 || c.X is not (35 or 42) || lamp.LightColor != "&C") continue;
                ProjectColumnLight(c,lamp,root || awning ? 0u : 2u, tip);
            }
        }

        bool ResolveColumnLight()
        {
            // Project only disclosed, working sources. Hearth light has no
            // filament and must never enter the mycelium graph.
            foreach(var light in streetLights)
                ProjectColumnLight(light.cell,light.lamp,0,new Vector2Int(8,light.height));
            streetLights.Clear();
            // Wait until the entire exposure mask belongs to this frame.
            // Never query blockers in a hidden or covered intermediate cell.
            foreach (var column in columns)
                ProjectColumnLight(column.cell, column.lamp, column.seed);
            ConnectMycelium();
            columns.Clear();
            if (GroveVillage.Current(current) is { } plan) LightVillage(plan);
            bool changed = false;
            for (int i = 0; i < exposure.Length; i++)
            {
                ref var cell = ref exposure[i];
                Color32 light = cell.a == 0 ? default : columnLight[i];
                if (cell.r == light.r && cell.g == light.g && cell.b == light.b) continue;
                cell = new Color32(light.r, light.g, light.b, cell.a);
                changed = true;
            }
            return changed;
        }

        void UpdateSky(bool changed, bool any)
        {
            maskDirty |= changed;
            if (!outside || !any)
            {
                ExposeFlats(false);
                UnbindGroveBodies();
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

            ExposeFlats(openDesert || feltTown);
            var mode = region switch
            {
                BiomeType.Sodden => Sky.Fen,
                BiomeType.Beating when openDesert => Sky.OpenDesert,
                BiomeType.Beating when !raining => Sky.Dust,
                BiomeType.Spread when townLight => Sky.Shafts,
                BiomeType.Grovelands => Sky.Shafts,
                BiomeType.Stump when mountain == StumpBand.Summit => Sky.Cloud,
                BiomeType.Stump when mountain == StumpBand.Foothills => Sky.Mist,
                _ => Sky.Shade
            };
            float strength = band switch
            {
                DayBand.Height => 1f, DayBand.Dawn => .82f, DayBand.Dusk => .64f, _ => .35f
            };
            if (mode == Sky.Mist) strength *= .55f;
            if (raining) strength *= .70f;
            // Both light passes sample between cells but test sight at the centre.
            bool lit = mode is Sky.Shafts or Sky.Fen;
            if (mode == Sky.Shafts)
            {
                BindRoof(skyMaterial);
                skyMaterial.SetTexture("_GroveDepth", groveDepth);
                if (vegetation && vegetation.TrunkLight is Material wood)
                {
                    BindRoof(wood);
                    wood.SetTexture("_Grain", noise);
                    wood.SetTexture("_Exposure", mask);
                    wood.SetTexture("_GroveDepth", groveDepth);
                    wood.SetFloat("_Seed", salt & 2047);
                }
                BindGroveBodies();
            }
            else
            {
                UnbindGroveBodies();
                skyMaterial.SetVector(GroveLight, Vector4.zero);
            }
            if (mode != Sky.Fen) skyMaterial.SetVector(FenLight, Vector4.zero);
            skyMaterial.SetVector(FenRoom,mode==Sky.Fen?fenRoom:Vector4.zero);
            if (lit) strength = 1;
            else skyMaterial.SetVector(Wind, new Vector4(breeze.x, breeze.y, 0, 0));
            mask.filterMode = lit ? FilterMode.Bilinear : FilterMode.Point;
            bool heat = mode == Sky.Dust && band == DayBand.Height;
            skyMaterial.SetVector("_Air", new Vector4((float)mode, strength, heat ? 1 : 0, salt & 2047));
            sky.enabled = band != DayBand.Dark || mode != Sky.Shade ||
                feltTown && current.ZoneID==StillleafSaltVault.ZoneId;
        }
    }
}

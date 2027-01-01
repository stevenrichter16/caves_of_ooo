using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public partial class EnvironmentSpriteRenderer
    {
        // Record the art we actually submitted. A plant or pool may
        // be under a character, replaced by a path, harvested or out of sight.
        // One texel per cell in tilemap order, one channel per drawing layer.
        readonly Color32[] windArt = new Color32[Zone.Width * Zone.Height];
        Texture2D windMask;
        Color32 occupied;
        bool windDirty;
        // FoliageWind.shader uses 6 through 8 for the rows of one tall tree.
        const byte Grass = 1, Herb = 2, Rush = 3, Shrub = 4, Tree = 5, Crown = 6, Stiff = 9;
        const byte WaterSurface = 10, InletVerge = 11, SandLip = 12, LiveTar = 15,
            GroveFigure = 27, FootFire = 28, StandFire = 29, GuestCloth = 30, HotAsh = 31;
        // Coatings suppress the dry wear, never the grade of its substrate.
        const byte DesertBaseOnly = 128;
        // Independent blue channel, outside the frond bits.
        const byte BrineMargin = 128, WetFeet = 16, FruitingLip = 12;
        static readonly int SaltToSand = Shader.PropertyToID("_SaltToSand");
        static readonly int WaterToSalt = Shader.PropertyToID("_WaterToSalt");
        static readonly int Sail = Shader.PropertyToID("_Sail");
        bool wetLip;
        // Upper bit of the two native ground profiles only. A remembered
        // surface, a coating and a tile with custom art cannot opt in.
        const byte ForestBed = 16;
        // 18..26 on the ground channel. Each slice can recover the
        // same crown, even when the next cell is hidden or overwritten.
        const byte DappleFirst = 18;
        static bool IsTurf(byte ground) => ground==Grass || ground==(ForestBed | Grass);
        static readonly int PoolRoof = Shader.PropertyToID("_PoolRoof");
        static readonly int Reflection = Shader.PropertyToID("_Reflection");
        static readonly int Fruiting = Shader.PropertyToID("_Fruiting");
        static readonly int FlatsRipple = Shader.PropertyToID("_FlatsRipple");
        static readonly int WindClock = Shader.PropertyToID("_Seconds");
        static readonly int WindVector = Shader.PropertyToID("_Wind");
        static readonly int StepCount = Shader.PropertyToID("_StepCount");
        static readonly int StepRings = Shader.PropertyToID("_StepRings");
        Vector4 previousWind, targetWind;
        float windChange;

        static bool OpenPool(Zone zone, Cell cell, Entity owner)
        {
            string liquid = owner?.BlueprintName switch
            {
                "WaterPuddle" or "PeatBog" or "SprayPool" or "SpreadDrawPoint" => "water",
                "MirePool" => "bog-mire",
                "BrinePool" => "brine",
                _ => null
            };
            if (liquid == null || !RegionalAtmosphere.Flowing(owner, liquid)
                || !WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)) return false;
            var state = zone.TileState.Get(cell.X, cell.Y);
            if (state is { Cold: > 0 } || state?.Coatings.Count > 1
                || state?.Coatings.Count == 1 && state.Coatings[0].Id != liquid)
                return false;
            return liquid != "bog-mire" || zone.ZoneID != SoddenDistrictPlan.StopZoneID || FirmMirePart.At(cell) == null;
        }

        // A visitor can own the foreground over the very same pool. A
        // permanent flood also has a real water bed, but no pool entity.
        static bool WaterBed(Zone zone, Cell cell, in FlatPixelGreyboxCell flat, bool coveredBrine)
        {
            if (!(flat.LocalGround && flat.GroundKind == FlatPixelGreyboxGround.Water)
                && !(flat.RepresentedBrine && (flat.Owner?.BlueprintName != "BrinePool" || !flat.ForegroundTile))
                && !coveredBrine) return false;
            foreach (var owner in cell.Objects)
                if (owner.HasPart<LiquidPoolPart>()) return OpenPool(zone, cell, owner);
            var state = zone.TileState.Get(cell.X, cell.Y);
            return state is { Cold: 0 } && FlatPixelStumpMaterialsCatalog.PermanentWater(state);
        }

        static byte PlantProfile(Entity owner)
        {
            if (owner == null || owner.HasTag("Creature") || owner.HasTag("Player")) return 0;
            byte profile = owner.BlueprintName switch
            {
                "Tree" => Tree,
                "Cactus" => Stiff,
                "Hedge" or "Bush" or "BerryBush" or "Saltbriar" or "DryBrush" => Shrub,
                "Reeds" or "LateKnotflaxStand" or "EarlyPitchpodStand" => Rush,
                "MendleafPlant" or "FlowerField" or "CharmFlowers" or "GroveRedGrowth"
                    or "WineLeafSundew" or "TankBrocchinia" or "Greatdew" or "DroseraRing"
                    or "StoneburrPatch" => Herb,
                _ when owner.GetPart<CropPart>() is { GrowthStage: 1 or 2 } => Rush,
                _ when owner.GetPart<FieldHarvestPart>() is { Harvested: false } => Rush,
                _ => 0
            };
            if (profile == 0 || owner.GetPart<DestructiblePart>() is { Gone: true } or { HP: <= 0 }
                || owner.GetPart<ThermalPart>() is { IsAflame: true } || owner.HasEffect<FrozenEffect>()) return 0;
            return profile;
        }

        void ClearWind()
        {
            HideWind();
            hasSnagShade = false;
            System.Array.Clear(Dust.Ground, 0, Dust.Ground.Length);
            System.Array.Clear(windArt, 0, windArt.Length);
            windDirty = true;
        }

        // Only replace a map's own material. Other layers created while
        // the breeze is active must still inherit the original sprite shader.
        sealed class WindLayer
        {
            TilemapRenderer view;
            Material material, original;
            internal Material Receiver => view ? material : null;

            internal void ClearReflections()
            {
                if (material) material.SetFloat(WaderCount, 0);
            }
            readonly bool nearLeaves;

            internal WindLayer(bool nearLeaves = false) => this.nearLeaves = nearLeaves;

            internal Material Base(TilemapRenderer renderer) =>
                view == renderer && material && renderer.sharedMaterial == material ? original : renderer.sharedMaterial;

            bool SelectMap(Tilemap map)
            {
                if (!map) { Hide(); return false; }
                if (!view || view.gameObject != map.gameObject)
                {
                    Hide();
                    if (!map.TryGetComponent(out view)) return false;
                }
                return true;
            }

            // Reuse the unlit shadow layer. No second draw, tile writes
            // or per-tree state. Masonry stays on its original UVs.
            internal void BindSnagShade(Tilemap map)
            {
                if (!SelectMap(map)) return;
                if (!material)
                {
                    var shader = Resources.Load<Shader>("SnagShade");
                    if (!shader || !shader.isSupported) { Hide(); return; }
                    material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                    material.SetVector("_ShadePage",PeatWorksPalette.SnagShadePage);
                }
                Attach(map);
            }

            internal void Bind(Tilemap map, Vector4 channel, Texture2D mask, Texture2D blades = null, Texture2D brush = null, Texture2D floor = null, bool flats = false)
            {
                if (!SelectMap(map)) return;
                if (!material)
                {
                    material = new Material(Resources.Load<Shader>("FoliageWind")) { hideFlags = HideFlags.HideAndDontSave };
                    material.SetTexture("_Plants", mask);
                    material.SetVector("_Channel", channel);
                    if (nearLeaves) material.SetFloat("_NearLeaves", 1);
                }
                material.SetFloat(FlatsRipple, flats ? 1f : 0f);
                if (blades) material.SetTexture("_Blades", blades);
                if (floor) material.SetTexture("_ForestBed", floor);
                if (brush) material.SetTexture(BrushMap, brush);
                Attach(map);
            }

            void Attach(Tilemap map)
            {
                if (view.sharedMaterial != material)
                {
                    original = view.sharedMaterial;
                    view.sharedMaterial = material;
                }
                material.SetMatrix("_WorldToMap", map.transform.worldToLocalMatrix);
                if (nearLeaves && !map.gameObject.activeSelf) map.gameObject.SetActive(true);
            }

            // Branch profiles share a byte with other regions. Clear the
            // previous lip when this layer binds to any other kind of wall.
            internal void SetLip(bool active)
            {
                if (view && material) material.SetFloat(Fruiting, active ? 1f : 0f);
            }

            internal void Reflect(GroveImprint floor, int step)
            {
                if (!material) return;
                if (floor?.Clearing.z == 2)
                {
                    float night = Mathf.Clamp01(step / (float)PeatWorksRelief.DuskSteps);
                    float setting = WorldClock.GetBand(WorldClock.CurrentTick) == DayBand.Dusk ? 1 : 0;
                    material.SetTexture(PoolRoof, floor.Roof);
                    material.SetVector(Reflection, new Vector4(floor.Clearing.w, night, setting,
                        GroveImprint.LowSun(WorldClock.CurrentTick)));
                }
                else material.SetVector(Reflection, Vector4.zero);
            }

            internal void BankLight(BeatingRelief art,bool wet)
            {
                if (!view || !material) return;
                var bed=art.SaltToSand;
                bed.w=art.Step/(float)PeatWorksRelief.DuskSteps;
                material.SetVector(SaltToSand,bed);
                var rim=art.WaterToSalt;
                rim.w=wet ? 1 : 0;
                material.SetVector(WaterToSalt,rim);
            }

            internal void Clearance(Vector2 foot)
            {
                if(view && material)material.SetVector(BankFeet,new Vector4(foot.x,foot.y,0,0));
            }

            internal void DeckClearance(Vector2 foot, Vector2 water)
            {
                if (!view || !material) return;
                // Deck maps already include the one-block lift in their transform.
                bool wet = water.x > 0;
                if (wet) foot = water;
                material.SetVector(BankFeet, foot.x < 0 ? Vector4.zero :
                    new Vector4(foot.x,foot.y-ArchwayArt.Lift,1,wet ? 1 : 0));
            }

            internal void Frame(float time, Vector4 wind)
            {
                if (!view || !material) return;
                material.SetFloat(WindClock, time);
                material.SetVector(WindVector, wind);
            }

            internal void Ripples(Vector4[] rings, int count)
            {
                if (!material) return;
                if (count > 0 && view) material.SetVectorArray(StepRings, rings);
                material.SetFloat(StepCount, view ? count : 0);
            }

            internal void Hide()
            {
                if (nearLeaves && view) view.gameObject.SetActive(false);
                if (view && material && view.sharedMaterial == material) view.sharedMaterial = original;
                view = null;
            }

            internal void Dispose()
            {
                Hide();
                if (material) WeatherPixels.Release(material);
            }
        }

        readonly WindLayer turfWind = new(), plantWind = new(), branchWind = new(), rearWind = new(), deckWind = new(), vergeWind = new();
        readonly WindLayer snagShade = new();
        bool hasSnagShade;

        internal void ObserveWind(Zone zone, Vector2 direction, bool rain, uint seed, float time)
        {
            if (zone != foliageZone || !RenderingEnabled) { HideWind(); return; }
            if (windDirty)
            {
                occupied = default;
                foreach (var art in windArt)
                {
                    occupied.r |= art.r;
                    occupied.g |= art.g;
                    occupied.b |= (byte)(art.b & ~BrineMargin);
                    if(art.a!=SandLip) occupied.a |= art.a;
                }
            }
            // Bare sand still has a breeze even if no wind material is needed.
            float strength = (rain ? 1.35f : .68f) + .45f * Mathf.Clamp01(zone.CurrentWindSpeed / 100f);
            var next = new Vector4(direction.x, -direction.y, strength, seed % 997);
            if (next != targetWind)
            {
                previousWind = targetWind.z == 0 ? next : WindAt(time);
                targetWind = next;
                windChange = time;
            }
            wetLip=rain;
            if (hasSnagShade) snagShade.BindSnagShade(_flatGroundShadowTilemap);
            bool bank=groveBank && upperArt?.Desert==true && upperZone==zone && zone.HasDunePass;
            bool forestBank=groveBank && upperZone==zone && upperArt?.Desert==false;
            if (!forestBank && !bank && (occupied.r | occupied.g | occupied.b | occupied.a) == 0 && !windMask) return;
            if (!windMask)
            {
                windMask = new Texture2D(Zone.Width, Zone.Height, TextureFormat.RGBA32, false, true)
                {
                    name = "Wind surfaces by layer", hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                };
                windDirty = true;
            }
            if (windDirty)
            {
                windMask.SetPixels32(windArt);
                windMask.Apply(false, false);
                windDirty = false;
            }
            if(bank) groveBank.SetTexture("_Plants",windMask);
            if (brushDirty)
            {
                brushMap.Apply(false, false);
                brushDirty = false;
            }
            turfWind.Bind(occupied.r != 0 ? _bgTilemap : null, new Vector4(1,0,0,0), windMask, _peatWorks?.BladeHeights, brushMap,
                DrawingFlats ? _beating.FloorPrint : _peatWorks?.FloorPrint?.Texture, DrawingFlats && _beating.OpenFlats);
            turfWind.Reflect(_peatWorks?.FloorPrint, _peatWorks?.Step ?? 0);
            // At the landing the outermost shore tiles are painted over turf.
            bool oasis=DrawingFlats && _beating.AtOasis;
            vergeWind.Bind(zone.ZoneID == MarketLandingSite.ZoneID || oasis ? _flatGroundDecorationTilemap : null,
                Vector4.zero, windMask,flats:oasis);
            // Only turf samples exposed soil. The three brush layers
            // can use that same sampler for an active fire.
            var fire=DrawingOpenFlats ? _beating.FireSheet : null;
            plantWind.Bind(occupied.g != 0 ? _overlayTilemap : null, new Vector4(0,1,0,0), windMask, brush: brushMap,
                floor:fire, flats:DrawingOpenFlats);
            if (DrawingOpenFlats)
            {
                turfWind.BankLight(_beating,false);
                plantWind.BankLight(_beating,rain);
            }
            branchWind.Bind(occupied.b != 0 ? branches : null, new Vector4(0,0,1,0), windMask);
            branchWind.SetLip(GroveFloor is { GreatFan: { width: > 0 } } floor && floor.Clearing.z == 3);
            rearWind.Bind(occupied.b != 0 ? woodBehind : null, new Vector4(0,0,1,0), windMask);
            deckWind.Bind(occupied.a != 0 || forestBank ? upperObjects : null, new Vector4(0,0,0,1), windMask, brush: brushMap);
            deckWind.DeckClearance(forestBank ? bankFocus : new Vector2(-100,-100),
                forestBank ? secondaryFocus : Vector2.zero);
            groundBrush.Bind(undergrowth, new Vector4(0,-1,0,0), windMask, brush: brushMap,floor:fire);
            deckBrush.Bind(upperGrowth, new Vector4(0,0,0,-1), windMask, brush: brushMap);
            groundTips.Bind(lowLeaves, new Vector4(0,1,0,0), windMask, brush: brushMap,floor:fire,flats:DrawingOpenFlats);
            deckTips.Bind(upperLeaves, new Vector4(0,0,0,1), windMask, brush: brushMap);
        }

        // Keep the phase of a gust across weather changes. A new bearing
        // takes over at the lull rather than sweeping the wave across the map.
        internal Vector4 WindAt(float time)
        {
            float t = (time - windChange) / 1.2f;
            if (t >= 1) return targetWind;
            if (previousWind.x == targetWind.x && previousWind.y == targetWind.y)
                return Vector4.Lerp(previousWind, targetWind, Mathf.SmoothStep(0, 1, t));
            var wind = t < .5f ? previousWind : targetWind;
            wind.z *= Mathf.SmoothStep(0, 1, Mathf.Abs(2*t - 1));
            return wind;
        }

        internal Material GroveDeckLight => GroveFloor?.Clearing.z > 0 ? deckWind.Receiver : null;

        internal void WindFrame(float time)
        {
            AdvanceWaterSteps(time);
            var wind = WindAt(time);
            if(groveBank && upperArt?.Desert==true && (upperZone.HasDunePass || upperZone.HasWaystation))
            {
                groveBank.SetVector(Sail,upperArt.Breeze(time,wind,wetLip));
                groveBank.SetFloat(WindClock,time);
                groveBank.SetVector(WindVector,wind);
            }
            turfWind.Frame(time, wind);
            if (hasSnagShade) snagShade.Frame(time, wind);
            vergeWind.Frame(time, wind);
            plantWind.Frame(time, wind);
            branchWind.Frame(time, wind);
            rearWind.Frame(time, wind);
            deckWind.Frame(time, wind);
            groundBrush.Frame(time, wind);
            deckBrush.Frame(time, wind);
            groundTips.Frame(time, wind);
            deckTips.Frame(time, wind);
        }

        internal void HideWind()
        {
            Dust.Clear();
            if (targetWind.z != 0) ClearBrushMap();
            targetWind = default;
            if (stepCount != 0) System.Array.Clear(steps, 0, stepCount);
            stepCount = 0;
            ShowSteps(0);
            ShowLandings(0);
            ClearWaders();
            turfWind.Hide();
            snagShade.Hide();
            vergeWind.Hide();
            plantWind.Hide();
            branchWind.Hide();
            rearWind.Hide();
            deckWind.Hide();
            groundBrush.Hide();
            deckBrush.Hide();
            groundTips.Hide();
            deckTips.Hide();
        }

        void DisposeWind()
        {
            turfWind.Dispose();
            snagShade.Dispose();
            vergeWind.Dispose();
            plantWind.Dispose();
            branchWind.Dispose();
            rearWind.Dispose();
            deckWind.Dispose();
            groundBrush.Dispose();
            deckBrush.Dispose();
            groundTips.Dispose();
            deckTips.Dispose();
            if (brushMap) WeatherPixels.Release(brushMap);
            if (windMask) WeatherPixels.Release(windMask);
        }
    }
}

using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using static CavesOfOoo.Rendering.WeatherPixels;

namespace CavesOfOoo.Rendering
{
    // The world supplies the weather and visible sources. A separate,
    // seekable clock animates them while the game waits for player input.
    internal sealed partial class RegionalAtmosphere : IDisposable
    {
        const int W = 16, H = 24, Count = Zone.Width * Zone.Height;
        const int Width = W * Zone.Width, Height = H * Zone.Height;
        const int FramesPerSecond = 24;
        readonly Transform grid;
        readonly EnvironmentSpriteRenderer vegetation;
        readonly Color32[] exposure = new Color32[Count];
        readonly byte[] shelter = new byte[Count];
        readonly List<Source> sources = new(96);
        Zone current;
        BiomeType region;
        StumpBand mountain;
        DayBand band;
        bool raining, active, outside, townLight;
        int window;
        long lastFrame;
        double seconds;
        Vector2 breeze;
        uint salt;
        WeatherPixels pixels;

        enum Detail : byte { None, Bubbles, Spray, Drip, Hearth, Sparks, ReedGlow, Gill, Rill }
        readonly struct Source
        {
            internal readonly int X, Y;
            internal readonly uint Seed;
            internal readonly Detail Kind;
            internal readonly Flora Plant;
            internal Source(int x, int y, uint seed, Detail kind, Flora plant)
            { X = x; Y = y; Seed = seed; Kind = kind; Plant = plant; }
        }

        internal RegionalAtmosphere(Transform grid, EnvironmentSpriteRenderer vegetation = null)
        {
            this.grid = grid;
            this.vegetation = vegetation;
            HarvestablePart.Picked += OnPicked;
        }

        // A fullscreen page temporarily owns the world canvas. Reobserve
        // visibility on return, retaining the integrated wind and cloud state.
        internal void Suspend()
        {
            UnbindGroveBodies();
            picks.Clear();
            ClearWaterline();
            pixels?.Hide();
            if (vegetation) vegetation.HideWind();
            if (sky) sky.enabled = false;
            ExposeFlats(false);
            window = -1;
            lastFrame = -1;
        }

        internal void Hide()
        {
            Suspend();
            current = null;
            skySpeed = 0;
        }

        void Enter(Zone zone)
        {
            Hide();
            current = zone;
            var map = WorldLocationContext.For(zone)?.WorldMap;
            var p = WorldMap.FromZoneID(zone.ZoneID);
            active = map != null && p.z >= 0 && WorldMapAuthoring.InBounds(p.x, p.y);
            if (!active) return;
            outside = p.z == 0;
            region = outside ? map.GetBiome(p.x, p.y) : BiomeType.Cave;
            // Only an authored bleed can break the silence of the Overwrit.
            active = region != BiomeType.Overwrit;
            mountain = region == BiomeType.Stump ? StumpBands.BandAt(p.x, p.y) : StumpBand.None;
            salt = Mix((uint)(p.x + p.y * WorldMap.Width + 1) ^ (uint)map.Seed * 131u);
            skyOrigin = new Vector2(Width*p.x + (map.Seed & 1023),Height*p.y + ((map.Seed >> 10) & 1023));
            window = -1;
        }

        internal void Present(Zone zone, int tick, double time, bool worldPainted)
        {
            if (zone == null) { Hide(); return; }
            if (zone != current) { Enter(zone); worldPainted = true; }
            if (!active) return;

            int next = tick / RegionalWeather.WindowTicks;
            DayBand hour = WorldClock.GetBand(tick);
            if (next != window || hour != band)
            {
                window = next;
                band = hour;
                raining = outside && RegionalWeather.Current(zone, tick, RegionalWeather.PolicyVersion).Raining;
                worldPainted = true;
            }
            long frame = (long)(time * FramesPerSecond);
            if (!worldPainted && lastFrame == frame)
            {
                if(wading.Count!=0)Waterline(tick,time,false);
                return;
            }
            seconds = frame / (double)FramesPerSecond;
            lastFrame = frame;
            if (worldPainted) Observe();
            if(wading.Count!=0)Waterline(tick,time,worldPainted);
            if (sky && sky.enabled && (townLight || openDesert || feltTown || region is BiomeType.Grovelands or BiomeType.Sodden))
                SetSkyLight(tick);

            if (sky && sky.enabled) skyMaterial.SetFloat(Clock, (float)seconds);
            if (outside && vegetation) vegetation.WindFrame((float)seconds);
            if (!outside && sources.Count == 0) { pixels?.Hide(); return; }
            // Air clears the raised masonry (4). Characters and targeting
            // stay in front. The visibility mask applies to every stroke.
            pixels ??= new WeatherPixels(grid, "Regional atmosphere", AnimatedEntityRenderer.BodySortingOrder - 1);
            pixels.Begin();
            if (outside) Air();
            if (region == BiomeType.Grovelands) DrawMycelium(tick);
            if (outside && vegetation) vegetation.Dust.Draw(this, tick);
            foreach (var source in sources)
            {
                int x = source.X, y = source.Y;
                uint seed = source.Seed;
                switch (source.Kind)
                {
                    case Detail.Bubbles: Bubbles(x, y, seed); break;
                    case Detail.Spray: Cascade(x, y, seed); break;
                    case Detail.Drip: Drip(x, y, seed); break;
                    case Detail.Sparks: Sparks(x, y, seed); break;
                    case Detail.ReedGlow: ReedGlow(x, y, seed); break;
                    case Detail.Hearth: Hearth(x, y, seed); break;
                    case Detail.Gill: Gill(x, y, seed); break;
                    case Detail.Rill: Rill(x, y); break;
                    default: AnimatePlant(source.Plant, x, y, seed); break;
                }
            }
            DrawPicks();
            pixels.Submit();
        }

        // This runs after the FOV pass, never on an idle animation frame.
        void Observe()
        {
            int direction = current.CurrentWindSpeed > 0 ? GasSystem.WindDirectionToIndex(current.CurrentWindDirection) : -1;
            if (direction < 0) breeze = new Vector2(-.98f, .20f); // Match the slant of the regional rain.
            else
            {
                float angle = direction * Mathf.PI / 4;
                breeze = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
            }

            sources.Clear();
            wading.Clear();
            openDesert=region==BiomeType.Beating && vegetation && vegetation.DrawingFlats &&
                FlatPixelBeatingMaterialsCatalog.IsSupportedZone(current);
            feltTown=region==BiomeType.Beating && !openDesert && vegetation && vegetation.DrawingFlats &&
                current.UpperLayout==null && BeatingRelief.HasShelters(current);
            if(feltTown)campLights=secondHearth=new Vector4(-256,-256,-256,-256);
            townLight = (region == BiomeType.Spread || current.ZoneID==CinderholdCompositionPlan.ZoneID)
                && vegetation && vegetation.HasTown(current);
            bool grove = townLight || region == BiomeType.Grovelands;
            if (grove)
            {
                streetLights.Clear();
                ClearColumnLight();
                ClearGroveDepth();
            }
            if (outside) RegionalRain.ProjectShelter(current, shelter, true);
            bool hasDecks = current.UpperLayout != null;
            bool fen = region == BiomeType.Sodden;
            bool summit = mountain == StumpBand.Summit;
            bool surfaces = fen && vegetation;
            bool wood = grove && vegetation;
            bool house = townLight && !hasDecks &&
                current.ZoneID is MarrowstyeCompositionPlan.ZoneID or QuillholdCompositionPlan.ZoneID
                    or TallyCompositionPlan.ZoneID or SumpholdCompositionPlan.ZoneID or SlipEastLighting.ZoneId;
            if (townLight && current.ZoneID==QuillholdCompositionPlan.ZoneID)
                writingLight = CopyLampPositions(current);
            bool archiveRiver=feltTown && current.ZoneID==StillleafSaltVault.ZoneId;
            bool sillFord=townLight && !hasDecks && current.ZoneID==WorldMap.StartingZoneID;
            var dig=surfaces && !hasDecks ? vegetation.DigAt(current) : null;
            fenRoom=dig==null?Vector4.zero:new Vector4(dig.Rooms[0].X*W,
                (dig.Rooms[1].DoorX+.5f)*W,(dig.Rooms[2].DoorX+.5f)*W,dig.Rooms[0].Width*W);
            bool yardWater=sillFord || dig!=null || house && current.ZoneID==SumpholdCompositionPlan.ZoneID ||
                townLight && !hasDecks && current.ZoneID is TineCompositionPlan.ZoneID or "Overworld.5.9.0" or SlipEastLighting.ZoneId;
            bool slip=house && current.ZoneID==SlipEastLighting.ZoneId;
            bool tallyHearth=house && current.ZoneID==TallyCompositionPlan.ZoneID;
            if(tallyHearth)writingLight=new Vector4(-128,-128,-128,-128);
            bool changed = false, any = false;
            for (int y = 0; y < Zone.Height; ++y)
            for (int x = 0; x < Zone.Width; ++x)
            {
                var cell = current.GetCell(x, y);
                int key = y * Zone.Width + x;
                int slot = (Zone.Height - 1 - y) * Zone.Width + x;
                bool open = outside
                    ? shelter[key] == 0 && Exposed(current, cell, false)
                    : cell.IsVisible && cell.Explored;
                var deck = open && hasDecks ? current.GetCell(x, y, WalkLevel.Upper) : null;
                if (outside && deck != null) open = Exposed(current, deck, false);
                ref var sample = ref exposure[slot];
                // Clear old channels even under cover. A former column of
                // grove light cannot become water or a break in the cloud.
                Color32 next = fen || summit || openDesert || feltTown ? default : sample;
                next.a = open ? (byte)255 : (byte)0;
                // Keep the drawn top of a visible canopy in the same light
                // as its bank. Its covered ground admits no air. Both levels
                // must be disclosed, even at the back of a raised surface.
                if (!open && openDesert && hasDecks && shelter[key]!=0 && Exposed(current,cell,false) &&
                    Exposed(current,current.GetCell(x,y,WalkLevel.Upper),false)) next.r=Raised;
                // A river can undercut the lower row of a Sill room. Keep
                // foot contact without opening the roof to rain or sunlight.
                if(dig!=null && !open && cell is { IsVisible:true, Explored:true, IsInterior:true })
                {
                    // The fen reserves 255 for water. Low values mark
                    // disclosed, covered floor and its furniture only.
                    var room=vegetation.GroveAt(current,key,slot);
                    if(room is GroveSurface.Building or GroveSurface.Ground)
                    {
                        next.r=room==GroveSurface.Building?(byte)12:(byte)6;
                        any=true;
                    }
                }
                if(sillFord && !open && cell is { IsVisible:true, Explored:true, IsInterior:true } &&
                    vegetation.ShowsWater(current,slot))
                {
                    any=true;
                    // The reflected bank light may reach the surface at the
                    // threshold. Leave the weather exposure channel closed.
                    groveNext[slot]=GroveSurface.Water;
                    var contact=cell.GetTopVisibleObject();
                    if(contact!=null && FlatPixelFallbackCatalog.CurrentOwner(current,cell,contact,out _))
                    {
                        if(contact.HasTag("Player") || contact.HasTag("Creature"))RiverContact(cell,contact,5);
                        else if(contact.BlueprintName=="Chair")RiverContact(cell,contact,7);
                    }
                }
                if(feltTown && !open && cell is { IsVisible:true, Explored:true, IsInterior:true })
                {
                    any=true;
                    var inside=cell.GetTopVisibleObject();
                    ShelterLight(cell,inside,ref next);
                    if(archiveRiver)RiverContact(cell,inside,next.g);
                }
                if (house && !open && cell is { IsVisible:true, Explored:true, IsInterior:true })
                {
                    // A cut window admits light. It does not expose a covered
                    // floor to weather, lamp propagation or outdoor foliage.
                    var inside=vegetation.GroveAt(current,key,slot);
                    if(inside!=GroveSurface.Closed)
                    {
                        groveNext[slot]=inside==GroveSurface.Building ? GroveSurface.InteriorPost : GroveSurface.Interior;
                        if(tallyHearth && writingLight.x<0)
                        {
                            // One hearth in the sleeping tent. Only spill
                            // a pool of light while its real fire is seen.
                            foreach(var source in cell.Objects)
                            {
                                if(source?.BlueprintName!="Campfire" ||
                                    !FlatPixelFallbackCatalog.CurrentOwner(current,cell,source,out _) ||
                                    !FlatPixelSettlementGroundCatalog.IsOrdinaryHearth(source) ||
                                    !BeatingRelief.LiveCampfire(source))continue;
                                writingLight=new Vector4(x*16+8,y*24+13,-128,-128);
                                break;
                            }
                        }
                        any=true;
                    }
                }
                if (open)
                {
                    any = true;
                    // Neither reflections nor undergrowth belong on the span.
                    Entity reed = null;
                    if (surfaces && deck == null)
                    {
                        if (vegetation.ShowsWater(current, slot)) next.r = 255;
                        reed = vegetation.CoveredReed(current, slot);
                    }
                    if (wood && deck == null) ObserveGroveDepth(key, slot);
                    var surface = deck ?? cell;
                    var owner = reed ?? surface.GetTopVisibleObject();
                    // An exposed, visible flyer can cross the bright upper bank.
                    // Reuse the sky sample. A wingbeat never dirties this mask.
                    if (summit && owner?.BlueprintName is ("SimaSteward" or "CaveBat")
                        && owner.GetPart<DestructiblePart>() is not ({ Gone: true } or { HP: <= 0 })
                        && FlatPixelFallbackCatalog.CurrentOwner(current, surface, owner, out _))
                        next.b = 255;
                    if(yardWater && owner!=null && (owner.HasTag("Creature") || owner.HasTag("Player")) &&
                        FlatPixelFallbackCatalog.CurrentOwner(current,surface,owner,out _))
                        RiverContact(surface,owner,5);
                    if(openDesert) ExposedDesert(surface,owner,slot,ref next);
                    else if(feltTown)
                    {
                        ShelterLight(surface,owner,ref next);
                        if(archiveRiver)RiverContact(surface,owner,next.g);
                        // Only a currently presented, permanent river. The partial
                        // chair, person or post remains at the real object cell.
                        if(archiveRiver && vegetation.ShowsWater(current,slot) &&
                            FlatPixelSillRiverCatalog.PermanentWater(current.TileState.Get(x,y)))
                            next.b=255;
                    }
                    if(slip && x is >=43 and <=49 && y is 10 or 14)
                    {
                        // Beside the road, not a blockade. A walker can stand
                        // on a lamp. Let the real wick light the moving feet.
                        foreach(var post in surface.Objects)
                            if(PeatWorksRelief.EastLamp(current,surface,post,out bool lit) && lit)
                            {
                                streetLights.Add((surface,post.GetPart<LightSourcePart>(),8));
                                break;
                            }
                    }
                    ObserveSource(surface, owner, key, ref next);
                }
                if (sample.a == next.a && sample.r == next.r && sample.g == next.g && sample.b == next.b) continue;
                sample = next;
                changed = true;
            }
            if (grove)
            {
                ResolveGroveDepth();
                changed |= ResolveColumnLight();
            }
            if(wading.Count==0 && surfaceBreak!=null && lastWave>=0)ClearWaterline();
            UpdateSky(changed, any);
            if (outside && vegetation) vegetation.ObserveWind(current, breeze, raining, salt, (float)seconds);
        }

        void ObserveSource(Cell cell, Entity owner, int key, ref Color32 sample)
        {
            if (owner == null) return;
            var plant = Plant(owner);
            Detail kind = owner.BlueprintName switch
            {
                "Reeds" when region == BiomeType.Sodden => Detail.ReedGlow,
                "GroveSeep" when GroveVillage.Current(current) != null &&
                    Flowing(owner,"water") && FlatPixelGroveVillageCatalog.SpringState(cell,owner) == 0 => Detail.Rill,
                "MirePool" when region == BiomeType.Sodden && Flowing(owner, "bog-mire") => Detail.Bubbles,
                "PeatBog" when region == BiomeType.Sodden && Flowing(owner, "water") => Detail.Bubbles,
                "SprayPool" when region == BiomeType.Stump && Flowing(owner, "water") => Detail.Spray,
                "Stalagmite" or "IceStalactite" when !outside => Detail.Drip,
                "HearthPatch" when !outside && owner.GetPart<LightSourcePart>() is { Enabled: true, Intensity: > 0, Radius: > 0 } => Detail.Hearth,
                "Campfire" when owner.GetPart<CampfirePart>() is { FiniteCooking: false }
                    && owner.GetPart<ThermalPart>() is { IsAflame: true }
                    && owner.GetPart<FuelPart>() is { IsExhausted: false } => Detail.Sparks,
                _ => Detail.None
            };
            if(townLight && VillageLight(current.ZoneID)>0 && cell.Level==WalkLevel.Ground &&
                (kind==Detail.Sparks || owner.BlueprintName=="WatchLantern") &&
                FlatPixelFallbackCatalog.CurrentOwner(current,cell,owner,out _) &&
                owner.GetPart<DestructiblePart>() is not ({Gone:true} or {HP:<=0}) &&
                PeatWorksRelief.WarmLamp(current,owner,out _))
                streetLights.Add((cell,owner.GetPart<LightSourcePart>(),kind==Detail.Sparks?12:8));
            bool snag = region == BiomeType.Sodden && owner.BlueprintName == "DeadTree";
            // Finite cooking fires can give off light below the permanent
            // campfire's flame threshold. Use the hearth's own fuel/heat rule.
            bool hearth = region == BiomeType.Sodden && owner.BlueprintName == "FieldCampfire"
                && owner.GetPart<HearthGlowPart>()?.Burning() == true;
            if (kind == Detail.None && plant == Flora.None && !snag && !hearth) return;
            if (owner.GetPart<DestructiblePart>() is { Gone: true } or { HP: <= 0 }
                || !FlatPixelFallbackCatalog.CurrentOwner(current, cell, owner, out _)) return;
            if (snag || kind == Detail.ReedGlow) sample.g = 255;
            if (region == BiomeType.Sodden && (kind == Detail.Sparks || hearth)
                && PeatWorksRelief.WarmLamp(current, owner, out float strength))
                sample.b = (byte)R(255 * strength);
            if (snag || hearth) return;
            // Static items on a deck do not have the actors' foot inset.
            int lift = cell.Level == WalkLevel.Upper ? ArchwayArt.Lift : 0;
            uint seed = Mix(salt ^ (uint)key);
            sources.Add(new Source(cell.X * W + 8, cell.Y * H + 12 - lift, seed, kind, plant));
            if (region == BiomeType.Grovelands && plant == Flora.Column)
                columns.Add((cell, owner.GetPart<LightSourcePart>(), seed));
        }

        internal static bool Flowing(Entity owner, string liquid)
        {
            var pool = owner.GetPart<LiquidPoolPart>();
            if (pool is not { Volume: > 0 } || pool.ParentEntity != owner || pool.LiquidId != liquid
                || owner.HasEffect<FrozenEffect>()) return false;
            var thermal = owner.GetPart<ThermalPart>();
            return thermal == null || thermal.Temperature > thermal.FreezeTemperature && !thermal.IsAflame;
        }

        static int R(float value) => Mathf.RoundToInt(value);
        void Dot(int x, int y, int rgb, int alpha) => Ink(x, y, 1, 1, rgb, alpha);

        // Split at tile boundaries. A plume crossing a roof or a sightline
        // can never mark even a single pixel of the undisclosed cell.
        void Ink(int x, int y, int w, int h, int rgb, int alpha)
        {
            if (alpha <= 0) return;
            var color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)Math.Min(255, alpha));
            int right = Math.Min(Width, x + w), bottom = Math.Min(Height, y + h);
            for (int top = Math.Max(0, y), end; top < bottom; top = end)
            {
                end = Math.Min(bottom, (top / H + 1) * H);
                int row = (Zone.Height - 1 - top / H) * Zone.Width;
                for (int left = Math.Max(0, x), stop; left < right; left = stop)
                {
                    stop = Math.Min(right, (left / W + 1) * W);
                    if (exposure[row + left / W].a > 0)
                        pixels.Rect(left, top, stop - left, end - top, color);
                }
            }
        }

        public void Dispose()
        {
            HarvestablePart.Picked -= OnPicked;
            Hide();
            pixels?.Dispose();
            surfaceBreak?.Dispose();
            if (sky) Release(sky.gameObject);
            if (skySprite) Release(skySprite);
            if (skyMaterial) Release(skyMaterial);
            if (daylightMaterial) Release(daylightMaterial);
            if (mask) Release(mask);
            if (noise) Release(noise);
            ReleaseGroveDepth();
        }
    }
}

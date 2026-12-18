namespace CavesOfOoo.Core
{
    // One impression in a particular patch of sand. No reference to a live
    // animal, its destination or its intent survives the step.
    public sealed class SandPrintPart : Part
    {
        public override string Name => "SandPrint";
        public int Stamp, X, Y, DX, DY;
        public string Basin;
        internal const int Limit = 24;
        internal const int Lifetime = WorldClock.DayLengthTicks / 100;
        internal enum Depth { None, Fresh, Faint }

        static bool Dry(OverworldZoneManager world, int now)
        {
            var weather = RegionalWeather.At(world.WorldSeed, BiomeType.Beating, now, RegionalWeather.PolicyVersion);
            return weather.Valid && weather.Season == 3 && !weather.Raining;
        }

        static Entity LooseSand(Zone zone, Cell at)
        {
            if (at == null || at.ParentZone != zone || zone.TileState.Get(at.X,at.Y) is { IsEmpty:false }
                || BeatingWildGround.Bed(at) is not { } floor
                || floor.GetIntProperty(BeatingPassageBuilder.Surface) != (int)BeatingSurface.Sand
                || floor.GetPart<RenderPart>() is not { Visible:true }
                || !floor.HasTag("Terrain") || floor.GetPart<PhysicsPart>() is not { Solid:false, Takeable:false })
                return null;
            foreach (var e in at.Objects)
                if (e != floor && (e.HasTag("Wall") || e.BlueprintName is "SaltCrust" or "SandstoneFloor"
                    or "RoadStone" or "DuneCrest" or "Floor")) return null;
            return floor;
        }

        static bool Stride(int dx,int dy) => dx is >=-1 and <=1 && dy is >=-1 and <=1 && (dx!=0 || dy!=0);

        internal static void Wash(Cell cell)
        {
            foreach(var e in cell.Objects)
                if(e.GetPart<SandPrintPart>() is { } sign)e.RemovePart(sign);
        }

        // Only committed, voluntary adjacent steps arrive here. Ordinary
        // and glass scorpions share the same low gait. Neither a carried
        // sting nor an equipped weapon can supply an animal's anatomy.
        internal static void OnStep(Entity walker, Zone zone, Cell from, int dx, int dy)
        {
            if (walker.BlueprintName is not ("Scorpion" or "GlassScorpion") || from == null || !Stride(dx,dy)
                || !walker.HasTag("Creature") || !walker.HasPart<Body>() || walker.HasTag("Flying")
                || walker.GetPart<RenderPart>() is not {Visible:true} || walker.GetStat("Hitpoints") is not { Value:>0 }
                || zone.GetEntityCell(walker) != zone.GetCell(from.X+dx,from.Y+dy)) return;
            int now=WorldClock.CurrentTick;
            var world=WorldLocationContext.For(zone);
            if (WorldClock.GetBand(now)==DayBand.Height || !BeatingWildGround.Wild(world,zone)
                || !Dry(world,now) || LooseSand(zone,from) is not { } floor) return;

            var sign=floor.GetPart<SandPrintPart>();
            if (sign == null)
            {
                // The zone's live membership index also covers saved tracks.
                // Replace the oldest stamp first, independent of load order.
                var patches=zone.GetReadOnlyEntitiesWithPart<SandPrintPart>();
                if (patches.Count>=Limit)
                {
                    SandPrintPart oldest=null;
                    foreach (var patch in patches)
                    {
                        var p=patch.GetPart<SandPrintPart>();
                        if (oldest==null || p.Stamp<oldest.Stamp || (p.Stamp==oldest.Stamp
                            && p.Y*Zone.Width+p.X < oldest.Y*Zone.Width+oldest.X)) oldest=p;
                    }
                    var cell=zone.GetEntityCell(oldest.ParentEntity);
                    oldest.ParentEntity.RemovePart(oldest);
                    if(cell is {IsVisible:true,Explored:true}) ZoneRenderHooks.MarkCellDirty(cell,"Old sand prints");
                }
                sign=new SandPrintPart();
                floor.AddPart(sign);
            }
            sign.Basin=zone.ZoneID; sign.X=from.X; sign.Y=from.Y;
            sign.DX=dx; sign.DY=dy; sign.Stamp=now;
            // Movement already dirties the source and destination.
        }

        internal Depth At(Zone zone, int tick)
        {
            if (Stamp<0 || tick<Stamp || tick-Stamp>=Lifetime || !Stride(DX,DY)
                || zone==null || zone.ZoneID!=Basin || !zone.InBounds(X,Y)
                || ParentEntity==null || zone.GetEntityCell(ParentEntity)!=zone.GetCell(X,Y)) return Depth.None;
            var world=WorldLocationContext.For(zone);
            // A print lasts less than one weather window. At most one
            // boundary can intervene, even on a fresh Continue.
            if (!BeatingWildGround.Wild(world,zone) || !Dry(world,tick) || LooseSand(zone,zone.GetCell(X,Y))!=ParentEntity)
                return Depth.None;
            return tick-Stamp<Lifetime/2 ? Depth.Fresh : Depth.Faint;
        }

        internal static string Read(Zone zone,Cell cell)
        {
            if (!BeatingCompositionPlan.IsWildernessZone(zone?.ZoneID) || !CellStatusReadout.IsDisclosedCell(zone,cell))return null;
            foreach(var e in cell.Objects)
            {
                if (e.GetPart<SandPrintPart>() is not { } sign)continue;
                var depth=sign.At(zone,WorldClock.CurrentTick);
                if(depth!=Depth.None)
                {
                    string ns=sign.DY<0?"north":sign.DY>0?"south":"";
                    string ew=sign.DX<0?"west":sign.DX>0?"east":"";
                    return (depth==Depth.Fresh?"fresh":"faint")+" scorpion tracks heading "+ns+ew;
                }
            }
            return null;
        }
    }
}

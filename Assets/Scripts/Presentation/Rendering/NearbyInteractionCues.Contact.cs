using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class NearbyInteractionCues
    {
        // Keep in sync with the shapes in NearbyOutline.shader. Each represents
        // a visible cell, never the area covered by a canopy or a drop shadow.
        internal enum Shape { Body, Roots, Tree, Wall, Bank, Shore, Tread, Underfoot, Brine, Striking, Weft }

        internal readonly struct Contact
        {
            internal readonly Cell Cell;
            internal readonly Entity Owner;
            internal readonly Shape Kind;
            internal Contact(Cell cell, Entity owner, Shape kind)
            { Cell=cell; Owner=owner; Kind=kind; }
        }

        static bool Disclosed(Zone zone, Cell cell) =>
            cell is { IsVisible:true, Explored:true } && FlatPixelFallbackCatalog.CurrentCell(zone,cell);

        static bool OpenGround(Entity owner, RenderPart render)
        {
            if (owner.HasTag("Wall") || owner.HasTag("Solid") || owner.HasTag("Creature")
                || owner.HasTag("Item") || owner.GetPart<PhysicsPart>()?.Solid==true) return false;
            // A floor can be interactive (planting, digging) and still be
            // empty space. Ordinary painted paths and field markers stay quiet.
            return owner.BlueprintName is "Grass" or "Sand" or "RoadStone" or "SaltCrust" or "TepuiStone"
                or "Floor" or "StoneFloor" or "SandstoneFloor" or "LimestoneFloor" or "ShaleFloor"
                or "SlateFloor" or "QuartziteFloor" or "ObsidianFloor" or "SealedLibraryFloor"
                or "OverwritGround" or "FellingBarePosition" or "CampfireGroundMarker"
                or "WellGroundMarker" or "OvenGroundMarker" or "LanternGroundMarker"
                || owner.HasTag("Floor") && !owner.HasTag("Stairs") && render.RenderLayer==0;
        }

        static bool Water(Zone zone, Cell cell)
        {
            if (cell == null || cell.Level!=WalkLevel.Ground || !Disclosed(zone,cell)) return false;
            var state=zone.TileState.Get(cell.X,cell.Y);
            if (state!=null)
                foreach (var coating in state.Coatings)
                    if (coating.Turns>0 && coating.Id=="water") return true;
            return false;
        }

        // Called only after Refresh validates the player and the live zone.
        // Geometry and the action menu keep their own range and targeting rules.
        internal static bool TryContact(Zone zone, Cell here, Entity player, int x, int y, out Contact result)
        {
            result=default;
            if (x<here.X-1 || x>here.X+1 || y<here.Y-1 || y>here.Y+1) return false;
            var layout=zone.UpperLayout;
            bool connected=layout!=null && layout.TryStair(here.X,here.Y,out var other) && other==(x,y);
            var cell=connected ? zone.StepDestination(here,x,y) : zone.GetCell(x,y,here.Level);
            if (!Disclosed(zone,cell)) return false;

            if (cell==here)
            {
                // Retain the existing underfoot ring for subjects buried
                // under the player's own sprite. Plain scenery never gets it.
                if (!UnderfootTarget(zone,cell,player,out var item)) return false;
                result=new Contact(cell,item,Shape.Underfoot);
                return true;
            }

            // A support blocks the ground column. A bridge span leaves it
            // open and keeps its occupants separate from the upper floor.
            if (cell.IsFoundation)
            {
                result=new Contact(cell,null,Shape.Bank);
                return true;
            }
            var owner=WorldInteractionSystem.ResolveTarget(cell,player);
            if (owner!=null && !owner.HasTag("Player")
                && FlatPixelFallbackCatalog.CurrentOwner(zone,cell,owner,out var render)
                && !OpenGround(owner,render))
            {
                // Show the first step from land or water. Once on a pier,
                // avoid a box around every intact board of the same deck.
                if(owner.BlueprintName=="Duckboard" && zone.ZoneID==TineCompositionPlan.ZoneID &&
                    PeatWorksRelief.TownAt(zone)==TownStyle.Tine &&
                    FlatPixelSoddenTravelCatalog.IsDisclosedBoard(zone,cell,owner,out _) &&
                    FlatPixelSoddenTravelCatalog.IsDisclosedBoard(zone,here,player,out _))
                    return false;

                // The ford is one continuous surface. Its ordinary pools
                // mark the boundary once, never a grid around a swimmer.
                // Keep distinct stocks, items and hazards individually legible.
                if(owner.BlueprintName=="WaterPuddle" &&
                    ((zone.ZoneID==WorldMap.StartingZoneID && PeatWorksRelief.TownAt(zone)==TownStyle.Sill &&
                      FlatPixelSillRiverCatalog.VisibleRiver(zone,cell.X,cell.Y)) ||
                     (zone.ZoneID is TineCompositionPlan.ZoneID or "Overworld.5.9.0" &&
                      PeatWorksRelief.TownAt(zone) is TownStyle.Tine or TownStyle.Posy &&
                      PeatWorksRelief.ShorePool(zone,cell.X,cell.Y))) &&
                    !owner.HasPart<RiverClayShelfPart>() && !owner.HasPart<RiverFrostLichenPart>())
                {
                    if(Water(zone,here))return false;
                    result=new Contact(cell,null,Shape.Shore);
                    return true;
                }
                var shape=owner.BlueprintName=="Tree" ? Shape.Tree
                    : owner.HasTag("Wall") ? Shape.Wall : Shape.Body;
                result=new Contact(cell,owner,shape);
                return true;
            }
            if (layout!=null && layout.TryStair(x,y,out _))
            {
                result=new Contact(cell,null,Shape.Tread);
                return true;
            }
            if (!Water(zone,cell) || Water(zone,here)) return false;
            result=new Contact(cell,null,Shape.Shore);
            return true;
        }

        static bool Joins(Zone zone, in Contact contact, int dx, int dy)
        {
            var c=contact.Cell;
            var next=zone.GetCell(c.X+dx,c.Y+dy,c.Level);
            if (!Disclosed(zone,next)) return false;
            if (contact.Kind==Shape.Shore) return Water(zone,next);
            if (contact.Kind==Shape.Bank) return next.IsFoundation;
            var other=next.GetTopVisibleObject();
            return other!=null && other.BlueprintName==contact.Owner.BlueprintName
                && other.HasTag("Wall") && !other.HasTag(WorldInteractionSystem.WorldMetadataTag)
                && FlatPixelFallbackCatalog.CurrentOwner(zone,next,other,out _);
        }

        static Vector4 Edges(Zone zone, in Contact contact)
        {
            var cell=contact.Cell;
            if (contact.Kind==Shape.Tread && zone.UpperLayout.TryStair(cell.X,cell.Y,out var end))
                return new Vector4(end.x-cell.X,end.y-cell.Y,cell.Level==WalkLevel.Upper ? 1 : 0,0);
            if (contact.Kind is not (Shape.Shore or Shape.Bank or Shape.Wall)) return Vector4.zero;
            return new Vector4(Joins(zone,contact,-1,0)?1:0, Joins(zone,contact,1,0)?1:0,
                Joins(zone,contact,0,-1)?1:0, Joins(zone,contact,0,1)?1:0);
        }
    }
}

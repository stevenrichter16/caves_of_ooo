using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        // One turf lift on either side of a single open crossing. This runs
        // only during village construction. The normal saved layout owns
        // subsequent visits, including the grass markers and access guard.
        internal bool OpenBroadstep()
        {
            if (ZoneID != BroadstepPlan.ZoneID || UpperLayout != null) return false;
            var deck = new UpperLevelLayout();
            var cargo = new List<Entity>();
            bool Bank(int left, int right, int back, int front)
            {
                for (int x = left; x <= right; x++)
                for (int y = back; y <= front; y++)
                {
                    if (!deck.TryAddSurface(x, y, UpperSupport.Solid)) return false;
                    GenReservedCells.Add((x,y));
                    foreach (var obj in GetCell(x,y).Objects)
                    {
                        if (obj.BlueprintName == "Grass") continue;
                        if (obj.BlueprintName != GroveVillage.Market.FixtureID &&
                            obj.BlueprintName != GroveVillage.Market.FloorID) return false;
                        cargo.Add(obj);
                    }
                }
                return true;
            }

            if (!Bank(9,14,6,13) || !Bank(15,18,5,12) || !Bank(19,22,4,11) ||
                !Bank(23,26,4,10) || !Bank(27,30,3,9) || !Bank(31,34,2,8) || !Bank(35,37,2,7) ||
                !Bank(42,46,17,21) || !Bank(47,50,16,21) || !Bank(51,53,15,21) ||
                !Bank(54,54,15,20) || !Bank(55,57,14,20) || !Bank(58,58,14,19) ||
                !Bank(59,62,13,19) || !Bank(63,68,12,18) || !Bank(69,70,12,17) ||
                !deck.TryAddStair(33,9,33,8) || !deck.TryAddStair(8,11,9,11) ||
                !deck.TryAddStair(41,19,42,19) || !deck.TryAddStair(62,20,62,19) ||
                !InstallUpperLevel(deck,false,cargo)) return false;

            foreach (var obj in cargo)
            {
                var cell = GetEntityCell(obj);
                if (!PlaceEntity(obj,GetCell(cell.X,cell.Y,WalkLevel.Upper))) return false;
            }
            foreach (var pair in deck.Supports)
                GetCell(pair.Key.x,pair.Key.y).Objects[0].SetIntProperty(SpringMarker,1);
            RegisterSurfaceAccess(deck,spring:true);
            return true;
        }
    }
}

from pathlib import Path
import sys
pp,e,pl=map(Path,sys.argv[1:])
def edit(p,a,b):
 s=p.read_text();assert s.count(a)==1,(p,a,s.count(a));p.write_text(s.replace(a,b))
edit(pp,'(id, material, units, product)','(id, material, units, product, optional partner)')
edit(pp,'int Units, string Product)> AuthoredRecipes()', 'int Units, string Product, string Partner)> AuthoredRecipes()')
edit(pp,'recipe.Units, recipe.Output);','recipe.Units, recipe.Output, recipe.Partner);')
edit(pp,'        internal static string ResaleNote(Recipe recipe, CavesOfOoo.Data.EntityFactory factory, Entity input)','''        internal static string ResaleNote(Recipe recipe, CavesOfOoo.Data.EntityFactory factory, Entity input, Entity partner = null)''')
edit(pp,'            if (!factory.Blueprints.ContainsKey(recipe.Output)) return "";','''            if (recipe.Partner != null)
                material += partner?.GetPart<CommercePart>()?.Value ?? BlueprintWorth(factory, recipe.Partner);
            if (!factory.Blueprints.ContainsKey(recipe.Output)) return "";''')
edit(pp,'The result goes in your pack. 1 turn.");','''The result goes in your pack. 1 turn."
                                + PreparationRecipeService.ResaleNote(recipe, SeedPart.Factory, ParentEntity, partner));''')
edit(e,'int material = inUnit * recipe.Units,','int material = inUnit * recipe.Units + (recipe.Partner == null ? 0 : Worth(recipe.Partner)),')
edit(e,'int material = Worth(recipe.Material) * recipe.Units,','int material = Worth(recipe.Material) * recipe.Units + (recipe.Partner == null ? 0 : Worth(recipe.Partner)),')
edit(pl,'        static bool FitsDoor(Zone zone, Cell cell, Entity self)','''        // A second threshold can close independently. It cannot serve as the
        // required landing on either side of the first. Check both directions.
        static bool UsesLanding(Entity door, int dx, int dy)
            => HomeDoor(door) && (door.GetPart<DoorPart>().QuarterTurns % 2 == 0 ? dx == 0 : dy == 0);

        static bool FitsDoor(Zone zone, Cell cell, Entity self)''')
edit(pl,'            return cell != excluded && RouteWorkMenu.Visible(cell) && !BlocksWithoutCreatures(cell, self)','''            return cell != excluded && RouteWorkMenu.Visible(cell) && !BlocksWithoutCreatures(cell, self)
                && !cell.Occupants.Any(o => o != self && o.HasPart<DoorPart>())''')
edit(pl,'                if (Hazard(zone, neighbour, self) || neighbour.Occupants.Any(o => o != self && LocalPorterReservationPart.Blocks(o)))','''                if (Hazard(zone, neighbour, self) || neighbour.Occupants.Any(o => o != self
                    && (LocalPorterReservationPart.Blocks(o) || UsesLanding(o, dx, dy))))''')
edit(pl,'''                    if (HomeDoor(other) && !AxisFree(zone, cell, 0, fixture, target)
                        && !AxisFree(zone, cell, 1, fixture, target)) return false;''','''                    if (UsesLanding(other, dx, dy)) return false;''')

from content import *
rr=Path("Assets/Scripts/Gameplay/Settlements/RestSystem.cs")
menu=Path("Assets/Scripts/Gameplay/Interaction/WorldMenuLayout.cs")
swap(rr,'''                blockReason = $"{hostile.GetDisplayName()} is too close";
                MessageLog.Add($"You can't rest — {hostile.GetDisplayName()} is nearby.");''','''                // A danger behind a wall still interrupts sleep, but trying to rest
                // must not identify a creature the player cannot see.
                string threat = WorldResourceActions.DisclosedGroundOccupant(hostile, zone, zone.GetEntityCell(hostile))
                    ? hostile.GetDisplayName() : "a hostile creature";
                blockReason = $"{threat} is too close";
                MessageLog.Add($"You can't rest — {threat} is nearby.");''')
swap(k,'''                    : "Choose Set down on open ground. Dropping it leaves it rolled up.");''','''                    : ParentEntity?.SpatialZone != null ? "Pick it up, then choose Set down to unroll it."
                    : "Choose Set down on open ground. Dropping it leaves it rolled up.");''')
swap(f,'                    : "Rolled up. Set it down to sleep here.";','                    : (standing ? "Rolled up. Pick it up first." : "Rolled up. Set it down to sleep.");')
swap(menu,'''            // A movable structure offers no handover or camp naming. Keep the
            // hint tied to the same actions that will appear in the submenu.
            bool moveOnly = heading == ManageFitting
                && !rows.Any(row => InSection(row) && row.Name is "HandOverFixture" or "NameCamp");
            rows.RemoveAll(InSection);
            rows.Insert(first, Group(heading, moveOnly ? "Take it up or move it." : GroupHint(heading)));''','''            // A private bed can name the camp, but like a wall it cannot be handed over.
            string hint = GroupHint(heading);
            if (heading == ManageFitting && !rows.Any(row => InSection(row) && row.Name == "HandOverFixture"))
                hint = rows.Any(row => InSection(row) && row.Name == "NameCamp")
                    ? "Take it up, move it, or name this camp." : "Take it up or move it.";
            rows.RemoveAll(InSection);
            rows.Insert(first, Group(heading, hint));''')

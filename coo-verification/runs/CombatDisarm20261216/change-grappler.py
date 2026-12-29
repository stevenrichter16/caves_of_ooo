from pathlib import Path
import sys
p=Path(sys.argv[1]);s=p.read_text()
i=s.index('        public bool TryAct(')
s=s[:i]+'''        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "AfterMove" && e.HasParameter("OldX") && e.HasParameter("OldY"))
                CheckNeighbors(e.GetParameter<int>("OldX"), e.GetParameter<int>("OldY"), release: false);
            else if (e.ID == "Died") ReleaseHolds();
            return true;
        }

        internal void ReleaseHolds()
        {
            var cell = ParentEntity?.SpatialZone?.GetEntityCell(ParentEntity);
            if (cell != null) CheckNeighbors(cell.X, cell.Y, release: true);
        }

        // Look around the old body, including its footprint. Reaching the
        // same victim again later in this turn does not restore a lost grip.
        void CheckNeighbors(int x, int y, bool release)
        {
            var self = ParentEntity;
            var zone = self?.SpatialZone;
            if (zone == null) return;
            foreach (var origin in zone.GetOccupiedCells(self, x, y))
            {
                if (origin == null) continue;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    var cell = zone.GetCell(origin.X + dx, origin.Y + dy);
                    if (cell == null) continue;
                    foreach (var victim in cell.Occupants)
                    {
                        var grip = victim.GetEffect<GrappledEffect>();
                        if (grip == null || grip.GrapplerId != self.ID) continue;
                        if (release) grip.Release(victim);
                        else grip.CheckContact(victim, self);
                    }
                }
            }
        }

'''+s[i:]
s=s.replace('if (target == null || zone == null || self?.SpatialZone != zone || SpatialQuery.Distance(zone, self, target) != 1) return false;', '''if (target == null || zone == null || self?.SpatialZone != zone || !GrappledEffect.CanHold(self, target)
                || SpatialQuery.Distance(zone, self, target) != 1) return false;''')
s=s.replace('if (Drag && DragToward(zone, target)) return true;','if (Drag && DragToward(zone, target, held)) return true;')
s=s.replace('MessageLog.Add(target.HasTag("Player") ? "You are held under the water." : target.GetDisplayName() + " is held under the water.");\n                    CombatSystem.ApplyDamage(target, DrownDamage, self, zone);','held.Drown(target, self, DrownDamage);')
s=s.replace('target.GetStatValue("Hitpoints") > 0 && !target.HasEffect<GrappledEffect>())','''target.GetStatValue("Hitpoints") > 0 && !target.HasEffect<GrappledEffect>()
                && GrappledEffect.CanHold(self, target) && SpatialQuery.Distance(zone, self, target) == 1)''')
s=s.replace('bool DragToward(Zone zone, Entity target)','bool DragToward(Zone zone, Entity target, GrappledEffect hold)')
i=s.index('            int tx = them.X');j=s.index('        // free: skip',i)
s=s[:i]+'''            // Both landings run normal hazards. If the first body dies, slips
            // away or is disabled, the other cannot follow a stale landing.
            bool CanContinue(Cell holderCell, Cell victimCell)
                => target.GetEffect<GrappledEffect>() == hold && !hold.Broken && target.GetStatValue("Hitpoints") > 0
                    && GrappledEffect.CanHold(self, target) && zone.GetEntityCell(self) == holderCell
                    && zone.GetEntityCell(target) == victimCell;

            hold.Hauling = true;
            try
            {
                if (next == me)
                {
                    if (!NearestWater(zone, me.X, me.Y, out int gx, out int gy)) return false;
                    var back = zone.GetCell(me.X + Math.Sign(gx - me.X), me.Y + Math.Sign(gy - me.Y));
                    if (back == null || back.BlocksMovement() || Occupied(back)
                        || !MovementSystem.TryMoveTo(self, zone, back.X, back.Y)) return false;
                    if (!CanContinue(back, them) || !MovementSystem.ForceMoveTo(target, zone, me.X, me.Y)) return true;
                }
                else
                {
                    if (Occupied(next) || !MovementSystem.ForceMoveTo(target, zone, next.X, next.Y)) return false;
                    if (!CanContinue(me, next)) return true;
                    if (SpatialQuery.Distance(zone, self, target) > 1) MovementSystem.TryMoveTo(self, zone, them.X, them.Y);
                }
                Record("Dragged", target, 0);
                string who = MessageLog.CanObserve(self) ? MessageLog.CombatName(self, target, zone) : "Something";
                MessageLog.AddObserved(target, who + (target.HasTag("Player") ? " drags you toward the water!" : " drags " + target.GetDisplayName() + " toward the water!"));
                return true;
            }
            finally
            {
                hold.Hauling = false;
                if (target.GetEffect<GrappledEffect>() == hold) hold.CheckContact(target, self);
            }
        }

'''+s[j:]
p.write_text(s)

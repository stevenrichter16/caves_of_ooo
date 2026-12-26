using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>Known-state presentation, never an execution plan or paid RNG result.</summary>
    public sealed class ThrowPreview
    {
        public ThrowTraceResult Trace { get; private set; }
        public List<Cell> Splash { get; } = new List<Cell>(9);
        internal readonly List<(Entity owner, Cell cell)> Bystanders = new List<(Entity, Cell)>();
        public string Description { get; private set; }
        public string AimLabel { get; private set; }
        public string Condition { get; private set; }
        public string Outcome { get; private set; }

        private Entity _actor;
        private Zone _zone;
        private WalkLevel _level;
        private int _version, _doorVersion, _visibility;

        // Input and the post-FOV paint must agree on the exact disclosed preview.
        // A ground cursor can still report uncertainty in unexplored space.
        public bool IsCurrent(Zone zone, Entity actor, int x, int y)
        {
            var intent = Trace.Intent;
            return zone != null && zone == _zone && actor == _actor && zone.LevelOf(actor) == _level && intent.X == x && intent.Y == y
                && zone.EntityVersion == _version && zone.DoorOcclusionVersion == _doorVersion
                && (intent.Target == null || ThrowTrajectory.IsKnownOwner(zone.GetCell(x, y, _level), intent.Target))
                && (Trace.HitEntity == null || ThrowTrajectory.IsKnownOwner(Trace.ImpactCell, Trace.HitEntity))
                && _visibility == VisibilitySignature(zone);
        }

        private int VisibilitySignature(Zone zone)
        {
            unchecked
            {
                int signature = 17;
                void CellHash(Cell cell)
                {
                    if (cell == null) return;
                    signature = signature * 31 + (cell.IsVisible ? 1 : 0) + (cell.Explored ? 2 : 0);
                    if (!cell.IsVisible || !cell.Explored) return;
                    for (int i = 0; i < cell.Occupants.Count; i++)
                        signature = signature * 31 + (cell.Occupants[i].GetPart<RenderPart>()?.Visible == true ? 1 : 0);
                }
                // For a gap in the deck only the fog state of its column
                // matters. Never hash or inspect the occupants underneath.
                void HashRouteCell(int x, int y)
                {
                    var cell = zone.GetCell(x, y, _level);
                    if (cell != null) { CellHash(cell); return; }
                    var column = zone.GetCell(x, y);
                    signature = signature * 31 + (column?.IsVisible == true && column.Explored ? 1 : 0);
                }
                foreach (var p in Trace.VisibilityCells)
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            if (dx == 0 && dy == 0) HashRouteCell(p.X, p.Y);
                            else CellHash(zone.GetCell(p.X + dx, p.Y + dy, _level));
                // An underfoot throw has no flight path. Its neighboring cells can still
                // come into view, and a visible creature can change without taking a turn.
                if (Trace.BurstCell != null && Trace.VisibilityCells.Count == 0)
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            CellHash(zone.GetCell(Trace.BurstCell.X + dx, Trace.BurstCell.Y + dy, _level));
                foreach (var cell in Splash)
                {
                    if (!cell.IsVisible || !cell.Explored) continue;
                    foreach (var owner in cell.Occupants)
                        if (owner.GetPart<RenderPart>()?.Visible == true && ThrowPayloadResolver.IsLiveCreature(owner, zone))
                        {
                            signature = signature * 31 + owner.GetDisplayName().GetHashCode();
                            signature = signature * 31 + (FactionManager.IsHostile(_actor, owner) ? 1 : 0);
                            signature = signature * 31 + (CompanionCombat.UnderCalm(owner) ? 1 : 0);
                        }
                }
                var aim = Trace.Intent;
                HashRouteCell(aim.X, aim.Y);
                if (aim.Target?.HasTag("Creature") == true)
                {
                    var hp = aim.Target.GetStat("Hitpoints");
                    signature = signature * 31 + (hp?.Value ?? 0);
                    signature = signature * 31 + (hp?.Max ?? 0);
                    var effects = aim.Target.GetPart<StatusEffectsPart>()?.GetAllEffects();
                    for (int i = 0; i < (effects?.Count ?? 0); i++)
                        signature = signature * 31 + (EffectDescriber.ShortName(effects[i])?.GetHashCode() ?? 0);
                }
                return signature;
            }
        }

        // The first contact is already named, even if the burst lands on the near side of cover.
        // Report visible neighbors in the initial area, never a prediction of successful effects.
        private string DescribeSplash(Zone zone, Entity actor, bool focused, bool harmful)
        {
            string area = focused ? "Focused splash" : "Broad splash";
            var neighbors = new List<(Entity owner, Cell cell)>();
            foreach (var cell in Splash)
            {
                if (!cell.IsVisible || !cell.Explored) continue;
                foreach (var owner in cell.Occupants)
                {
                    if (owner == Trace.HitEntity || !ThrowTrajectory.IsKnownOwner(cell, owner)
                        || !ThrowPayloadResolver.IsLiveCreature(owner, zone)) continue;
                    bool seen = false;
                    foreach (var other in neighbors)
                        if (other.owner == owner) { seen = true; break; }
                    if (seen) continue;
                    if (owner == actor) neighbors.Insert(0, (owner, cell));
                    else neighbors.Add((owner, cell));
                }
            }
            // Use the full known footprint before the short label is clipped.
            // A direct hit can be outside the burst on the near side of cover.
            if (harmful)
            {
                void Consider(Entity owner, Cell cell)
                {
                    if (owner == actor || !ThrowTrajectory.IsKnownOwner(cell, owner)
                        || !ThrowPayloadResolver.IsLiveCreature(owner, zone)) return;
                    if (!FactionManager.IsHostile(actor, owner) || CompanionCombat.UnderCalm(owner))
                        Bystanders.Add((owner, cell));
                }
                Consider(Trace.HitEntity, Trace.ImpactCell);
                foreach (var neighbor in neighbors) Consider(neighbor.owner, neighbor.cell);
            }
            if (neighbors.Count == 0) return area + ".";

            const int limit = 3;
            var labels = new List<string>(limit + 1);
            for (int i = 0; i < Math.Min(neighbors.Count, limit); i++)
            {
                var (owner, cell) = neighbors[i];
                if (owner == actor) { labels.Add("you"); continue; }
                string name = owner.GetDisplayName();
                bool duplicate = name == Trace.HitEntity?.GetDisplayName();
                foreach (var other in neighbors)
                    if (other.owner != owner && other.owner.GetDisplayName() == name) { duplicate = true; break; }
                if (duplicate) name += " [" + cell.X + "," + cell.Y + "]";
                if (!FactionManager.IsHostile(actor, owner)) name += " (friendly/neutral)";
                labels.Add(name);
            }
            if (neighbors.Count > limit) labels.Add((neighbors.Count - limit) + " more");
            string who = labels.Count == 2 ? labels[0] + " and " + labels[1] : string.Join(", ", labels);
            return area + (Trace.HitEntity == null ? " may reach " : " may also reach ") + who + ".";
        }

        public Cell ConditionalPush { get; private set; }
        public static ThrowPreview Build(Zone zone,Entity actor,Entity item,ThrowIntent intent,int range,bool focused,bool driving,bool measured=false)
        {
            if(intent.Kind==ThrowAimKind.Entity && !ThrowTrajectory.IsKnownOwner(zone?.GetCell(intent.X,intent.Y,zone.LevelOf(actor)),intent.Target))
                intent=ThrowIntent.Ground(intent.X,intent.Y);
            var p=new ThrowPreview{Trace=ThrowTrajectory.Trace(zone,actor,item,intent,range,true)};
            var from = zone?.GetEntityCell(actor);
            bool upper=from?.Level==WalkLevel.Upper;
            bool needsField=upper && ThrowPayloadResolver.RequiresGroundField(item);
            bool tonic=item?.GetPart<TonicPart>()?.HasThrowablePayload()==true;
            if(!needsField && !p.Trace.Uncertain && tonic && p.Trace.BurstCell!=null)
                ThrowPayloadResolver.CollectFootprint(zone,p.Trace.BurstCell,focused,p.Splash,true);
            string aim=intent.Kind==ThrowAimKind.Entity?"Body: "+intent.Target.GetDisplayName():upper?"Deck":"Ground";
            string cost=measured?"1 action now / item kept; throw next action":"1 item / 1 action";
            if(needsField)p.Outcome="Use this payload at ground level.";
            else if(!p.Trace.Uncertain && p.Trace.ImpactCell==null && zone?.UpperLayout!=null)p.Outcome="Choose a spot on your level.";
            else if(p.Trace.Uncertain)p.Outcome=cost+". Route continues into unseen space; impact and spread uncertain.";
            else
            {
                string contact=p.Trace.AmbiguousContact?"indistinguishable obstruction":p.Trace.HitEntity!=null?p.Trace.HitEntity.GetDisplayName():p.Trace.BlockedBySolid?"cover":upper?"deck":"ground";
                var impact = p.Trace.ImpactCell;
                if (from != null && p.Trace.HitEntity != null && impact != null
                    && (impact.X != intent.X || impact.Y != intent.Y))
                    contact += " (" + SoundingRodPart.Bearing(impact.X - from.X, impact.Y - from.Y) + ")";
                // The header already gives the selected body's full name. Preserve the
                // actual owner's name and direction if the path hits someone else.
                if (tonic && p.Trace.HitEntity != null)
                {
                    if (p.Trace.HitEntity == intent.Target && impact?.X == intent.X && impact.Y == intent.Y)
                        contact = "on target";
                    if (p.Trace.HitEntity.HasTag("Creature") && !FactionManager.IsHostile(actor, p.Trace.HitEntity))
                        contact += " (friendly/neutral)";
                }
                string disposition=tonic?ThrowPayloadResolver.ImpactVerb(item):item?.GetPart<GasGrenadePart>()!=null?"detonates":"rests";
                var rest=p.Trace.BurstCell;
                p.Outcome=cost+". First contact: "+contact+"; "+disposition
                    +(rest==null?" (no safe floor)":" at ["+rest.X+","+rest.Y+"]")+".";
                // Describe the object without testing for unseen listeners,
                // hidden cushioning or a particular creature's response.
                if (!upper && disposition == "rests" && rest != null && p.Trace.HitEntity == null
                    && !p.Trace.AmbiguousContact && ThrownImpact.CanClatter(item))
                    p.Outcome += " Can clatter on landing.";
                if (tonic && rest != null)
                    p.Outcome += " " + p.DescribeSplash(zone, actor, focused, ThrowPayloadResolver.HasHarmfulDose(item)) + " " + ThrowPayloadResolver.DescribeGroundPolicy(item, compact: true);
                foreach(var splash in p.Splash)
                    if(!splash.IsVisible || !splash.Explored){p.Outcome+=" Unseen splash cells are uncertain.";break;}
                if(!tonic && p.Trace.HitEntity?.HasTag("Creature")==true && !FactionManager.IsHostile(actor,p.Trace.HitEntity))
                    p.Outcome+=" Friendly/neutral contact: effects still apply.";
                if(driving && p.Trace.HitEntity?.HasTag("Creature")==true)
                {
                    var at=zone.GetEntityCell(actor);var hit=zone.GetEntityCell(p.Trace.HitEntity);
                    if(at!=null && hit!=null)
                    {
                        var next=zone.GetCell(hit.X+Math.Sign(hit.X-at.X),hit.Y+Math.Sign(hit.Y-at.Y),hit.Level);
                        if(next?.IsVisible==true && next.Explored)p.ConditionalPush=next;
                    }
                    p.Outcome+=" Push only after damage to a surviving, unbraced target; destination may be blocked.";
                }
            }
            p.Description = aim + " / " + p.Outcome;
            p._actor = actor;
            p._zone = zone;
            p.AimLabel = aim;
            p.Condition = HealthReadout.CreatureCondition(intent.Target);
            if (from != null)
            {
                int dx = intent.X - from.X, dy = intent.Y - from.Y;
                p.AimLabel += " | " + (dx == 0 && dy == 0 ? "here" : SoundingRodPart.Bearing(dx, dy));
                p._level = from.Level;
                p._version = zone.EntityVersion;
                p._doorVersion = zone.DoorOcclusionVersion;
                p._visibility = p.VisibilitySignature(zone);
            }
            return p;
        }
    }
}

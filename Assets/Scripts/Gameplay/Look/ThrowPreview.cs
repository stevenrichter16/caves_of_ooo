using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>Known-state presentation, never an execution plan or paid RNG result.</summary>
    public sealed class ThrowPreview
    {
        public ThrowTraceResult Trace { get; private set; }
        public List<Cell> Splash { get; } = new List<Cell>(9);
        public string Description { get; private set; }
        public string AimLabel { get; private set; }
        public string Condition { get; private set; }
        public string Outcome { get; private set; }

        private Entity _actor;
        private Zone _zone;
        private int _version, _doorVersion, _visibility;

        // Input and the post-FOV paint must agree on the exact disclosed preview.
        // A ground cursor can still report uncertainty in unexplored space.
        public bool IsCurrent(Zone zone, Entity actor, int x, int y)
        {
            var intent = Trace.Intent;
            return zone != null && zone == _zone && actor == _actor && intent.X == x && intent.Y == y
                && zone.EntityVersion == _version && zone.DoorOcclusionVersion == _doorVersion
                && (intent.Target == null || ThrowTrajectory.IsKnownOwner(zone.GetCell(x, y), intent.Target))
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
                foreach (var p in Trace.VisibilityCells)
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++) CellHash(zone.GetCell(p.X + dx, p.Y + dy));
                var aim = Trace.Intent;
                CellHash(zone.GetCell(aim.X, aim.Y));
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

        private static string CreatureCondition(Entity target)
        {
            if (target?.HasTag("Creature") != true) return null;
            string line = HealthReadout.Describe(target);
            var effects = target.GetPart<StatusEffectsPart>()?.GetAllEffects();
            for (int i = 0; i < (effects?.Count ?? 0); i++)
            {
                var label = EffectDescriber.ShortName(effects[i]);
                if (string.IsNullOrEmpty(label)) continue;
                if (i >= 2) return line + " +" + (effects.Count - i);
                line += (line.Length == 0 ? "" : " | ") + label;
            }
            return line;
        }

        public Cell ConditionalPush { get; private set; }
        public static ThrowPreview Build(Zone zone,Entity actor,Entity item,ThrowIntent intent,int range,bool focused,bool driving,bool measured=false)
        {
            if(intent.Kind==ThrowAimKind.Entity && !ThrowTrajectory.IsKnownOwner(zone?.GetCell(intent.X,intent.Y),intent.Target))
                intent=ThrowIntent.Ground(intent.X,intent.Y);
            var p=new ThrowPreview{Trace=ThrowTrajectory.Trace(zone,actor,item,intent,range,true)};
            var from = zone?.GetEntityCell(actor);
            bool tonic=item?.GetPart<TonicPart>()?.HasThrowablePayload()==true;
            if(!p.Trace.Uncertain && tonic && p.Trace.BurstCell!=null)
                ThrowPayloadResolver.CollectFootprint(zone,p.Trace.BurstCell,focused,p.Splash,true);
            string aim=intent.Kind==ThrowAimKind.Entity?"Body: "+intent.Target.GetDisplayName():"Ground";
            string cost=measured?"1 action now / item kept; throw next action":"1 item / 1 action";
            if(p.Trace.Uncertain)p.Outcome=cost+". Route continues into unseen space; impact and spread uncertain.";
            else
            {
                string contact=p.Trace.AmbiguousContact?"indistinguishable obstruction":p.Trace.HitEntity!=null?p.Trace.HitEntity.GetDisplayName():p.Trace.BlockedBySolid?"cover":"ground";
                var impact = p.Trace.ImpactCell;
                if (from != null && p.Trace.HitEntity != null && impact != null
                    && (impact.X != intent.X || impact.Y != intent.Y))
                    contact += " (" + SoundingRodPart.Bearing(impact.X - from.X, impact.Y - from.Y) + ")";
                string disposition=tonic?ThrowPayloadResolver.ImpactVerb(item):item?.GetPart<GasGrenadePart>()!=null?"detonates":"rests";
                var rest=p.Trace.BurstCell;
                p.Outcome=cost+". First contact: "+contact+"; "+disposition
                    +(rest==null?" (no safe floor)":" at ["+rest.X+","+rest.Y+"]")+".";
                if(tonic)p.Outcome+=" "+(focused?"Focused":"Broad")+" initial landing area. "+ThrowPayloadResolver.DescribeGroundPolicy(item);
                foreach(var splash in p.Splash)
                    if(!splash.IsVisible || !splash.Explored){p.Outcome+=" Unseen splash cells are uncertain.";break;}
                if(p.Trace.HitEntity?.HasTag("Creature")==true && !FactionManager.IsHostile(actor,p.Trace.HitEntity))
                    p.Outcome+=" Friendly/neutral contact: effects still apply.";
                if(driving && p.Trace.HitEntity?.HasTag("Creature")==true)
                {
                    var at=zone.GetEntityCell(actor);var hit=zone.GetEntityCell(p.Trace.HitEntity);
                    if(at!=null && hit!=null)
                    {
                        var next=zone.GetCell(hit.X+Math.Sign(hit.X-at.X),hit.Y+Math.Sign(hit.Y-at.Y));
                        if(next?.IsVisible==true && next.Explored)p.ConditionalPush=next;
                    }
                    p.Outcome+=" Push only after damage to a surviving, unbraced target; destination may be blocked.";
                }
            }
            p.Description = aim + " / " + p.Outcome;
            p._actor = actor;
            p._zone = zone;
            p.AimLabel = aim;
            p.Condition = CreatureCondition(intent.Target);
            if (from != null)
            {
                int dx = intent.X - from.X, dy = intent.Y - from.Y;
                p.AimLabel += " | " + (dx == 0 && dy == 0 ? "here" : SoundingRodPart.Bearing(dx, dy));
                p._version = zone.EntityVersion;
                p._doorVersion = zone.DoorOcclusionVersion;
                p._visibility = p.VisibilitySignature(zone);
            }
            return p;
        }
    }
}

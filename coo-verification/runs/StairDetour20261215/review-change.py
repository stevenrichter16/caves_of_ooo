from pathlib import Path
d=Path(__file__).parent
fp,st,ct,h,z,tr,pe,pr,sp,q,ui=map(Path,(d/'owned').read_text().splitlines())
def update(f,before,after):
 s=f.read_text();assert s.count(before)==1,(f,before,s.count(before))
 f.write_text(s.replace(before,after))
update(tr,'''        internal static bool PosesRisk(Entity owner, Entity actor)
        {
            if (owner == actor || !owner.HasPart<TriggerOnStepPart>() || TrapJammingPart.IsJammed(owner)) return false;
            foreach (var part in owner.Parts)
                if (part is TriggerOnStepPart trigger && trigger.TravelRisk
                    && (string.IsNullOrEmpty(trigger.TriggerFaction) || trigger.TriggerFaction != FactionManager.GetFaction(actor)))
                    return true;
            return false;
        }''','''        private bool ExemptsFaction(Entity actor)
            => !string.IsNullOrEmpty(TriggerFaction) && TriggerFaction == FactionManager.GetFaction(actor);

        internal static bool PosesRisk(Entity owner, Entity actor, Cell cell, bool avoidUnknown)
        {
            if (owner == actor || !owner.HasPart<TriggerOnStepPart>()) return false;
            bool disclosed = WorldResourceActions.DisclosedGroundOccupant(owner, cell.ParentZone, cell);
            if (!disclosed && !avoidUnknown) return false;
            if (TrapJammingPart.IsJammed(owner)) return false;
            // Controller travel remains conservative on remembered ground.
            // Only inspect changing states (e.g. an already disturbed nest) in sight.
            foreach (var part in owner.Parts)
                if (part is TriggerOnStepPart trigger && !trigger.ExemptsFaction(actor)
                    && (!disclosed || trigger.TravelRisk)) return true;
            return false;
        }''')
update(tr,'''            if (!string.IsNullOrEmpty(TriggerFaction))
            {
                var actorFaction = FactionManager.GetFaction(actor);
                if (actorFaction == TriggerFaction)
                    return true;
            }''','''            if (ExemptsFaction(actor)) return true;''')
update(ct,'if (TriggerOnStepPart.PosesRisk(other, actor))','if (TriggerOnStepPart.PosesRisk(other, actor, cell, avoidUnknown: true))')
update(st,'''                    if (owner.HasPart<TriggerOnStepPart>()
                        && WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)
                        && TriggerOnStepPart.PosesRisk(owner, actor)) return true;''','''                    if (TriggerOnStepPart.PosesRisk(owner, actor, cell, avoidUnknown: false)) return true;''')

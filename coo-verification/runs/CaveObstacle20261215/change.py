from pathlib import Path
d=Path(__file__).parent
a,b,c=map(Path,(d/'owned').read_text().splitlines())
s=c.read_text()
i=s.index('        public string BuildWorldExamineLine(')
i=s.rfind('        /// <summary>',0,i) if '/// <summary>' in s[max(0,i-500):i] else i
print(s[i:i+90])
helper='''        // An otherwise empty world reading may explain this visible object's own
        // obstruction. A different occupant of the same cell might be hidden.
        internal string BareObstacle(Zone zone, Cell cell, Entity viewer)
        {
            var owner = ParentEntity;
            if (!WorldResourceActions.Ground(viewer, zone) || owner == viewer
                || !WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)
                || owner.GetPart<ExaminablePart>() != this || !string.IsNullOrWhiteSpace(Text)
                || owner.GetPart<PhysicsPart>() is not { Takeable: false } body || body.ParentEntity != owner
                || owner.HasTag("Creature") || owner.HasPart<BrainPart>() || owner.HasPart<DestructiblePart>()
                || owner.HasPart<DoorPart>() || owner.HasPart<SealedLibraryBarrierPart>()) return null;
            return body.Solid || owner.HasTag("Solid") ? "Blocks movement on foot." : null;
        }

'''
s=s[:i]+helper+s[i:]
s=s.replace('string baseLine = WorldInteractionSystem.ObservationSentence(ParentEntity, inWorld);','string baseLine = WorldInteractionSystem.ObservationSentence(ParentEntity, inWorld);\n            int observationLength = baseLine.Length;')
s=s.replace('            if (!inWorld) baseLine += DescribeAfflictions();','''            if (!inWorld) baseLine += DescribeAfflictions();
            else if (baseLine.Length == observationLength && BareObstacle(zone, cell, viewer) is string obstacle)
                baseLine += "\\n" + obstacle;''')
c.write_text(s)
s=a.read_text();i=s.index('            return Complete(owner,zone,cell,viewer,sections,facts);',s.index('Add(sections,"Local observations"'))
s=s[:i]+'''            if (inWorld && sections.Count == 0)
                Add(sections, "Current state", examine?.BareObstacle(zone, cell, viewer));
'''+s[i:]
a.write_text(s)
s=b.read_text().replace('            physical.Takeable = true;\n            CheckObstruction(target, zone, viewer, false);','''            physical.Solid = false;
            target.Tags.Remove("Solid");
            CheckObstruction(target, zone, viewer, false);
            physical.Solid = true;
            physical.Takeable = true;
            CheckObstruction(target, zone, viewer, false);''')
b.write_text(s)

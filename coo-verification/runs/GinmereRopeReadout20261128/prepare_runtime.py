from pathlib import Path
import subprocess
repo=Path('/Users/steven/caves-of-ooo')
dest=Path('candidate')
def prepare(path,after):
    source=repo/path
    out=dest/path
    out.parent.mkdir(parents=True,exist_ok=True)
    original=subprocess.check_output(['git','show',f'HEAD:{path}'],cwd=repo,text=True)
    updated=after(original)
    assert original!=updated,path
    out.write_text(updated)
def routes(text):
    text=text.replace('public sealed class RopeShortcutPart : SecondExplorationServicePart','public sealed class RopeShortcutPart : SecondExplorationServicePart, IDescribeState')
    begin=text.index('        protected override string[] Verbs => new[] { "RigRopeShortcut" };')
    first=text.index('        bool Endpoint(',begin)
    last=text.index('        protected override void Choices(',first)
    apply=text.index('        protected override bool Apply(',last)
    endpoint=text[first:last]
    endpoint=endpoint.replace("|| zone.GetEntityPosition(ParentEntity)","|| WorldLocationContext.For(otherZone) != manager || zone.GetEntityPosition(ParentEntity)")
    endpoint=endpoint.replace('return SecondExplorationActions.Live(other) && WorldResourceActions.Ground(other, otherZone)\n                && !zone.GetCell(X,Y).BlocksMovement(ParentEntity) && !otherZone.GetCell(OtherX,OtherY).BlocksMovement(other);','return SecondExplorationActions.Live(other) && WorldResourceActions.Ground(other, otherZone);')
    after=Path('readout.fragment').read_text()
    begin_block=after.index('        string RigBlock(')
    end_block=after.index('        static bool HasRiggingCord',begin_block)
    after=after[:begin_block]+'''        bool CanRig(Zone zone, out OverworldZoneManager manager, out Zone otherZone, out Entity other, out RopeShortcutPart counterpart)
        {
            return Endpoint(zone, out manager, out otherZone, out other, out counterpart)
                && !Installed && !counterpart.Installed && !HasStairs(ParentEntity) && !HasStairs(other)
                && ClearLandings(zone, otherZone, other)
                && !HasConnectionAt(manager, this) && !HasConnectionAt(manager, counterpart);
        }

        static bool HasConnectionAt(OverworldZoneManager manager, RopeShortcutPart end)
            => manager.GetConnections(end.ZoneID).Any(c => AtAnchor(c, end));

        string RigBlock(Zone zone)
        {
            if (CanRig(zone, out var manager, out _, out _, out _)) return null;
            return !string.IsNullOrEmpty(OtherZoneID) && manager?.CachedZones.ContainsKey(OtherZoneID) == false
                ? "Use the ordinary stairs to reach and check the other landing first."
                : "Both landings need to be clear and unrigged.";
        }

'''+after[end_block:]
    text=text[:begin]+after+'\n'+endpoint+text[apply:]
    initial=text.index('            if (command != "RigRopeShortcut"')
    spend=text.index('            if (!SecondExplorationActions.Spend',initial)
    text=text[:initial]+'''            if (command != RigCommand || !CanRig(zone, out var manager, out var otherZone, out var other, out var counterpart)
                || !tx.TryClaim(other, actor, command)) return false;
'''+text[spend:]
    text=text.replace('|| managerAfter != manager || zoneAfter != otherZone || ownerAfter != other || partAfter != counterpart) return false;','|| managerAfter != manager || zoneAfter != otherZone || ownerAfter != other || partAfter != counterpart\n                || !ClearLandings(zoneAfter == otherZone ? zone : null, zoneAfter, ownerAfter)) return false;')
    text=text.replace('|| !Endpoint(zone, out var managerAfter, out var zoneAfter, out var ownerAfter, out var partAfter)', '|| !CanRig(zone, out var managerAfter, out var zoneAfter, out var ownerAfter, out var partAfter)').replace('\n                || !ClearLandings(zoneAfter == otherZone ? zone : null, zoneAfter, ownerAfter)', '')
    return text
def sites(text):
    old='            p.Explain(anchor, "Two knotflax cord will rig a reciprocal rope to the corresponding lower terrace. First visit both existing levels and confirm their landings; then use the ordinary stair controls at the installed line.");'
    assert old in text
    return text.replace(old,'            if (!anchor.HasPart<ExaminablePart>()) p.AddPart(anchor, new ExaminablePart());')
def examine(text):
    marker='            if (owner?.BlueprintName == "SoddenDressingBench"'
    add='''            if (owner?.GetPart<ExaminablePart>() == this && owner.GetPart<RopeShortcutPart>()?.ParentEntity == owner
                && Text?.EndsWith(RopeShortcutPart.LegacyGuidance, System.StringComparison.Ordinal) == true)
                return Text.Substring(0, Text.Length - RopeShortcutPart.LegacyGuidance.Length);
'''
    return text.replace(marker,add+marker)
prepare('Assets/Scripts/Gameplay/Exploration/SecondExplorationRoutes.cs',routes)
prepare('Assets/Scripts/Gameplay/Exploration/SecondExplorationSites.cs',sites)
prepare('Assets/Scripts/Gameplay/Entities/ExaminablePart.cs',examine)

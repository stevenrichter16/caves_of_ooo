from pathlib import Path
def edits(f,*edits):
 p=Path('Assets/'+f+'.cs');s=p.read_text()
 for a,b in edits:
  assert s.count(a)==1,(f,a,s.count(a));s=s.replace(a,b)
 p.write_text(s)
edits('Scripts/Gameplay/Items/FlintStrikerPart',('''            tx.Do(() => Strikes = before - 1, () => { if (Strikes == before - 1) Strikes = before; });
            tx.BeforeCommit(() => owner.GetPart<FlintStrikerPart>() == this && ParentEntity == owner
                && Strikes == before - 1 && WorldResourceActions.Carried(actor, owner, false) && Dry(owner));''','''            // A listener may independently spend or service this flint. Validate
            // its original balance first, then collect just the quoted strike.
            tx.BeforeCommit(() => owner.GetPart<FlintStrikerPart>() == this && ParentEntity == owner
                && Strikes == before && WorldResourceActions.Carried(actor, owner, false) && Dry(owner));
            tx.ApplyAtCommit(() => Strikes = before - 1, () => Strikes = before);'''))
edits('Scripts/Gameplay/Items/PortableKindling',
 ('row.Command == TorchLightPart.LightCommand','TorchLightPart.IsLightCommand(row.Command)'),
 ('            int remaining = (striker?.Strikes ?? 0) - 1;\n',''),
 ('''source.GetPart<FlintStrikerPart>() == striker && striker.Strikes == remaining
                        && WorldResourceActions.Carried(actor, source, false) && FlintStrikerPart.Dry(source)''','''source.GetPart<FlintStrikerPart>() == striker // Spend validates custody and collects at settlement.'''))
edits('Scripts/Gameplay/Items/TorchLightPart',
 ('        public float LightTemperature = 450f;', '''        internal static bool IsLightCommand(string command) => command == LightCommand
            || command?.StartsWith(LightCommand + "|", StringComparison.Ordinal) == true;
        // Preserve the direct command for ordinary callers. A player who saw a
        // free fire or a particular tool must never silently pay with another.
        private string Quote(Entity source) => LightCommand + "|" + Uri.EscapeDataString(ParentEntity.ID)
            + "|" + Uri.EscapeDataString(source.ID) + "|" + source.GetPart<FlintStrikerPart>()?.Strikes;
        public float LightTemperature = 450f;'''),
 ('if (command == LightCommand || command == ExtinguishCommand)','if (IsLightCommand(command) || command == ExtinguishCommand)'),
 ('actions.AddAction("Light", label, LightCommand, \'l\', 15)','actions.AddAction("Light", label, Quote(source), \'l\', 15, time: ActionTime.OneAction)'),
 ('bool lighting = command == LightCommand;', 'bool lighting = IsLightCommand(command);'),
 ('                if (reason != null) return Reject(actor, code, reason);','''                if (reason != null) return Reject(actor, code, reason);
                if (command != LightCommand && command != Quote(source))
                    return Reject(actor, "source_changed", "The fire source changed. Choose how to light it again.");'''))
edits('Tests/EditMode/Gameplay/Items/MachineTorchReadoutTests',('.Single(row => row.Command == "LightTorch").Display','.Single(row => row.Name == "Light" && !row.IsDisabled).Display'))
edits('Tests/EditMode/Gameplay/Items/DensityTorchLightTests',('Any(a=>a.Command=="LightTorch")','Any(a=>a.Name=="Light" && !a.IsDisabled && a.Time == ActionTime.OneAction)'))
edits('Tests/EditMode/Gameplay/World/CampFireQolTests',('Assert.AreEqual("LightTorch", rows[0].Command);','Assert.That(rows[0].Command, Does.StartWith("LightTorch|").And.Contain(coals.ID));'))

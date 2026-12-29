from pathlib import Path
p=Path('Assets/Scripts/Gameplay/Materials/LiquidCoveredEffect.cs')
s=p.read_text().replace('        public bool AddedLightSource;', '''        public bool AddedLightSource;
        // A different light can replace ours during play. Earlier saves carry
        // the ownership flag but do not retain a reference to the attached Part.
        [System.NonSerialized] private LightSourcePart _coatLight;''')
i=s.index('                bool idChanges =')
j=s.index('                return true;',i)
s=s[:i]+'''                bool different = other.LiquidId != LiquidId;
                bool idChanges = different && other.Amount > Amount;
                bool report = different && other.Amount > 0 && !PendingPayment && !other.PendingPayment
                    && MessageLog.CanObserve(Owner);
                string prior = report ? LiquidName : null;
                if (idChanges)
                {
                    // Swap only liquid-specific modifiers. The coat itself,
                    // accumulated amount and spent death anchor stay intact.
                    RemoveLightSource(Owner);
                    ReverseStatModifiers(Owner);
                    RewindSnapshotHp = -1;
                    LiquidId = other.LiquidId;
                }
                Amount += other.Amount;
                if (idChanges)
                {
                    ApplyStatModifiers(Owner);
                    ApplyLightSource(Owner);
                    SnapshotHpForRewind(Owner);
                }
                if (report)
                {
                    string incomingName = other.LiquidName;
                    bool player = Owner.HasTag("Player");
                    string who = player ? "you" : Owner.GetDisplayName();
                    string message = idChanges
                        ? char.ToUpperInvariant(incomingName[0]) + incomingName.Substring(1)
                            + " replaces the " + prior + " coating on " + who + "."
                        : "Too little " + incomingName + ". " + (player ? "You are" : who + " is")
                            + " still coated in " + prior + ".";
                    ReportObservedOnset(Owner, message);
                }
                RefreshWaterCoupling(Owner);
'''+s[j:]
s=s.replace('target.AddPart(new LightSourcePart\n            {','_coatLight = new LightSourcePart\n            {').replace('            });\n            AddedLightSource = true;', '            };\n            target.AddPart(_coatLight);\n            AddedLightSource = true;')
s=s.replace('if (light != null)\n            {\n                target.RemovePart(light);','if (light != null && (_coatLight == null || ReferenceEquals(_coatLight, light)))\n            {\n                target.RemovePart(light);').replace('            AddedLightSource = false;', '            _coatLight = null;\n            AddedLightSource = false;')
p.write_text(s)

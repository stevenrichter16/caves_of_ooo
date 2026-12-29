from pathlib import Path
g=Path('Assets/Scripts/Gameplay')
p=g/'Events/PlayerMessageGrammar.cs'
s=p.read_text().replace('{ "learns", "learn" }','{ "needs", "need" }, { "learns", "learn" }');p.write_text(s)
p=g/'Effects/EffectDescriber.cs'
s=p.read_text().replace('''                    return "Shattered armor x" + sa.StackCount + " - lose up to "
                        + ShatterArmorEffect.AV_REDUCTION * sa.StackCount + " AV" + ForTurns(sa.Duration) + ".";''','''                {
                    string current = MessageLog.CanObserve(sa.Owner)
                        ? "Now " + InventoryScreenData.ArmorValueText(sa.Owner) + " AV. " : "";
                    return current + "Armor penalty up to " + ShatterArmorEffect.AV_REDUCTION * sa.StackCount
                        + " AV" + ForTurns(sa.Duration) + ".";
                }''');p.write_text(s)
p=g/'Combat/CombatSystem.cs'
s=p.read_text()
i=s.index("        /// <summary>\n        /// Get defender's Armor Value.")
j=s.index("        // The sidebar reads this",i)
k=s.index("        private static readonly List<BodyPart> _getAVEquippedScratch",j)
s=s[:i]+s[j:k].rstrip()+'\n\n'+s[k:]
s=s.replace("        public static int GetAV(Entity entity)", '''        /// <summary>Aggregate protection for attacks without a hit location.</summary>
        public static int GetAV(Entity entity)''')
p.write_text(s)

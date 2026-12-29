import sys
from pathlib import Path
root=Path(sys.argv[1])
uv,tc,el,cs,cmpfile,screen,sb,icur=map(Path,(root/'owned').read_text().splitlines())
def edit(p,old,new,n=1):
 s=p.read_text()
 assert s.count(old)==n,(p,old[:80],s.count(old))
 p.write_text(s.replace(old,new))
edit(cs,'        private static readonly List<BodyPart> _selectHitLocationScratch', '''        // Both hit rolls and equipment previews must ignore the same positions.
        internal static bool IsHitLocation(BodyPart part) => !part.Abstract && part.TargetWeight > 0;

        private static readonly List<BodyPart> _selectHitLocationScratch''')
edit(cs,'''                if (parts[i].Abstract) continue;
                if (parts[i].TargetWeight <= 0) continue;''','''                if (!IsHitLocation(parts[i])) continue;''',2)
edit(cmpfile,'        private static bool Targetable(BodyPart part) => !part.Abstract && part.TargetWeight > 0;\n','')
edit(cmpfile,'Targetable(part)','CombatSystem.IsHitLocation(part)',2)
edit(screen,'            public int BodyPartID;','''            public int BodyPartID;
            // Null means this position is never rolled. Zero is a real, exposed location.
            public int? HitArmor;''')
edit(screen,'                            BodyPartID = part.ID,','''                            BodyPartID = part.ID,
                            HitArmor = CombatSystem.IsHitLocation(part) ? CombatSystem.GetPartAV(actor, part) : (int?)null,''')
edit(screen,'                Value = CombatSystem.GetAV(actor).ToString()','                Value = ArmorValueText(actor)')
edit(screen,'        private static readonly string[] StatPriority =','''        // The sidebar reads this every frame. Include real hit locations even when
        // the corresponding equipment slot is hidden (for example, no gloves owned).
        private static readonly List<BodyPart> ArmorParts = new List<BodyPart>(16);
        public static string ArmorValueText(Entity actor)
        {
            var body = actor.GetPart<Body>();
            if (body == null) return CombatSystem.GetAV(actor).ToString();

            int low = int.MaxValue, high = int.MinValue;
            body.GetParts(ArmorParts);
            foreach (var part in ArmorParts)
            {
                if (!CombatSystem.IsHitLocation(part)) continue;
                int av = CombatSystem.GetPartAV(actor, part);
                low = Math.Min(low, av);
                high = Math.Max(high, av);
            }
            ArmorParts.Clear();
            if (low > high) return CombatSystem.GetAV(actor).ToString();
            return low == high ? low.ToString() : $"{low}-{high}";
        }

        private static readonly string[] StatPriority =''')
edit(sb,'CombatSystem.GetAV(player).ToString()', 'InventoryScreenData.ArmorValueText(player)')
edit(icur,'            text.Append("\\n\\n").Append(InventoryDecisionDetails.Status(actor));','''            if (stats.Exists(s => s.Name == "AV" && s.Value.Contains("-")))
                text.Append("\\n\\nAV varies by hit location. Check Equipment for each part.");
            text.Append("\\n\\n").Append(InventoryDecisionDetails.Status(actor));''')
edit(el,'''            LLabel(new Rect(420, 146, 340, 24), $"HP {Value("Hitpoints")}   AV {Value("AV")}   DV {Value("DV")}", LMuted, 18);''','''            string armorLabel = _equipSlots.Any(slot => slot.HitArmor.HasValue) ? "AV by location" : "AV";
            string vitals = $"HP {Value("Hitpoints")}   DV {Value("DV")}   {armorLabel} {Value("AV")}";
            LLabel(new Rect(418, 146, 342, 24), vitals, LMuted, Mathf.Min(18f, 682f / vitals.Length));''')
edit(el,'''                LLabel(new Rect(card.x + 9, contentTop, card.width - 18, 18),
                    SkillScreenText.Fit(slot.BodyPartName ?? slot.SlotName, 23, 1), selected ? LGold : LMuted, 18);''','''                float nameWidth = card.width - 18;
                if (slot.HitArmor is int av)
                {
                    string protection = "AV " + av;
                    float width = protection.Length * 9 + 1;
                    nameWidth -= width + 9;
                    LLabel(new Rect(card.xMax - 9 - width, contentTop, width, 18), protection,
                        av > 0 ? LGreen : LMuted, 18);
                }
                LLabel(new Rect(card.x + 9, contentTop, nameWidth, 18),
                    SkillScreenText.Fit(slot.BodyPartName ?? slot.SlotName, (int)(nameWidth / 9), 1), selected ? LGold : LMuted, 18);''')
edit(tc,'''                        var actual = slot.GetType().GetField("HitArmor")?.GetValue(slot);
                        Assert.AreEqual(av, actual,''','''                        Assert.AreEqual(av, slot.HitArmor,''')

from pathlib import Path
import sys
r=Path(sys.argv[1])
uv,tc,el,pu,cs,bd,cmpfile,bs=map(Path,(r/'owned').read_text().splitlines())
def sub(f,x,y):
 s=f.read_text();assert s.count(x)==1,x;f.write_text(s.replace(x,y))
def section(f,start,stop,v):
 s=f.read_text();i=s.index(start);j=s.index(stop,i);f.write_text(s[:i]+v+s[j:])
sub(cs,'using CavesOfOoo.Core.Anatomy;', 'using CavesOfOoo.Core.Anatomy;\nusing CavesOfOoo.Core.Inventory.Planning;')
section(cs,'        private static List<WeaponSlot> GatherMeleeWeapons(', '            // Sort: primary first',(r/'selector.txt').read_text())
sub(cs,'            return result;\n        }\n\n        /// <summary>\n        /// Get defender\'s Dodge Value','        }\n\n        /// <summary>\n        /// Get defender\'s Dodge Value')
sub(cs,'        private struct WeaponSlot','        internal struct WeaponSlot')
section(bs,'            var body = actor?.GetPart<Body>();\n            if (body == null) return null;\n\n            Entity firstAny', '        private static void SetStat(','''            var attacks = CombatSystem.PreviewHandAttacks(actor);
            return attacks.Count > 0 ? attacks[0].Weapon.ParentEntity : null;
        }

''')
section(cmpfile,'        // Mirrors only the current natural-hand admission', '        private static void AddChoice(','''        private static Entity ActiveNaturalAttack(BodyPart part)
        {
            var attack = CombatSystem.CurrentHandAttack(part)?.ParentEntity;
            return attack == part._DefaultBehavior ? attack : null;
        }

''')
section(bd,'            // Match GatherMeleeWeapons:', '            if(part.Parts!=null)foreach(var child in part.Parts)if(HasNatural', '''            if(part._DefaultBehavior==item && !part.Abstract && !part.IsUnsupported()
                && CombatSystem.CurrentHandAttack(part)?.ParentEntity==item)return true;
''')
sub(el,'        private void RenderAnatomicalEquipment()', (r/'ui.txt').read_text()+'        private void RenderAnatomicalEquipment()')
sub(el,'            var active = CurrentEquipmentSlot;\n            LFrame(BodyBounds,', '''            var active = CurrentEquipmentSlot;
            var attacks = CombatSystem.PreviewHandAttacks(PlayerEntity);
            LFrame(BodyBounds,''')
sub(el,'                float contentTop = card.center.y - 22;', '''                string swing = slot.SlotName == "Hand" && slot.BodyPartID > 0
                    ? HandSwingLabel(slot.BodyPartID, attacks,
                        slot.EquippedItem != null && RealEquipmentPart(slot)?.FirstSlotForEquipped == false)
                    : "";
                bool hasSwing = swing.Length > 0;
                float contentTop = card.center.y - (hasSwing ? 29 : 22);''')
sub(el,'contentTop + 23, card.width - 20, 20)','contentTop + (hasSwing ? 19 : 23), card.width - 20, 20)')
sub(el,'                LHit(card, LedgerHitKind.Equipment, i);','''                if (hasSwing)
                    LLabel(new Rect(card.x + 10, contentTop + 40, card.width - 20, 18),
                        SkillScreenText.Fit(swing, 26, 1), LMuted, 16);
                LHit(card, LedgerHitKind.Equipment, i);''')
sub(pu,'label = i => _itemActionPopup.BodyParts[i].GetDisplayName();','''var destinations = _itemActionPopup.BodyParts?.Select(part =>
                        ManualDestination(part, _itemActionPopup.Item)).ToArray();
                    label = i => destinations[i];''')
sub(pu,'SkillScreenText.Fit("Equip to " + slots, 72, 1)','SkillScreenText.Fit("Equip to " + HandDestination(plan, slots), 72, 1)')
sub(pu,'''                owner = _displaceConfirm.ItemToEquip.GetDisplayName();''','''                owner = _displaceConfirm.ItemToEquip.GetDisplayName();
                var placement = _displaceConfirm.EquipmentPlacement;
                if (placement?.ClaimedParts.Count > 0 && placement.ClaimedParts[0].Type == "Hand")
                    owner += "  /  " + HandDestination(placement, placement.ClaimedParts[0].GetDisplayName());''')

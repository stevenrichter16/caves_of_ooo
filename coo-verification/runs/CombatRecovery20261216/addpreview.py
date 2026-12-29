from pathlib import Path
t,s,ct=[Path(p) for p in (Path(__file__).parent/'owned').read_text().splitlines()]
def sub(p,x,y):
 a=p.read_text();assert a.count(x)==1,(p,x);p.write_text(a.replace(x,y))
a=t.read_text();assert a.count('ParentEntity.GetPart<CureTonicPart>()?.UseHint')==2
t.write_text(a.replace('ParentEntity.GetPart<CureTonicPart>()?.UseHint','SelfUseHint(actor)'))
sub(s, 'internal string Hint => cure?.UseHint;', 'internal string Hint => serving == null ? tonic?.SelfUseHint(actor) : null;')
sub(t,'            hp.BaseValue = Math.Min(hp.BaseValue + healed, hp.Max);\n            int actual = hp.Value - before;', '            int actual = RestoreHealth(hp, healed);')
sub(t,'            int before = hp.Value;\n            int actual = RestoreHealth(hp, healed);','            int actual = RestoreHealth(hp, healed);')
p='        private void ApplyHealing(Entity target, Random rng)'
sub(t,p,'''        // A use preview is the immediate gain on this actor, before anyone
        // else acts. Apply the same cap and stat modifiers to disposable copies.
        internal string SelfUseHint(Entity actor)
        {
            var cure = ParentEntity?.GetPart<CureTonicPart>();
            if (cure != null) return cure.UseHint;
            if (IsPreparedFood || string.IsNullOrEmpty(Healing)
                || actor?.GetStat("Hitpoints") is not Stat hp
                || !DiceRoller.TryGetHealingRange(Healing, out int low, out int high)) return null;

            int min = RestoreHealth(new Stat(hp), low);
            int max = RestoreHealth(new Stat(hp), high);
            string amount = min == max ? max.ToString() : $"{min}-{max}";
            string hint = max > 0 ? $"Restores {amount} HP now."
                : hp.Value >= hp.Max ? "HP is full." : "No HP gain.";
            if (actor.GetEffect<BleedingEffect>() != null) hint += " Won't stop bleeding.";
            if (ParentEntity?.GetPart<BrewItemPart>()?.GetEffects().Count > 0
                || ParentEntity?.HasPart<StatusTonicPart>() == true || !string.IsNullOrEmpty(StatBoost))
                hint += " Examine for other effects.";
            return hint;
        }

        static int RestoreHealth(Stat hp, int amount)
        {
            int before = hp.Value;
            hp.BaseValue = Math.Min(hp.BaseValue + amount, hp.Max);
            return hp.Value - before;
        }

'''+p)
target='        [TestCase("HealingTonic","FieldSatchel",26,0,true,'
sub(ct,target,'''        [Test] public void SelfHealingForecastFlagsMixedBrewsWithoutGivingThemStoredUse()
        {
            using var r = new Rig();
            var item = r.Factory.CreateEntity("BrewedTonic");
            item.GetPart<TonicPart>().Healing = "3d4";
            item.AddPart(new BrewItemPart { EffectsRaw = "Burning:2" });
            Assert.True(r.Pack.AddObject(item));
            var hp = r.Player.GetStat("Hitpoints"); hp.Max = 44; hp.BaseValue = 18;
            var row = InventorySystem.GetActions(r.Player, item).Single(a=>a.Command == "ApplyTonic");
            Assert.AreEqual("Restores 3-12 HP now. Examine for other effects.", row.Hint);
            Assert.AreEqual(18,hp.Value);
        }

'''+target)

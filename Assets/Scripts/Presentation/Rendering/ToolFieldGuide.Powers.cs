namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        enum Pattern { Shot, Oil, Cone, Line, Wood, Warm, Trail, Ring, Near, Self, Miss, Melee, Heat, Wall, Crop, Water, Cluster, Gear }
        enum Effect
        {
            None, Burn, PushWet, Push, Ice, Wet, Peace, Warm, Oil, PushFire, Beam, Blast, Heart, Flare, Char, Cool, Hobble, Root, Sleep, Spark, Shove, Volt, Last, Dry, Pull, Acid, Drain, Reset, Boost, Tap, Clean, Stun, Pin, Steam, Veil, Ground, Break, Nap, Bloom, Broken, Triple, Sunder, Bleed, SharedWound, SaintsLace
        }

        readonly struct Power
        {
            internal readonly string Id;
            internal readonly Pattern Pattern;
            internal readonly Effect Before, After;
            internal readonly Lesson Lesson;
            internal readonly bool Rite;

            internal Power(string id, Pattern pattern, Effect before, Effect after, string name,
                string prepare, string action, string result)
            {
                Id=id;
                Pattern=pattern;
                Before=before;
                After=after;
                Rite=id.StartsWith("Rites_");
                var place=id.StartsWith("Hydromancy_")?Place.Field:id.StartsWith("Pyromancy_")?Place.Camp:Place.Cave;
                Lesson=new Lesson(place,Tool.Magic,name,prepare,action,result);
            }
        }

        // The starter kit comes first. The remaining entries follow the skill schools.
        static readonly Power[] Powers =
        {
            new("Pyromancy_EmberSpit", Pattern.Shot, Effect.None, Effect.Burn, "Ember Spit",
                "Aim at the first creature", "Spit a small ember", "Light Burning on the target"),
            new("Pyromancy_FlamingHands", Pattern.Oil, Effect.None, Effect.Burn, "Flaming Hands",
                "Choose adjacent oil", "Blast the coated ground", "The oil catches fire"),
            new("Hydromancy_JetBlast", Pattern.Cone, Effect.None, Effect.PushWet, "Jet Blast",
                "Face a nearby group", "Blast water in a short cone", "Soaked and pushed back"),
            new("Galvanism_GroundSurge", Pattern.Line, Effect.None, Effect.Push, "Ground Surge",
                "Line up targets on the ground", "Send a shockwave 4 cells", "Knockback, 40% charge chance"),
            new("Cryomancy_RimeGrip", Pattern.Shot, Effect.Wet, Effect.Ice, "Rime Grip",
                "Aim at a Wet creature", "Grip one target at range", "Wet makes the freeze stronger"),
            new("Spellcraft_Calm", Pattern.Shot, Effect.None, Effect.Peace, "Calm",
                "Face a hostile creature", "Pacify the first one in line", "Up to 50 turns, hurt ends it"),
            new("Pyromancy_Kindle", Pattern.Shot, Effect.None, Effect.Burn, "Kindle",
                "Find a dry target in line", "Fire an ignition bolt", "Heat ignites the target"),
            new("Pyromancy_KindleFlame", Pattern.Wood, Effect.None, Effect.Burn, "Kindle Flame",
                "Choose adjacent tinder", "Warm the dry kindling", "Low-flashpoint fuel lights"),
            new("Pyromancy_Hearthwarm", Pattern.Warm, Effect.Ice, Effect.Warm, "Hearthwarm",
                "Choose an adjacent cold spot", "Anchor a warming aura", "60 J per pulse for 3 turns"),
            new("Pyromancy_Oilmark", Pattern.Trail, Effect.None, Effect.Oil, "Oilmark",
                "Choose 4 open cells in line", "Coat the ground with oil", "Fuel laid for a later spark"),
            new("Pyromancy_FlameJet", Pattern.Cone, Effect.None, Effect.Burn, "Flame Jet",
                "Face a group within 3 cells", "Sweep a cone of flame", "Burning foes and fiery ground"),
            new("Pyromancy_Backdraft", Pattern.Cone, Effect.None, Effect.PushFire, "Backdraft",
                "Face nearby enemies", "Cast into a 2-cell cone", "Heat, fire and knockback"),
            new("Pyromancy_Conflagration", Pattern.Ring, Effect.None, Effect.Burn, "Conflagration",
                "Stand amid dry targets", "Release a radius-2 fire wave", "Survivors catch fire"),
            new("Pyromancy_EmberVein", Pattern.Line, Effect.None, Effect.Beam, "Ember Vein",
                "Line up several creatures", "Fire a piercing heat beam", "Heat hits each body in line"),
            new("Pyromancy_Pyroclasm", Pattern.Near, Effect.Burn, Effect.Blast, "Pyroclasm",
                "Stand by a Burning creature", "Detonate its remaining burn", "Burn spent on a nearby blast"),
            new("Pyromancy_HeartFlame", Pattern.Self, Effect.None, Effect.Heart, "Heart Flame",
                "Spend half your current HP", "Store 3 charges for 5 turns", "Double base fire spell damage"),
            new("Pyromancy_ScorchRetort", Pattern.Miss, Effect.None, Effect.Flare, "Scorch Retort",
                "Passive on a missed attack", "Let the attacker miss", "3 Heat damage in return"),
            new("Pyromancy_Charsplit", Pattern.Melee, Effect.Char, Effect.Flare, "Charsplit",
                "Passive on Charred targets", "Land a melee hit", "+50% as bonus Heat damage"),
            new("Pyromancy_Cinder", Pattern.Shot, Effect.Char, Effect.Flare, "Cinder",
                "Passive on Charred targets", "Cast a damaging fire spell", "+33% direct fire damage"),
            new("Cryomancy_ChillDraft", Pattern.Heat, Effect.None, Effect.Cool, "Chill Draft",
                "Stand next to hot material", "Exhale a chilling draft", "100 J of heat removed"),
            new("Cryomancy_IceLance", Pattern.Shot, Effect.None, Effect.Ice, "Ice Lance",
                "Choose a target in line", "Launch a lance of ice", "Cold damage and deep chill"),
            new("Cryomancy_ColdSnap", Pattern.Ring, Effect.None, Effect.Hobble, "Cold Snap",
                "Stand within 2 cells", "Hobble the nearby group", "-3 DV for 6 turns"),
            new("Cryomancy_Frostbind", Pattern.Near, Effect.None, Effect.Root, "Frostbind",
                "Face an adjacent creature", "Bind its feet for 4 turns", "Rooted, still able to attack"),
            new("Cryomancy_GlacialWall", Pattern.Wall, Effect.None, Effect.Ice, "Glacial Wall",
                "Leave 2 cells open ahead", "Raise ice across the route", "3 temporary ice barriers"),
            new("Cryomancy_Hibernate", Pattern.Self, Effect.None, Effect.Sleep, "Hibernate",
                "Start with missing health", "Enter stasis for 10 turns", "Heal 5% max HP each turn"),
            new("Cryomancy_RimeNova", Pattern.Ring, Effect.None, Effect.Ice, "Rime Nova",
                "Get within 2 cells", "Send out a ring of rime", "Cold hits, survivors freeze"),
            new("Cryomancy_FrostRetort", Pattern.Miss, Effect.None, Effect.Cool, "Frost Retort",
                "Passive on a missed attack", "Let the attacker miss", "3 Cold damage in return"),
            new("Cryomancy_BrittleStrike", Pattern.Melee, Effect.Ice, Effect.Cool, "Brittle Strike",
                "Passive on a Frozen target", "Land a melee hit", "+50% as bonus Cold damage"),
            new("Galvanism_ArcBolt", Pattern.Shot, Effect.None, Effect.Spark, "Arc Bolt",
                "Line up a creature", "Launch a bolt of current", "Target becomes Electrified"),
            new("Galvanism_BacklashCoil", Pattern.Ring, Effect.None, Effect.Shove, "Backlash Coil",
                "Start next to foes", "Release a static pulse", "Foes pushed up to 2 cells"),
            new("Galvanism_Overload", Pattern.Line, Effect.Wet, Effect.Volt, "Overload",
                "Line up Wet conductors", "Chain lightning through them", "Conductors take damage"),
            new("Galvanism_RailSpike", Pattern.Line, Effect.None, Effect.Last, "Rail Spike",
                "Line up several targets", "Pierce the row with current", "Only the last gains charge"),
            new("Galvanism_Thunderclap", Pattern.Ring, Effect.Wet, Effect.Spark, "Thunderclap",
                "Soak nearby foes first", "Clap thunder within 2 cells", "Double damage on Wet targets"),
            new("Galvanism_ShockRetort", Pattern.Miss, Effect.None, Effect.Volt, "Shock Retort",
                "Passive on a missed attack", "Let the attacker miss", "3 Electric damage in return"),
            new("Galvanism_GroundStrike", Pattern.Melee, Effect.Spark, Effect.Volt, "Ground Strike",
                "Passive on Electrified foes", "Strike with a melee weapon", "+50% as Electric damage"),
            new("Hydromancy_ConjureRain", Pattern.Crop, Effect.None, Effect.Wet, "Conjure Rain",
                "Stand beside dry crops", "Call rain within 3 cells", "Crop moisture replenished"),
            new("Hydromancy_ConjureWater", Pattern.Water, Effect.None, Effect.Wet, "Conjure Water",
                "Pick ground within 2 cells", "Conjure a stream of water", "A puddle forms on the tile"),
            new("Hydromancy_DrenchLob", Pattern.Cluster, Effect.None, Effect.Wet, "Drench Lob",
                "Find a cluster of foes", "Lob water at the first body", "Soaked in a 2-cell radius"),
            new("Hydromancy_DryingBreeze", Pattern.Self, Effect.Wet, Effect.Dry, "Drying Breeze",
                "Stand in a temporary film", "Dry yourself and nearby cells", "Wet and water film removed"),
            new("Hydromancy_Quench", Pattern.Shot, Effect.None, Effect.Wet, "Quench",
                "Aim down a clear line", "Hit a creature with water", "Soaked and cooled by 150 J"),
            new("Hydromancy_Undertow", Pattern.Line, Effect.None, Effect.Pull, "Undertow",
                "Choose a line 3 cells long", "Pull with a surge of water", "Soaked and drawn closer"),
            new("Corrosion_AcidSpray", Pattern.Shot, Effect.None, Effect.Acid, "Acid Spray",
                "Line up a creature", "Spray acid at the first body", "Corrosion coats the target"),
            new("Corrosion_CausticTrail", Pattern.Trail, Effect.None, Effect.Acid, "Caustic Trail",
                "Aim along 3 clear cells", "Lay a contact hazard", "Acid film lasts 4 turns"),
            new("Corrosion_CausticDraw", Pattern.Shot, Effect.Acid, Effect.Drain, "Caustic Draw",
                "First target must be Acidic", "Draw in its corrosion", "Acid damage spends the mark"),
            new("Corrosion_AcidRetort", Pattern.Miss, Effect.None, Effect.Drain, "Acid Retort",
                "Passive on a missed attack", "Let the attacker miss", "3 Acid damage in return"),
            new("Corrosion_Etch", Pattern.Melee, Effect.Acid, Effect.Drain, "Etch",
                "Passive on an Acidic target", "Land a melee hit", "+50% as bonus Acid damage"),
            new("Spellcraft_ArcaneSurge", Pattern.Self, Effect.None, Effect.Reset, "Arcane Surge",
                "Start with cooling abilities", "Release an arcane surge", "Other cooldowns reset"),
            new("Spellcraft_Empower", Pattern.Shot, Effect.None, Effect.Boost, "Empower",
                "Passive on damaging spells", "Cast a damaging spell", "2 extra spell damage"),
            new("Spellcraft_LeyTap", Pattern.Self, Effect.None, Effect.Tap, "Ley Tap",
                "Spend 15% of current HP", "Store 1 charge for 3 turns", "Add twice HP spent to damage"),
            new("Spellcraft_WardGleam", Pattern.Gear, Effect.Acid, Effect.Clean, "Ward Gleam",
                "Equip a corroded item", "Cleanse the equipped gear", "Acidic and Charred removed"),
            new("Spellcraft_SharedWound", Pattern.Cluster, Effect.None, Effect.SharedWound, "The Shared Wound",
                "Choose a body near others", "Bind up to five for 4 turns", "30% of each wound echoes"),
            new("Spellcraft_SaintsLace", Pattern.Self, Effect.None, Effect.SaintsLace, "Saint's Lace",
                "Grow four fronds for 8 turns", "One absorbs up to 4 damage", "A quiet turn regrows one"),
            new("Rites_StormAnvil", Pattern.Ring, Effect.Spark, Effect.Stun, "Storm Anvil",
                "Prime foes with charge", "Spend 1 ink on a storm ring", "Charge spent, targets stunned"),
            new("Rites_HangingBolt", Pattern.Shot, Effect.Wet, Effect.Pin, "Hanging Bolt",
                "Mark one creature with Wet", "Spend 1 ink to pin it", "1 mark buys 2 turns pinned"),
            new("Rites_RenderedSteam", Pattern.Ring, Effect.Steam, Effect.Steam, "Rendered Steam",
                "Wet and Burning together", "Spend 1 ink to make steam", "Bonus damage and confusion"),
            new("Rites_ScaldingVeil", Pattern.Self, Effect.Wet, Effect.Veil, "Scalding Veil",
                "Start with Wet on yourself", "Spend 1 ink and boil it off", "Scalding veil for 8 turns"),
            new("Rites_Fulmination", Pattern.Shot, Effect.Wet, Effect.Ground, "Fulmination",
                "Choose a Wet target", "Spend 1 ink to strike", "Charge enters the ground"),
            new("Rites_ShatteredRime", Pattern.Cone, Effect.Ice, Effect.Break, "Shattered Rime",
                "Face marked foes in a cone", "Spend 1 ink to shatter rime", "Marked survivors lose armor"),
            new("Rites_StillHeart", Pattern.Shot, Effect.Wet, Effect.Nap, "Still Heart",
                "Mark one target with Wet", "Spend 1 ink to still it", "8 turns asleep per mark"),
            new("Rites_VerdigrisBloom", Pattern.Ring, Effect.Acid, Effect.Bloom, "Verdigris Bloom",
                "Mark nearby foes with acid", "Spend 1 ink on an acid bloom", "Armor shatters, acid lingers"),
            new("Rites_HollowCoin", Pattern.Shot, Effect.Triple, Effect.Broken, "Hollow Coin",
                "Stack 3 different marks", "Spend 1 ink to call in all 3", "3 marks leave a Broken target"),
            new("Rites_SunderingWord", Pattern.Ring, Effect.Wet, Effect.Sunder, "Sundering Word",
                "Mark nearby targets", "Spend 1 ink on the word", "Marked foes Broken and Weak"),
            new("Rites_BloodletterLedger", Pattern.Shot, Effect.Wet, Effect.Bleed, "Bloodletter's Ledger",
                "Mark the target and lose HP", "Spend 1 ink to draw blood", "Bleed foe, heal 4 HP per mark"),
        };
        // A direction key can aim a cone or a ray. Use the same shape in
        // the demonstration and the hotbar without changing input mode.
        internal static bool IsConePower(string source)
        {
            if (string.IsNullOrEmpty(source)) return false;
            foreach (var power in Powers)
                if (power.Pattern == Pattern.Cone && power.Id == source) return true;
            return false;
        }

        public static int MagicCount => Powers.Length;
        public static string SpellChapter(int index)
        {
            var power=Powers[index];
            var lesson=power.Lesson;
            return string.Join("\t",power.Id,lesson.Name,lesson.Prepare,lesson.Action,lesson.Result);
        }
    }
}

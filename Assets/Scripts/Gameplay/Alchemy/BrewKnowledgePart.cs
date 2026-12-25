using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// The crafter's permanent alchemy discovery log. Keyed by BREW-RULE ID,
    /// not by reagent combination: discovering "heat + combustible = fire"
    /// once covers every reagent pair that satisfies it — knowledge
    /// transfers, which is the RPG-progression heart of the system
    /// (Docs/CRAFTING-ALCHEMY-SYSTEM.md §2.2).
    ///
    /// Read back by the journal through WorldLessons.
    /// </summary>
    public class BrewKnowledgePart : Part
    {
        public override string Name => "BrewKnowledge";

        /// <summary>The whole log, comma-separated. Public so the ordinary part
        /// writer saves it: the set itself is private, and until this field the
        /// "permanent" log was silently empty after every load. A save from
        /// before it simply has none.</summary>
        public string DiscoveredRulesRaw = "";

        [NonSerialized] private HashSet<string> _rules;
        [NonSerialized] private string _parsedFrom;

        private HashSet<string> Rules
        {
            get
            {
                if (_rules != null && _parsedFrom == DiscoveredRulesRaw) return _rules;
                _rules = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string id in (DiscoveredRulesRaw ?? "").Split(','))
                    if (!string.IsNullOrWhiteSpace(id)) _rules.Add(id.Trim());
                _parsedFrom = DiscoveredRulesRaw;
                return _rules;
            }
        }

        private bool Add(string ruleId)
        {
            if (!Rules.Add(ruleId.Trim())) return false;
            _parsedFrom = DiscoveredRulesRaw = string.Join(",", _rules);
            return true;
        }

        /// <summary>Returns true only when the rule was NEWLY discovered.</summary>
        public bool Discover(string ruleId)
        {
            if (string.IsNullOrWhiteSpace(ruleId))
                return false;

            return Add(ruleId);
        }

        public bool Knows(string ruleId)
        {
            return !string.IsNullOrWhiteSpace(ruleId) && Rules.Contains(ruleId.Trim());
        }

        public IReadOnlyCollection<string> GetDiscoveredRules()
        {
            return Rules;
        }

        public void RestoreDiscoveredRules(IEnumerable<string> ruleIds)
        {
            DiscoveredRulesRaw = "";
            if (ruleIds == null)
                return;

            foreach (string ruleId in ruleIds)
            {
                if (!string.IsNullOrWhiteSpace(ruleId))
                    Add(ruleId);
            }
        }
    }
}

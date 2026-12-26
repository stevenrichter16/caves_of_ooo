using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Re-read only testimony heard by this listener. A family member's
    /// private knowledge and the current state of the house are out of scope.
    /// Keep statements in the past tense so old reports can be contradicted.
    /// </summary>
    internal static class HouseConversationNotes
    {
        public static IReadOnlyList<string> Read(Entity listener)
        {
            var known = listener?.GetPart<KnowledgePart>();
            if (known == null) return System.Array.Empty<string>();

            var lines = new List<string>();
            void Heard(string topic, string line)
            {
                if (known.Knows(topic, 3)) lines.Add(line);
            }

            Heard("vex.theron.sent-to-sael", "Theron Vex said Sael loaded the crates and watched where they went.");
            Heard("vex.sael.war-camps", "Sael saw Vex crates opened at spear racks in camps upriver.");
            Heard("vex.valdris.offer", "Sael said Valdris had asked to buy Vex healing draughts.");
            Heard("vex.vorus.letter", "Theron read Vorus's letter and wanted Nyla to hear it.");
            Heard("thresker.senna", "Petra said Senna's records were locked in Maren's workroom.");
            Heard("thresker.holt.salt-sales", "Holt said Maren sold salt from crates behind the grain.");

            return lines;
        }
    }
}

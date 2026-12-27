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
            Heard("vex.reported.sael", "I told Theron that Sael had died.");
            Heard("vex.reported.nyla", "I told Theron that Nyla had died.");
            Heard("vex.sael.war-camps", "Sael saw Vex crates opened at spear racks in camps upriver.");
            Heard("vex.valdris.offer", "Sael said Valdris had asked to buy Vex healing draughts.");
            Heard("vex.vorus.letter", "Theron read Vorus's letter and wanted Nyla to hear it.");
            // Keep the speaker and the offer separate. Neither a shared family
            // flag nor a path taken in an older save proves what the player heard.
            if (known.Knows("thresker.senna.account", 3))
                lines.Add("Senna's accounts set aside a length of thread for learners and a second try at the knot.");
            else if (known.Knows("thresker.holt.satchel", 3))
                lines.Add("Holt showed me a stiff seam in Senna's traveling satchel.");
            else Heard("thresker.senna", "Petra said her aunt Senna kept the weaving records.");
            Heard("thresker.holt.salt-sales", "Holt said Maren sold salt from crates behind the grain.");
            Heard("thresker.corvin.heard", "Corvin heard Holt's account from me and promised to speak to Maren.");
            if (known.Knows("thresker.maren.accepted", 3))
                lines.Add("Maren agreed to put two names on the sales after I brought her Corvin's answer.");
            else if (known.Knows("thresker.corvin.open-trade", 3))
                lines.Add("Corvin agreed to meet the merchant and sign alongside Maren.");
            else Heard("thresker.maren.open-trade", "Maren offered to trade openly if Corvin met the merchant himself.");

            if (known.Knows("thresker.petra.warp", 3))
                lines.Add("Petra accepted a lesson. Corvin would hold the warp while she tried the second turn.");
            else if (known.Knows("thresker.corvin.warp", 3))
                lines.Add("Corvin offered to hold the warp for Petra while she practiced.");
            else if (known.Knows("thresker.petra.turn", 3))
                lines.Add("Petra asked if Corvin would help her with the second turn of the knot.");
            else Heard("thresker.petra.heard", "I told Petra about the salt behind the grain.");

            return lines;
        }
    }
}

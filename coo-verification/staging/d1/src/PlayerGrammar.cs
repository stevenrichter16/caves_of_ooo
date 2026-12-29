using System;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Day to day D.1 (Docs/DAY-TO-DAY.md): the log speaks to you. Most messages are
    /// built as "{display name} {verb}s …", and the player's display name is "you", so the
    /// log read "you is confused!", "you picks up tepuibone." and "you's overload finds no
    /// conductors." A message that begins with the lowercase subject "you " (only a
    /// template produces that; authored second-person lines are capitalised) gets
    /// second-person agreement on its first verb and a capital; "you's " becomes "Your ".
    /// Every other message is returned unchanged, and nothing is allocated for it.
    /// </summary>
    public static class PlayerGrammar
    {
        private static readonly string[] Adverbs = { "always", "sometimes", "perhaps", "afterwards", "towards", "nevertheless" };

        public static string Normalize(string message)
        {
            if (message == null || message.Length < 4 || message[0] != 'y') return message;
            if (message.StartsWith("you's ", StringComparison.Ordinal)) return "Your " + message.Substring(6);
            if (!message.StartsWith("you ", StringComparison.Ordinal)) return message;
            int start = 4, end = start;
            while (end < message.Length && char.IsLetter(message[end])) end++;
            string word = message.Substring(start, end - start);
            string second = SecondPerson(word);
            return second == null ? "You" + message.Substring(3) : "You " + second + message.Substring(end);
        }

        /// <summary>The second-person form of a third-person singular verb, or null when the
        /// word is not one (already second person, an adverb, or not ending in s).</summary>
        public static string SecondPerson(string v)
        {
            if (string.IsNullOrEmpty(v)) return null;
            switch (v) { case "is": return "are"; case "was": return "were"; case "has": return "have"; case "does": return "do"; case "goes": return "go"; }
            if (v.Length < 3 || v[v.Length - 1] != 's') return null;
            if (Array.IndexOf(Adverbs, v) >= 0) return null;
            if (v.EndsWith("ss", StringComparison.Ordinal) || v.EndsWith("us", StringComparison.Ordinal) || v.EndsWith("is", StringComparison.Ordinal)) return null;
            if (v.Length > 4 && v.EndsWith("ies", StringComparison.Ordinal)) return v.Substring(0, v.Length - 3) + "y";
            if (v.EndsWith("sses", StringComparison.Ordinal) || v.EndsWith("ches", StringComparison.Ordinal) || v.EndsWith("shes", StringComparison.Ordinal)
                || v.EndsWith("xes", StringComparison.Ordinal) || v.EndsWith("zzes", StringComparison.Ordinal) || v.EndsWith("oes", StringComparison.Ordinal))
                return v.Substring(0, v.Length - 2);
            return v.Substring(0, v.Length - 1);
        }
    }
}

using System.Collections.Generic;
using System.IO;

namespace CavesOfOoo.Core
{
    public static partial class CombatHistory
    {
        // Session only. Standalone entity graphs must not transplant cross-life references.
        internal static void Write(SaveWriter writer)
        {
            writer.WriteCheck("CombatHistory.v1");
            writer.Write(Count);
            foreach (var entry in records)
            {
                writer.Write(entry.Tick);
                writer.WriteString(entry.Title);
                writer.WriteString(entry.Location);
                writer.WriteString(entry.Power);
                writer.Write(entry.Facts.Count);
                foreach (var fact in entry.Facts)
                {
                    writer.Write((int)fact.Kind);
                    writer.WriteString(fact.Subject);
                    writer.WriteString(fact.Text);
                    writer.Write(fact.Before);
                    writer.Write(fact.After);
                    writer.Write(fact.Origin);
                }
            }
        }

        internal static List<CombatInteraction> Read(SaveReader reader)
        {
            reader.ExpectCheck("CombatHistory.v1");
            int count = reader.ReadInt();
            if (count < 0) throw new InvalidDataException("Invalid combat history.");
            var loaded = new List<CombatInteraction>();
            for (int i = 0; i < count; i++)
            {
                int tick = reader.ReadInt();
                string title = reader.ReadString();
                string location = reader.ReadString();
                string power = reader.ReadString();
                int lines = reader.ReadInt();
                if (lines <= 0 || title == null || location == null || power == null) throw new InvalidDataException("Invalid combat interaction.");
                var facts = new List<CombatFact>();
                for (int j = 0; j < lines; j++)
                {
                    int kind = reader.ReadInt();
                    string subject = reader.ReadString(), text = reader.ReadString();
                    int before = reader.ReadInt(), after = reader.ReadInt(), origin = reader.ReadInt();
                    if (kind < 0 || kind > (int)CombatChange.Accuracy || origin < 0 || origin > i)
                        throw new InvalidDataException("Invalid combat consequence.");
                    facts.Add(new CombatFact((CombatChange)kind, subject, text, before, after, origin));
                }
                loaded.Add(new CombatInteraction(i + 1, tick, title, location, power, facts));
            }
            reader.CombatCount = loaded.Count;
            return loaded;
        }

        internal static void SaveOrigins(SaveWriter writer, Effect effect)
        {
            var ids = effect.HistoryGeneration == Generation ? effect.HistoryOrigins : null;
            writer.Write(ids?.Count ?? 0);
            if (ids != null) foreach (int number in ids) writer.Write(number);
        }

        internal static void ReadOrigins(SaveReader reader, Effect effect)
        {
            int count = reader.ReadInt();
            if (count < 0 || count > reader.CombatCount) throw new InvalidDataException("Invalid effect history.");
            int previous = 0;
            for (int i = 0; i < count; i++)
            {
                int id = reader.ReadInt();
                if (id <= previous || id > reader.CombatCount) throw new InvalidDataException("Invalid effect origin.");
                (effect.HistoryOrigins ??= new List<int>()).Add(id);
                previous = id;
            }
            effect.HistoryGeneration = unchecked(Generation + 1);
        }
    }
}

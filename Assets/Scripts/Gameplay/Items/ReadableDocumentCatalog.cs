using System;
using System.Collections.Generic;
using UnityEngine;

namespace CavesOfOoo.Core
{
    /// <summary>Cached canonical reading copies. Loading and inspection do not
    /// change campaign knowledge, consume RNG or access repository source files.</summary>
    public static class ReadableDocumentCatalog
    {
        public sealed class Document
        {
            public string Id { get; }
            public string Blueprint { get; }
            public string Title { get; }
            public string Text { get; }
            public string Source { get; }
            private readonly Row row;
            internal Document(Row row)
            {
                this.row = row;
                Id = row.Id; Blueprint = row.Blueprint; Title = row.Title; Source = row.Source;
                Text = row.Id == DroversTally.DocumentId ? TallyText(false, row.TallyEndings.Original) : row.Text;
            }

            internal string TextFor(Entity copy)
            {
                if (Id != DroversTally.DocumentId || copy?.BlueprintName != Blueprint) return Text;
                string witnessed = copy.GetProperty(DroversTally.WitnessedInvitation);
                string bearing = witnessed ?? copy.GetProperty(DroversTally.Invitation);
                switch (bearing)
                {
                    case DroversTally.OnTheRoad: return TallyText(witnessed != null, row.TallyEndings.OnTheRoad);
                    case "north": case "northeast": case "east": case "southeast":
                    case "south": case "southwest": case "west": case "northwest":
                        return TallyText(witnessed != null, row.TallyEndings.Nearby.Replace("{bearing}", bearing));
                    default: return Text;
                }
            }

            private string TallyText(bool witnessed, string invitation)
            {
                string account = witnessed ? row.Text + " " + row.TallyEndings.AfterOffering : row.Text;
                return account + "\n\n" + row.TallyEndings.AtCamp + " " + invitation;
            }
        }

        [Serializable] internal sealed class Row
        { public string Id, Blueprint, Title, Text, Source; public TallyEndings TallyEndings; }
        [Serializable] internal sealed class TallyEndings
        {
            public string AfterOffering, AtCamp, Original, Nearby, OnTheRoad;
            public bool HasText => !string.IsNullOrWhiteSpace(AfterOffering) || !string.IsNullOrWhiteSpace(AtCamp)
                || !string.IsNullOrWhiteSpace(Original)
                || !string.IsNullOrWhiteSpace(Nearby) || !string.IsNullOrWhiteSpace(OnTheRoad);
        }
        [Serializable] private sealed class FileData { public Row[] Documents; }
        private static Dictionary<string, Document> byId;
        private static IReadOnlyList<Document> documents;
        private static List<string> issues;

        /// <summary>Validated artifacts in authored order; malformed rows are
        /// omitted and explained by Validate. Entries themselves are immutable.</summary>
        public static IReadOnlyList<Document> All { get { EnsureLoaded(); return documents; } }

        public static Document Get(string id)
        {
            EnsureLoaded();
            return id != null && byId.TryGetValue(id, out var document) ? document : null;
        }

        /// <summary>Returns a copy of catalog errors without altering the loaded data.</summary>
        public static IReadOnlyList<string> Validate()
        { EnsureLoaded(); return issues.ToArray(); }

        private static void EnsureLoaded()
        {
            if (byId != null) return;
            var asset = Resources.Load<TextAsset>("Content/Data/Documents/CodexDocuments");
            Load(asset != null ? asset.text : null);
        }

        // Internal seam for malformed-content controls without changing Resources.
        internal static void Load(string json)
        {
            byId = new Dictionary<string, Document>(StringComparer.Ordinal);
            var valid = new List<Document>();
            issues = new List<string>();
            var blueprints = new HashSet<string>(StringComparer.Ordinal);
            FileData data = null;
            try { if (!string.IsNullOrWhiteSpace(json)) data = JsonUtility.FromJson<FileData>(json); }
            catch (Exception) { issues.Add("Document catalog is not valid JSON."); }
            if (data?.Documents == null || data.Documents.Length == 0)
                issues.Add("Document catalog has no document rows.");
            else foreach (var row in data.Documents)
            {
                if (row == null || string.IsNullOrWhiteSpace(row.Id)
                    || string.IsNullOrWhiteSpace(row.Blueprint) || string.IsNullOrWhiteSpace(row.Title)
                    || string.IsNullOrWhiteSpace(row.Text) || string.IsNullOrWhiteSpace(row.Source))
                { issues.Add("Document row is missing an ID, blueprint, title, text or source."); continue; }
                // Unity can materialize an empty nested object when the JSON field is absent.
                if (row.Id == DroversTally.DocumentId || row.TallyEndings?.HasText == true)
                {
                    var endings = row.TallyEndings;
                    if (row.Id != DroversTally.DocumentId || row.Blueprint != DroversTally.Blueprint
                        || string.IsNullOrWhiteSpace(endings?.AfterOffering) || string.IsNullOrWhiteSpace(endings.AtCamp)
                        || string.IsNullOrWhiteSpace(endings.Original) || string.IsNullOrWhiteSpace(endings.OnTheRoad)
                        || string.IsNullOrWhiteSpace(endings.Nearby) || !endings.Nearby.Contains("{bearing}"))
                    { issues.Add("Invalid drover's tally endings: " + row.Id); continue; }
                }
                if (byId.ContainsKey(row.Id) || blueprints.Contains(row.Blueprint))
                { issues.Add("Duplicate document ID or blueprint: " + row.Id); continue; }
                var document = new Document(row);
                byId.Add(row.Id, document); blueprints.Add(row.Blueprint); valid.Add(document);
            }
            documents = valid.AsReadOnly();
        }

        public static void ResetForTests() { byId = null; documents = null; issues = null; }
    }
}

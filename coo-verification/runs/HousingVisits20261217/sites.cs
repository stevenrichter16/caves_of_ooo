            var sites = ClustersIn(zone.ZoneID, zone);
            if (sites.Count == 0) return null;
            var report = Report(sites);
            return "You keep here: " + report.things + "." + report.status;
        }

        // A single camp can use a short list and a single status line. For several camps
        // a separate list of quantities is ambiguous, especially if one box is empty.
        static (string things, string status) Report(List<HeldPlace> sites)
        {
            if (sites.Count == 1)
            {
                var only = sites[0];
                var things = Things(only.Fixtures);
                return (only.Name == "" ? things : only.Name + " (" + things + ")", Status(only.Fixtures));
            }

            var names = new HashSet<string>(StringComparer.Ordinal);
            var repeated = new HashSet<string>(StringComparer.Ordinal);
            foreach (var site in sites)
                if (!names.Add(site.Name)) repeated.Add(site.Name);
            if (names.Count == 1 && names.Contains(""))
            {
                var fixtures = new List<Entity>();
                foreach (var site in sites) fixtures.AddRange(site.Fixtures);
                if (Status(fixtures) == "") return (Things(fixtures), "");
            }

            var groups = new List<string>();
            foreach (var site in sites)
            {
                string label = site.Name;
                if (label == "" || repeated.Contains(label))
                    label = $"{(label == "" ? "Camp" : label)} ({site.X},{site.Y})";
                groups.Add(label + " (" + Things(site.Fixtures, inline: true) + ")");
            }
            return (string.Join(", ", groups), "");
        }

        static string Things(IEnumerable<Entity> fixtures, bool inline = false)
        {
            var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var e in fixtures)
            {
                string name = inline ? Detail(e, showEmpty: true) ?? e.GetDisplayName() : e.GetDisplayName();
                name = StorageLabels.WithMark(e, name);
                counts[name] = counts.TryGetValue(name, out int n) ? n + 1 : 1;
            }
            var parts = new List<string>();
            foreach (var pair in counts)
                parts.Add(pair.Value == 1 ? pair.Key : pair.Key + " (x" + pair.Value + ")");
            return string.Join(", ", parts);
        }


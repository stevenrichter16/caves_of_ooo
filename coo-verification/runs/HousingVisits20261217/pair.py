import sys,pathlib
p=pathlib.Path(sys.argv[1]);s=p.read_text()
s=s.replace('''                var things = Things(only.Fixtures);
                return (only.Name == "" ? things : only.Name + " (" + things + ")", Status(only.Fixtures));''','''                // Labels distinguish otherwise identical boxes or hearths in a single room, too.
                bool inline = only.Fixtures.Count > 1 && only.Fixtures.Exists(e => !string.IsNullOrEmpty(StorageLabels.MarkText(e)));
                var things = Things(only.Fixtures, inline);
                return (only.Name == "" ? things : only.Name + " (" + things + ")", inline ? "" : Status(only.Fixtures));''')
assert 'bool inline = only.Fixtures' in s
p.write_text(s)

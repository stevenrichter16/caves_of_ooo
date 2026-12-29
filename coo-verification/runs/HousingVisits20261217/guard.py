from pathlib import Path
import sys
s,l,t=map(Path,sys.argv[1:])
c=s.read_text()
i=c.index('            // Do not call a visible torn cloth')
j=c.index('\n        }',i)
s.write_text(c[:i]+'''            // Describe the visible cloth only. An unseen overlapping
            // provider must not change this line or its presence.
            return "This cloth gives shade only.";'''+c[j:])
c=t.read_text().replace('const string ThinTile = "Shade only. No cover from dives."','const string ThinTile = "This cloth gives shade only."')
t.write_text(c)
c=l.read_text()
c=c.replace('            if (ShadePart.CanopyLine(zone, cell) is string canopy) details.Add(canopy);\n','')
i=c.index('            string contents = BuildContentsLine')
j=c.index('            // Phase 10',i)
k=c.index('            string ground = ',i)
oldground=c[k:j]
c=c[:i]+'''            // Keep attacks, afflictions, the two fire timings and hazards
            // ahead of shelter in the small Look display. Preserve ordinary
            // detail order when there is no visible canopy at this square.
            string ground = CellStatusReadout.GroundLine(zone, cell, includeFishActivity);
            string canopy = compactFire ? null : ShadePart.CanopyLine(zone, cell);
            if (canopy != null)
            {
                if (!string.IsNullOrEmpty(ground)) details.Add(ground);
                details.Add(canopy);
            }

'''+c[i:k]+'''            if (canopy == null && !string.IsNullOrEmpty(ground))
                details.Add(ground);

'''+c[j:]
l.write_text(c)

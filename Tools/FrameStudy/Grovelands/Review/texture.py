"""Collect the sight fringe breakdown after detail.py. Disposable projects only."""
import hashlib
from pathlib import Path
import sys
p=Path(sys.argv[1]).resolve()
if (p/'.git').exists() or not (p/'.grove-study').exists() or not (p/'.frame-study').exists():
    raise ValueError('Use only the disposable FrameStudy player')
probe=p/'.grove-probe'
src=p/'Assets/Scripts'
art=src/'Presentation/Rendering'
def insert(file,key,sub):
    code=file.read_text()
    if code.count(key)!=1: raise ValueError((file,key))
    file.write_text(code.replace(key,sub))
walk=src/'BeatingRun.cs'
insert(walk,'ForestCounter.Enabled=true;', '''ForestCounter.Enabled=true;
            ForestCounter.Start();''')
insert(walk,'internal static bool Enabled;', '''internal static bool Enabled;
    internal static long total, upload, cells;
    internal static long[] cuts = new long[9];
    internal static void Start()
    {
        cells=total=upload=0;
        System.Array.Clear(cuts,0,cuts.Length);
    }''')
insert(walk,'measured.Clear();','''measured.Clear();
        using var cost=new StreamWriter(path.Replace("-detail.tsv","-veil.tsv"));
        long fog=total, transfer=upload, dirty=cells;
        cost.WriteLine("totalMs\\ttransferMs\\trepaintMs\\ttiles\\tclear\\textra\\tunknown\\tdarkMemory\\tlitMemory\\tcurrentEdge\\tcurrent\\tbase\\tedge");
        cost.WriteLine(FormattableString.Invariant($"{ms*fog:F4}\\t{ms*transfer:F4}\\t{ms*(fog-transfer):F4}\\t{dirty}\\t")+string.Join("\\t",cuts));''')
fog=art/'PeatWorksFog.cs'
for key,amount in [('Perf.FogCells++;','cells++'),('Perf.FogTicks+=Stopwatch.GetTimestamp()-started;','total+=Stopwatch.GetTimestamp()-started'),('Perf.FogUploadTicks+=Stopwatch.GetTimestamp()-beforeUpload;','upload+=Stopwatch.GetTimestamp()-beforeUpload')]:
    insert(fog,key,key+' if(global::ForestCounter.Enabled) global::ForestCounter.'+amount+';')
k='if (mask == FullSight) // All nine cells in sight.\n            {'
insert(fog,k,k+'\n                if(global::ForestCounter.Enabled) ++global::ForestCounter.cuts[0];')
k='int dark=Pattern(mask,vertical,horizontal,Unknown);'
insert(fog,k,k+'''
                if (global::ForestCounter.Enabled)
                    ++global::ForestCounter.cuts[state==Unknown ? 2 : state==Memory ?
                        (dark==0 ? 4 : 3) : dark==0 ? 6 : 5];''')
k='if (previous == key) return;'
insert(fog,k,'''if (previous == key)
            {
                if(global::ForestCounter.Enabled) ++global::ForestCounter.cuts[1];
                return;
            }''')
f=art/'EnvironmentSpriteRenderer.cs'
k='if(ForestCounter.Enabled)\n                ForestCounter.Add'
insert(f,k,'''if(ForestCounter.Enabled) ++ForestCounter.cuts[_reuseSurfaceLayers?8:7];
            if(ForestCounter.Enabled)
                ForestCounter.Add''')
probe.write_text(hashlib.sha256(probe.read_bytes()+Path(__file__).read_bytes()).hexdigest()+'\n')

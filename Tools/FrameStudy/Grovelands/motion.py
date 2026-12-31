"""Alternate performances. Only install in a private study player."""
def install(project, patch):
    src = project / "Assets/Scripts"
    render = src / "Presentation/Rendering"
    res = project / "Assets/Resources"

    patch(src / "ForestWalk.cs", "static double origin = -1;", '''
    internal static readonly int Trial=int.TryParse(Environment.GetEnvironmentVariable("COO_TRIAL"),out int trial) ? trial : 0;
    static double origin = -1;''')
    # Both .w lanes now belong to low sunlight. Use a study-only
    # uniform independent of the actual direction and time of day.
    patch(src / "ForestWalk.cs", "internal static void StartClock() => origin = Time.timeAsDouble;",
          'internal static void StartClock() { origin=Time.timeAsDouble; Shader.SetGlobalFloat("_GroveTrial",Trial); }')
    for file,symbol in [("GroveCanopy.cginc","COO_GROVE_CANOPY"),
                        ("GroveReflection.hlsl","COO_GROVE_REFLECTION")]:
        start="#define "+symbol
        patch(res/file, start, start+"\n#ifndef COO_GROVE_TRIAL\n#define COO_GROVE_TRIAL\nfloat _GroveTrial;\n#endif")
    patch(src / "ForestWalk.cs", 'NewSheet("Corbel","great",36,6,24);',
          'NewSheet("Corbel","great",36,6,24);\n        NewSheet("MossHulk","bodies",2,2);'
          '\n        NewSheet("Listener","hands",32,8);')
    patch(res / "GroveCanopy.cginc", "half bright = key*aisle*hush*duration;", '''
        half bright = key*aisle*hush*duration;
        if (_GroveTrial == 1)
        {
            float beam = 176 - 184*frac(_GroveLight.w/19);
            bright = (1-smoothstep(14,37,abs(track-beam)))*hush;
        }
        if (_GroveTrial == 2)
            bright = hush * (.48-.43*cos(.42*_GroveLight.w));
''')
    patch(res / "GroveReflection.hlsl",
          "float2 shift = floor(float2(shear + split,foot*4 + crease*wave*.8) + .5);", '''
    if (_GroveTrial == 1)
    {
        shear = 8.2*sin(.045*row - 1.2*_Seconds + p.x*.001);
        crease = 0;
    }
    if (_GroveTrial == 2)
        shear = (wave+stripe-.5)*(.4+8*smoothstep(.1,.86,sin(_Seconds*5.+p.x*.014)));
    float2 shift = floor(float2(shear + split,foot*4 + crease*wave*.8) + .5);
''')
    patch(render / "PeatWorksPalette.Clerestory.cs", "for (int x = 0; x < row.Length; ++x)", '''
                        if(global::ForestWalk.Trial==1) distance=distance==0 ? 0 : 12;
                        if(global::ForestWalk.Trial==2) distance=System.Math.Abs(4-pose);
                        for (int x = 0; x < row.Length; ++x)''')

    # The cap and rows get three hand-registered experiments each, on a
    # temporary atlas extension. No extra sprites in the shipping atlas.
    palette = render / "PeatWorksPalette.cs"
    last="LivingEnd" if (render/"PeatWorksPalette.Living.cs").exists() else "SeepEnd"
    def extend(before,after):
        patch(palette,before.replace("SeepEnd",last),after.replace("SeepEnd",last))
    extend("private const int Count = ((SeepEnd + Columns", '''
        private const int StudySpan = TendedPocket-Corbel;
        private const int Count = ((SeepEnd + 3*StudySpan + Columns''')
    patch(palette, "sheet = Sheet(Height);", "StudyFrames(); sheet = Sheet(Height);")
    extend("if (index >= Mire && index < Spent", '''
            if (global::ForestWalk.Trial!=0 && index>=Corbel && index<TendedPocket)
            {
                int a=page+SeepEnd+index-Corbel;
                var walk=ScriptableObject.CreateInstance<SeasonalStandTile>();
                var still=Frame(slot);
                walk.breeze=new[]{still,still,Frame(a),Frame(a+StudySpan),Frame(a+2*StudySpan),still,still,still};
                walk.speed=global::ForestWalk.Trial==1 ? 3.5f : 2.75f;
                tile=walk;
            }
            else if (index >= Mire && index < Spent''')
    extend("private static Texture2D Sheet(int height)", '''
        void StudyFrames()
        {
            int which=global::ForestWalk.Trial;
            if(which==0) return;
            int Index(int slot,int x,int y) => (slot/Columns*H+H-1-y)*Width+(slot%Columns)*W+x;
            for(int dusk=0;dusk<2;++dusk)
            for(int key=0;key<3;++key)
            for(int i=Corbel; i<TendedPocket; ++i)
            {
                int a=dusk*Count+i, b=dusk*Count+SeepEnd+i-Corbel+key*StudySpan;
                int panels=i-Corbel<24 ? 4 : 6;
                int column=(i-Corbel)%panels;
                bool high=((i-Corbel)/panels&1)==0;
                int v=(i-TendedBed)%CourseCount;
                for(int y=0;y<H;++y)
                for(int x=0;x<W;++x)
                {
                    int k=Index(b,x,y);
                    var p=endpoints[Index(a,x,y)];
                    endpoints[k]=p;
                    if(i<TendedBed)
                    {
                        int line=high ? y : y+H, u=column*16+x;
                        if(which==1 && line is >2 and <34)
                        {
                            // The whole weight of the cap bobs twice.
                            int push=key==0 ? 1 : key==1 ? 2 : -1;
                            if(y+push>=0 && y+push<H) endpoints[k]=endpoints[Index(a,x,y+push)];
                        }
                        if(which==2 && line is >12 and <36 && p.a>0 && p.r>105 &&
                            Math.Abs(u-(key+1)*panels*4)<10)
                        {
                            // One warm reflection runs under the pinned lip.
                            p.r=(byte)Math.Min(255,p.r+57);
                            p.g=(byte)Math.Min(255,p.g+45);
                            p.b=(byte)Math.Min(255,p.b+20);
                            endpoints[k]=p;
                        }
                        if(which==3 && Math.Abs(u-(key+1)*panels*4)<18 && high && y<21)
                            endpoints[k]=endpoints[Index(a,x,y+1)];
                    }
                    else
                    {
                        if(which==1 && x>0 && x<15 && y<14)
                            endpoints[k]=endpoints[Index(a,x+(key==2 ? -1 : 1),y)];
                        if(which==2 && (v is 3 or 5 or 8 or 9 or 10 or 12) &&
                            x>3 && x<12 && y>2 && y<14 && key==(v+2)%3)
                            endpoints[k]=endpoints[Index(a,x,y+1)];
                    }
                }
            }
        }

        private static Texture2D Sheet(int height)''')

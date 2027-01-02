#ifndef COO_GROVE_CANOPY
#define COO_GROVE_CANOPY
sampler2D _GroveRoof;

// One visible tip per receiving square. Look up its direction at the
// *centre* of that square. Interpolating unrelated origins across the
// edge would paint a bar between a hanging gill and the blue footlights.
half FoldLamp(half3 code, float2 within, float2 map, float seconds, out half3 colour, out float2 delta)
{
    float2 v = floor(float2(code.gb) * 255 + .5);
    half amber = step(128,v.x);
    delta = v - float2(64 + 128*amber,128) + within * float2(16,-24);
    colour = lerp(half3(.029,.52,.73),half3(1,.406,.082),amber);
    // Warm bulbs hang above the work. The buds only rake the low step.
    float2 d = delta - float2(0,1.5+6*amber);
    d.y *= 1.51-.60*amber;
    half r = length(d);
    half reach = 1-smoothstep(1,25+12*amber,r);
    half core = 1-smoothstep(0,12+4*amber,length(delta));
    // Native tip position also drives the actual hanging gill. All
    // receivers of that gill, including a moving shoulder, breathe together.
    float2 tip = floor(map - delta + .5);
    float phase = frac(dot(tip,float2(13,7)) / 64) * (64*.09817);
    half breath = 1+.039*sin(.86*seconds + phase);
    return code.r * (.76*reach+.39*core) * breath;
}

// Native, north-down coordinates shared by the ground and character shaders.
// Trunks anchor the canopy. Passing banks of cloud travel much faster than
// individual leaves and can extinguish an entire patch of sunlight.
// The same pair of high narrow windows crosses shoulders and stone.
// Map Y grows downwards. This is indirect indoor light only.
float4 _WritingLight;
half LampOnPage(float2 p)
{
    // Native desk height. The spill skims the nearby chair but never
    // extends to the next table. Each wick disappears with its own desk.
    float2 u=(p-_WritingLight.xy)*float2(.023,.020);
    float2 v=(p-_WritingLight.zw)*float2(.023,.020);
    half falloff=saturate(1-min(dot(u,u),dot(v,v)));
    return falloff*falloff;
}

half FireOnCloth(float2 p,float phase)
{
    float2 r=(p-_WritingLight.xy)*float2(.021,.025);
    half radius=dot(r,r);
    half heat=saturate(1-radius);
    return heat*heat*(.59+.41*smoothstep(.017,.18,radius))*(.93+.045*sin(6*phase)+.024*sin(17*phase));
}

half HallWindows(float2 p, float2 map, float2 drift, half low, half wet)
{
    float2 d=map-_GroveRoom.xy;
    float u=d.x-.43*d.y+38*low;
    if(_GroveRoom.w==9)
    {
        // Light through the wicker comes in three close slits, the last
        // barely open. Pin them to the walls. Let the sun drift outside.
        float travel=abs(frac((u+.12*d.y)*.011)-.5)*92;
        half cut=(1-smoothstep(1,13,travel))+.62*(1-smoothstep(1,7,abs(travel-17)));
        half light=(1-smoothstep(-159,220,d.x));
        return saturate(.18+.42*light+.51*cut)*(.97-.65*wet);
    }
    if(_GroveRoom.w==8)
    {
        // Reflected light caught in the timber over the open fronts.
        // The three houses have different spans.
        float centre=abs(u-52);
        float edge=abs(abs(u-71)-419);
        float along=min(centre,edge);
        half fan=1-smoothstep(8,119,along);
        half lineGap=1-smoothstep(3,18,abs(along-34));
        half ripple=tex2D(_Grain,(p*float2(.035,.44)-drift*.05)/64).r;
        return saturate(.56*fan+.36*lineGap+.15*ripple)*(.99-.61*wet);
    }
    if(_GroveRoom.w==7)
    {
        // Daylight falls through spaces between panels. Stagger the
        // seams so the side facing the sun has the wider patches.
        float weave=abs(u)-319;
        half high=smoothstep(-137,56,d.y);
        float fold=weave-lerp(47,-59,high);
        half slit=1-smoothstep(4,23,abs(abs(fold+3)-64));
        half rim=1-smoothstep(2,11,abs(fold-39));
        half sun=1-smoothstep(13,107,abs(fold-81));
        half grain=tex2D(_Grain,(float2(p.x-.43*p.y,p.y)*float2(.11,.018)-drift*.016)/64).g;
        return saturate(.51*sun+.85*slit+.67*rim+.06)*(.81+.19*grain)*(1-.88*wet);
    }
    if(_GroveRoom.w==6)
    {
        // Window light stays low on the paper. Supplied desk lamps own
        // the warmer, local pool, including in daytime.
        half outer=1-smoothstep(16,123,abs(abs(u-75)-338));
        half middle=1-smoothstep(3,47,abs(abs(u)-249));
        half fine=1-smoothstep(3,12,abs(abs(u+31)-281));
        float2 along=float2(p.x-.43*p.y,p.y);
        half dust=tex2D(_Grain,(along*float2(.13,.018)-drift*.011)/64).g;
        return saturate(.63*outer+.49*middle+.28*fine)*(.64+.36*dust)*(1-.71*wet);
    }
    float slot=min(abs(abs(u+193)-80),abs(u-321));
    half upper=1-smoothstep(-86,49,d.y);
    half hall=1-smoothstep(9,68,slot);
    half thin=(1-smoothstep(4,14,abs(slot-21)))*.56+(1-smoothstep(2,6,slot))*.44;
    half door=(1-smoothstep(14,55,abs(d.x+191-.30*(d.y+61))))*smoothstep(-183,-54,d.y);
    half yard=1-smoothstep(0,67,abs(u+481));
    half shutter=1-smoothstep(7,70,abs(u-245));
    half split=lerp(.18*yard+.54*shutter,.72*hall+.37*thin+.42*door,upper);
    float2 along=float2(p.x-.43*p.y,p.y);
    half cloud=tex2D(_Grain,(p*.010-drift*.038)/64).a;
    half grain=tex2D(_Grain,(along*float2(.129,.012)-drift*.009)/64).g;
    return saturate(split*(.57+.42*grain+.27*cloud))*(1-.72*wet);
}

half GroveOpening(float2 p, float2 map, float3 motion, half cover,
                  out half shaft, out half cloud, out half2 roof)
{
    float2 drift = motion.xy;
    float2 q = float2(p.x - .43*p.y, p.y);
    half crown = tex2D(_Grain,(p*float2(.009,.014)-drift*.003)/64).r;
    half fringe = tex2D(_Grain,(p*float2(.034,.046)-drift*.021)/64).g;
    half band = tex2D(_Grain,(q*float2(.033,.003)-drift*.008)/64).b;
    half slit = tex2D(_Grain,(q*float2(.168,.008)-drift*.032)/64).g;
    shaft = smoothstep(.42,.77,band*.62+slit*.38);
    shaft = shaft*.68 + smoothstep(.66,.88,slit)*smoothstep(.33,.72,band)*.32;
    // Keep the sharp cores of the rays. Break up the broad wash in
    // denser wood using the same slit sample on bodies and ground.
    shaft *= 1 - motion.z * (.67 - .67*smoothstep(.44,.82,slit));
    half weather = tex2D(_Grain,((p-drift*5.5)*float2(.005,.009))/64).a;
    cloud = smoothstep(.47,.80,weather*.84+fringe*.16);
    half openness = smoothstep(.33,.68,crown*.57 + fringe*.22 + band*.21 - cover*.30) * (1-.84*cloud);
    // The pitch is shared by the field, the bark and the travelers.
    // In low sun the far rank catches first and the near rank last.
    float rake = _GroveDrift.w * (1-.74*_Wind.z);
    half angle = abs(rake);
    roof = 0;
    UNITY_BRANCH
    if (_GroveRoom.z == 1)
    {
        float2 d = map - _GroveRoom.xy;
        float style = abs(_GroveRoom.w);
        float phase = _GroveLight.w * .18;
        float2 air = float2(sin(phase + map.y*.023),sin(phase*.63 + map.x*.017));
        // A heavy bough, almost still. Looser leaves shift farther. Only the
        // floating drawing moves, always by whole native pixels.
        float2 shift = floor(.5 + air*float2(1.7,1.1) + (fringe-.5)*2.4);
        shift += floor(.5+float2(-41,15)*rake);
        half code = tex2D(_GroveRoof,(map-shift)/float2(1280,600)).r;
        half frond = saturate((code-.503)*2.05);
        half window = code < .5 ? code*2 : 0;
        // A single opening slides across the rank. It dies before
        // reaching the spring. The next one starts in shade.
        float side = sign(_GroveRoom.w);
        float progress = frac(_GroveLight.w / 48 + .04);
        float duration = smoothstep(.03,.25,progress)*(1-smoothstep(.76,.98,progress));
        float path = -side*d.x;
        float track = path-.28*d.y;
        float across = 193-185*progress;
        float ahead = -207+326*progress;
        half key = 1-smoothstep(17,109,abs(track-across+24*(fringe-.5)));
        half aisle = 1-smoothstep(81,193,abs(d.y-ahead+19*(crown-.5)));
        half hush = smoothstep(16,68,path)*(1-smoothstep(145,198,path));
        half bright = key*aisle*hush*duration;
        half canopy = smoothstep(.27,.79,crown*.48+fringe*.32+band*.2);
        if (style == 2)
        {
            // Two low banks keep a long, oblique stretch of moss between them.
            bright = .35*(1-smoothstep(26,107,abs(d.y+.26*d.x)))*canopy;
            window = 0;
        }
        UNITY_BRANCH
        if (angle > .001)
        {
            // Seen between the trunks, a low broken blade of daylight
            // instead of the upright travelling break in the roof.
            float rowY = d.y+rake*(107+.16*d.x)+16*(fringe-.5);
            half blade = 1-smoothstep(15,72,abs(rowY));
            half ends = 1-smoothstep(103,287,abs(d.x-64*rake));
            half streak = blade*ends*(.60+.40*canopy);
            bright = lerp(bright,streak*(style==2 ? .48 : 1.16),angle);
            window = lerp(window,smoothstep(.42,.73,fringe*.6+crown*.4)*ends,angle);
        }
        half gaps = saturate(window*(.72+.39*fringe)+.19*smoothstep(.66,.82,fringe)*shaft);
        half sun = bright*(.41+.32*canopy+.44*gaps)*(1-cloud*.46);
        openness = saturate(.14+.27*canopy+.86*sun-.21*cover)*(1-.96*frond);
        roof = half2(frond, gaps * bright * (1-.54*cloud));
        shaft = (.12*shaft+.54*sun+.37*gaps*bright)*(1-.95*frond);
    }
    else if (_GroveRoom.z == 2)
    {
        // Keep a horizontal strip of diffuse light along the passage.
        // The sharp openings in this wood belong to the reflected sky.
        float2 d = map - _GroveRoom.xy;
        half reach = 1-smoothstep(22,110,abs(d.y + 45*(crown-.5)));
        reach = lerp(reach,1-smoothstep(16,86,abs(d.y+rake*(81+.17*d.x)+37*(crown-.5))),angle);
        openness = saturate(.18 + .37*reach + .22*fringe - .34*cover);
        shaft *= .19*reach;
    }
    else if (_GroveRoom.z == 3)
    {
        // A wide side light in a broken court, a low oblique one under
        // the big overhanging lip. These are fixed gaps in the roof.
        float2 d = map - _GroveRoom.xy;
        bool family = _GroveRoom.w == 1;
        float lip = d.y - 28 + d.x*(family ? -.54 : .13) + 55*(crown-.5);
        half wash = 1-smoothstep(13,family ? 152 : 97,abs(lip + (fringe-.5)*36));
        // Skim the oldest cap. Let the light slide under the near lip
        // at the other end of the day. Leave the actual notch open.
        float fold = d.y+34*rake+.15*d.x*rake+24*(fringe-.5);
        wash = lerp(wash,1-smoothstep(16,87,abs(fold)),angle);
        float2 swing = float2(.63+fringe, .44+band)*sin(.31*_GroveLight.w+.013*map.y);
        half code = tex2D(_GroveRoof,(map-floor(swing+.5))/float2(1280,600)).r;
        half plate = saturate((code-.503)*2.04);
        half seam = code < .5 ? code*2 : 0;
        half bridge = smoothstep(.08,.84,crown*.62+band*.38);
        half slip = seam*(.24+.76*bridge)*(1-cloud);
        slip += angle*.66*wash * smoothstep(.36,.73,band*.73+fringe*.27)*(1-plate);
        openness = saturate(.12 + wash*(.41+.43*fringe) + .17*band - .27*cover
            + .6*slip)*(1-.84*plate);
        shaft = ((.31 + .36*shaft)*wash*(1-.79*cloud)+.45*slip)*(1-.81*plate);
        roof = half2(plate,slip);
        if (_GroveRoom.w == 4)
        {
            // Broadstep. A long rift in the crown follows the sweep between
            // two facing banks. Light enters through the gap in unequal fans,
            // catching a wheel and then the heel of the opposite rake mark.
            float along=d.x-.36*d.y;
            float centre=d.y+.375*clamp(d.x,-528,528);
            half open=1-smoothstep(30,129,abs(centre+24*rake+28*(fringe-.5)));
            float sweep=along-92*rake+9*(fringe-.5);
            half first=1-smoothstep(6,137,abs(sweep-88));
            half pair=1-smoothstep(12,96,abs(sweep+279));
            half east=1-smoothstep(21,97,abs(sweep-452));
            half split=smoothstep(.24,.83,slit*.81+band*.19);
            half beam=(first+.82*pair+.62*east)*(.19+.81*open) *
                (1-.81*cloud)*(1-.94*plate);
            openness=saturate(.45*openness+.44*open+.15*slip+beam*(.47+.38*split));
            shaft=.29*shaft+beam*(.10+.63*split+.67*smoothstep(.64,.89,slit));
            roof.y=slip*(.36+.48*open);
        }
        else if (_GroveRoom.w == 3)
        {
            // A high gap passes over the apron of the theatre. The long
            // walk goes out of that light twice, catching smaller breaks
            // near the loading bay and again by the hanging wash.
            float run = d.x - .43*d.y + 48*rake + 4*(fringe-.5);
            half height = 1-smoothstep(74,259,abs(d.y+17));
            half arch = (1-smoothstep(7,54,abs(run-35)))*height;
            half bay = 1-smoothstep(8,79,abs(run-413));
            half cloth = 1-smoothstep(3,38,abs(run+349));
            half back = 1-smoothstep(45,197,abs(d.y+45));
            half spring = (1-smoothstep(5,54,abs(run+552))) *
                (1-smoothstep(39,116,abs(d.y-192)));
            half shafts = arch + (.77*bay+.66*cloth)*back + .88*spring;
            half ribs = smoothstep(.29,.81,slit*.68+band*.32);
            half narrow = smoothstep(.57,.88,slit);
            half opening = shafts * (1-.87*cloud) * (1-.96*plate);
            shaft = .56*shaft + opening*(.21+.57*ribs+.46*narrow);
            openness = saturate(.76*openness+.12*wash+.06*fringe+
                opening*(.59+.37*ribs)+.22*slip);
            roof.y = slip*(.39+.38*shafts);
        }
    }
    else if (_GroveRoom.z == 4)
    {
        float2 d = map - _GroveRoom.xy;
        bool work = _GroveRoom.w == 1;
        float width = work ? 139 : 96;
        float corner = work ? 0 : -153;
        float strip = d.x-.43*d.y - corner + (fringe-.5)*43;
        half raking = 1-smoothstep(49,width*1.65,abs(strip));
        half edge = 1-smoothstep(32,128,abs(d.y+42+(crown-.5)*81));
        // Lower than the seed heads, stray horizontal light revisits
        // the last worked furrow, leaving the far half of the plot still.
        half crossLight = 1-smoothstep(16,91,abs(d.y+84*rake+.17*d.x*rake+26*(fringe-.5)));
        raking = lerp(raking,crossLight*(.4+.7*smoothstep(.25,.7,crown)),angle);
        edge = lerp(edge,crossLight,angle);
        half ribbons = smoothstep(.24,.63,.57*slit+.43*fringe);
        // The heavy grain follows the passing gust well after the tips.
        // Anchor the stems. Weight increases toward their high ends.
        float weight = saturate((221-d.y)*.0033);
        float phase = .47*_GroveLight.w-map.x*.014*_Wind.x+map.y*.006;
        float swell = sin(phase)*.50 + .25*sin(.65*phase) + (fringe-.5);
        float lean = (2+5.5*_Wind.z)*weight*swell;
        float2 wind = floor(.5+lean*float2(_Wind.x,.22*_Wind.y)+float2(-58,19)*rake*weight);
        half code = tex2D(_GroveRoof,(map-wind)/float2(1280,600)).r;
        half seed = saturate((code-.503)*2.04);
        half glean = edge*smoothstep(.39,.71,band+.22*fringe-.09*cloud);
        openness = saturate(.13+.64*raking+.26*edge-.26*cover+.26*glean)*(1-.85*seed);
        shaft = ((.18+.49*ribbons)*raking + .22*edge*(1-cloud)+.15*glean)*(1-.90*seed);
        roof = half2(seed,glean);
    }
    else if (_GroveRoom.z == 5)
    {
        // One break over the cistern, a much smaller one at the river.
        // Fragment the light on the long approach rather than striping it.
        float2 d = map - _GroveRoom.xy;
        float path = d.x-.43*d.y-(fringe-.5)*48+36*rake;
        half fall = 1-smoothstep(24,134,abs(path));
        half run = 1-smoothstep(76,246,abs(d.y+10+(crown-.5)*70));
        half court = fall*run;
        half bank = 1-smoothstep(14,98,abs(path+300));
        half joint = max(court,.64*bank*run);
        half leaves = smoothstep(.39,.72,fringe*.49+crown*.51);
        openness = saturate(.20+.43*joint+.23*leaves+.12*openness-.28*cover-.21*cloud);
        shaft *= (.50+.58*joint)*(.79+.21*leaves);
    }
    else if (_GroveRoom.z == 6)
    {
        // A slow, broken cloud on the river plain. The rabbit runs sit
        // in the morning light. The court catches the sun by noon.
        float2 d=map-_GroveRoom.xy;
        float reach=d.x-.53*d.y+(fringe-.5)*45+99*rake;
        half pool=1-smoothstep(15,148,abs(reach));
        half breeze=smoothstep(.32,.65,.54*fringe+.46*crown);
        half field=1-smoothstep(13,141,abs(reach+260-52*band));
        half silver=1-smoothstep(12,74,abs(reach-161));
        half breakLight=max(pool,max(.72*field,.68*silver));
        openness=saturate(.21+.50*breakLight+.24*breeze-.24*cover-.34*cloud);
        shaft*=(.16+.92*breakLight)*(.62+.38*breeze);
        if(_GroveRoom.w==1)
        {
            // A long slit through the high cloud, low across the
            // pale wheel tracks. Separate smaller pools at the yards.
            half run=1-smoothstep(12,88,abs(d.y+.14*d.x+(band-.5)*81));
            half yard=1-smoothstep(20,176,abs(abs(reach)-367));
            half sun=max(run*(.46+.54*breeze),yard*(.38+.46*crown));
            openness=saturate(.13+.58*sun+.19*breeze-.24*cover-.24*cloud);
            // Keep the second pair of fingers lit when the larger
            // river break is on the opposite side of the court.
            shaft*=.76+.51*sun;
            shaft+=.32*sun*sun*(.52+.48*fringe)*(1-.68*cloud);
        }
        else if(_GroveRoom.w==2)
        {
            // Shore light comes down the long way across the lake.
            half cut=1-smoothstep(12,122,abs(reach+125));
            half split=1-smoothstep(14,143,abs(reach-322+42*band));
            half lake=max(cut,split);
            openness=saturate(.23+.44*lake+.32*breeze-.28*cover-.39*cloud);
            shaft=shaft*.78+.25*lake*lake*(1-.6*cloud)*(.56+.44*crown);
        }
        else if(_GroveRoom.w==9)
        {
            half east=smoothstep(-112,243,d.x+(fringe-.5)*74);
            half wheel=1-smoothstep(12,124,abs(reach+12));
            half hills=1-smoothstep(9,97,abs(reach+337-68*band));
            half sun=max(wheel,hills)*(.64+.36*breeze);
            openness=saturate(.42+.46*sun+.18*breeze-.30*cover-.33*cloud-.21*east);
            shaft=shaft*(1-.74*east)+.40*sun*sun*(1-.81*cloud);
        }
        else if(_GroveRoom.w==8)
        {
            // Black peat breaks the bright face of the water. Come
            // through the door into open air, then cross the slipways.
            float west=d.x-.28*d.y+413+63*rake;
            float east=d.x+.17*d.y-423+39*rake;
            half slips=max(1-smoothstep(25,153,abs(west)),1-smoothstep(23,129,abs(east)));
            half shore=smoothstep(-132,85,d.y);
            half bell=1-smoothstep(9,140,abs(d.x-.39*d.y+20*rake));
            half wash=1-smoothstep(11,79,abs(d.y+.065*d.x-14));
            half cut=(.59*slips+.56*bell)*(.3+.7*shore);
            openness=saturate(.24+cut+.23*wash+.16*breeze-.16*cover-.22*cloud);
            shaft=.36*shaft+(.62*slips+.34*bell)*(.43+.57*band)*(.25+.75*shore)*(1-.85*cloud);
        }
        else if(_GroveRoom.w==7)
        {
            // The worn rim is brightest towards the west. Leave the
            // well in the lee and break the right edge in small glints.
            float2 lens=float2(d.x+107-.37*d.y,1.31*d.y-11);
            half sunGate=1-smoothstep(3,144,abs(reach-292));
            half west=1-smoothstep(24,177,length(lens));
            half fork=1-smoothstep(5,26,abs(abs(reach+91)-59+15*band));
            half path=1-smoothstep(16,98,abs(d.y-37+.064*d.x));
            openness=saturate(.24+.31*west+.25*path+.28*sunGate+.11*breeze-.21*cover-.26*cloud);
            shaft=shaft*.48+(.58*west+.28*fork+.29*sunGate)*(.63+.37*fringe)*(1-.86*cloud);
        }
        else if(_GroveRoom.w==6)
        {
            // Two cool pools leave the ink well dark. One long opening
            // skims the planted edge and breaks at the public avenue.
            half spine=1-smoothstep(20,129,abs(reach+83));
            half row=1-smoothstep(6,76,abs(d.y-19+.05*d.x));
            half edge=1-smoothstep(4,27,abs(reach+82-34*band));
            half west=1-smoothstep(5,151,abs(reach+391));
            half east=1-smoothstep(4,168,abs(reach-297));
            half breakSky=max(spine,max(.64*west,.65*east))*(.51+.49*breeze);
            openness=saturate(.17+.50*breakSky+.13*row+.13*breeze-.26*cover-.25*cloud);
            shaft=shaft*.48+(.47*edge+.36*breakSky+.18*row)*(.70+.30*fringe)*(1-.86*cloud);
        }
        else if(_GroveRoom.w==5)
        {
            // Paired slits in the cloud rake the brass rails. At their feet
            // a separate, wider pool carries the eye across to the well.
            half rail=1-smoothstep(6,68,abs(abs(reach+164)-81));
            half tip=1-smoothstep(2,22,abs(abs(reach+150+27*band)-81));
            half upper=saturate(.67-.003*d.y);
            half dock=1-smoothstep(23,158,abs(reach-316));
            half yard=max(.86*dock,pool);
            openness=saturate(.16+.43*yard+.53*rail*upper+.21*breeze-.27*cover-.31*cloud);
            shaft=.52*shaft+(.31*yard+.42*rail*upper+.38*tip*upper)*(.40+.60*fringe)*(1-.81*cloud);
        }
        else if(_GroveRoom.w==4)
        {
            // The open sky sweeps over the sorted fragments and breaks
            // against the dyed eaves. Keep the visitor's waist in shade.
            half pin=1-smoothstep(3,35,abs(reach-60+25*band));
            half veil=1-smoothstep(12,130,abs(reach-91));
            half touch=saturate(1-abs(.0037*(d.y+156)));
            half school=1-smoothstep(16,130,abs(reach+301));
            openness=saturate(.21+.34*veil+.16*school+.17*breeze+.09*pool-.35*cover-.32*cloud);
            shaft=.50*shaft+(.6*pin+.36*veil)*touch*(.42+.58*fringe)*(1-.88*cloud);
        }
        else if(_GroveRoom.w==3)
        {
            // Low light follows the loaded side of the yard, crossing
            // the old cart ruts. A cooler pocket separates the bunkhouses.
            half lift=1-smoothstep(12,118,abs(reach+119));
            half apron=1-smoothstep(6,102,abs(reach-211+40*band));
            half dust=saturate(1-abs(.0024*d.x-.005*d.y));
            half door=max(lift,apron*.83);
            half ray=1-smoothstep(4,28,abs(reach+96+16*(band-.5)));
            openness=saturate(.18+.61*door+.13*pool+.18*breeze-.33*cover-.32*cloud);
            shaft=shaft*.94+(.55*door+.39*ray)*(.47+.53*fringe)*(.44+.56*dust)*(1-.87*cloud);
        }
    }
    return openness;
}
#endif

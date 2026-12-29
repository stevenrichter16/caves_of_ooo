from pathlib import Path
r=Path('Assets/Scripts/Presentation/Rendering')
f=r/'EnvironmentSpriteRenderer.cs'
s=f.read_text().replace('PaintFlatWallShadow(zone, x, zoneY, pos, flat);','PaintFlatWallShadow(zone, x, zoneY, pos, flat, front);')
s=s.replace('if (_peatWorks != null && PeatWorksRelief.Supports(zone)\n                && _peatWorks.Step != PeatWorksRelief.LightStep(WorldClock.CurrentTick))','if (_peatWorks != null && _peatWorks.Step != PeatWorksRelief.LightStep(WorldClock.CurrentTick)\n                && PeatWorksRelief.Supports(zone))')
f.write_text(s)
f=r/'EnvironmentSpriteRenderer.FlatShadow.cs'
s=f.read_text().replace('Vector3Int pos, in FlatPixelGreyboxCell flat)','Vector3Int pos, in FlatPixelGreyboxCell flat, Tile tile)').replace('            var tile = flat.ForegroundTile;\n','')
f.write_text(s)
f=r/'PeatWorksRelief.Quay.cs'
s=f.read_text().replace('''            => boatyard.IsApproach(x,y) && (y==12 || x==40 || x<35 || x>45
                || y<12 && x==boatyard.Rooms[1].DoorX);''','''        {
            if (!boatyard.IsApproach(x,y)) return false;
            // Only the main hauling line and the actual house approaches get
            // stone. The reserved maneuvering space stays open, packed earth.
            if (y==12 || x==40 && y>12) return true;
            if (y<12)
                foreach (var room in boatyard.Rooms)
                    if (x==room.DoorX && y>=room.DoorY) return true;
            return false;
        }''').replace('foreach (var room in boatyard.Rooms)\n                    if (x==room.DoorX && y>=room.DoorY) return true;', '''for (int i=0;i<boatyard.Rooms.Count;i++)
                    if (x==boatyard.Rooms[i].DoorX && y>=boatyard.Rooms[i].DoorY) return true;''')
s=s.replace('owner?.BlueprintName','owner?.BlueprintName')
f.write_text(s)
f=r/'PeatWorksPalette.District.cs'
s=f.read_text().replace('            return FloorFrame(x,y);','''            if (id==SumpholdCompositionPlan.ZoneID && x>=37 && x<42 && y>=3 && y<6)
                return Marquetry+5*(y-3)+x-37;
            return FloorFrame(x,y);''')
f.write_text(s)
f=r/'PeatWorksPalette.Quay.cs'
s=f.read_text().replace('0x404735,0x525331,0x695834,0x7b603b,0x84653e,0x906f44,0x9c7a48,0xb89760','0x47512f,0x585c34,0x6b613b,0x77643f,0x816942,0x876f45,0x967848,0xb19864').replace('0x142c31,0x1e3435,0x2b3236,0x35333a,0x39383d,0x453f44,0x52484a,0x705952','0x173338,0x213637,0x2b353c,0x30353e,0x39383d,0x3c3e44,0x51474a,0x705952')
s=s.replace('DryWell = Descent+1, QuayEnd = DryWell+1','DryWell = Descent+1, Marquetry = DryWell+1, QuayEnd = Marquetry+15')
s=s.replace('int p=Patch(key,x,y,1)*2+Patch(key,x,y,3)+N(13)-6;', 'int p=Patch(key,x,y,1)+Patch(key,x,y,3)/2+N(19)-9;').replace('Math.Clamp((p+196)/42,0,6)','Math.Clamp((p+168)/42,0,6)')
s=s.replace('int a=along && (mask&8)!=0 ? 0 : 3;','int a=along && (mask&8)!=0 ? 0 : 2+N(3);').replace('int b=along && (mask&2)!=0 ? 16 : 13;', 'int b=along && (mask&2)!=0 ? 16 : 12+N(3);')
s=s.replace('if (along && N(2)==0)','if ((along || winnow(i)) && N(2)==0)').replace('(along || winnow(i))','(along || i==1)').replace('Span(x+1,y,w-2,Sandstone[5]);','Span(x+1,y,w-2,Sandstone[4+N(2)]);')
s=s.replace('''                Start(Descent,0); Stairwell();
            }''','''                Start(Descent,0); Stairwell();
                Start(Marquetry,0,5,3); RopeInlay();
            }

            // A braided border and paired lozenges cut into the service floor.
            private void RopeInlay()
            {
                for (int y=0;y<H*3;y++)
                for (int x=0;x<W*5;x++)
                {
                    int edge=Math.Min(Math.Min(x,79-x),Math.Min(y,71-y));
                    int knot=Math.Abs(Math.Abs(x-40)-18)+Math.Abs(y-36);
                    int course=(x+y)/4;
                    int dark=dusk?0x142835:0x234143, mid=dusk?0x1e3741:0x32514e;
                    int c=course%2==0 ? mid : (dusk?0x213b45:0x375550);
                    if (edge<7) c=edge switch
                    {
                        0 or 6 => Ink, 2 or 5 => Sandstone[4],
                        3 when course%2==0 => Sandstone[5], _ => dark
                    };
                    else if (knot==17 || knot==13) c=Patina;
                    else if (knot==15 || knot==5) c=Sandstone[5];
                    else if (knot<5) c=wood[2];
                    if (edge>7 && (x%16==0 || y%12==0)) c=dark;
                    Dot(x,y,c);
                }
            }''')
f.write_text(s)

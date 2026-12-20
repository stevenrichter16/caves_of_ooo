using System;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    // Saved per owner. Old sills and pitched panels still give their original
    // square a floor and cover. They no longer draw a facade over the room.
    internal static class BuildingBlocks
    {
        internal const string Boards="Building.Boards", Canopy="Building.Canopy";
        internal enum Deck { None, Boards, LegacySill, Flags, Brick, Rush }
        internal enum Roof { None, Panel=7 }

        internal static Deck Flooring(Entity e)=>e?.BlueprintName=="Floor" ?
            (Deck)e.GetIntProperty(Boards) : Deck.None;
        internal static Roof Roofing(Entity e)=>e?.BlueprintName=="CampAwning" &&
            e.GetIntProperty(Canopy)>0 ? Roof.Panel : Roof.None;

        internal static int Wear(long hp,int maximum)
            => hp<=0 ? -1 : hp*2<=maximum ? 2 : hp<maximum ? 1 : 0;

        internal static Entity FloorBlock(EntityFactory factory,Deck deck)
        {
            var floor=factory.CreateEntity("Floor");
            if(floor?.GetPart<RenderPart>() is not RenderPart render ||
               floor.GetPart<PhysicsPart>() is not PhysicsPart physics)return null;
            physics.Solid=false;
            physics.Takeable=false;
            render.DisplayName=deck switch
            {
                Deck.Flags=>"limestone flags", Deck.Brick=>"fired brick floor",
                Deck.Rush=>"woven rush mat", _=>"timber floor"
            };
            render.RenderLayer=0;
            floor.SetIntProperty(Boards,(int)deck);
            floor.AddPart(new DestructiblePart { HP=18,MaxHP=18 });
            return floor;
        }

        static Entity RoofBlock(EntityFactory factory)
        {
            var panel=Zone.FixedCanopy(factory,Canopy,"roof panel",
                "This panel shelters one square. Its neighbors and the floor beneath it are separate pieces.");
            if(panel==null)return null;
            panel.SetIntProperty(Canopy,(int)Roof.Panel);
            panel.GetPart<ShadePart>().Radius=0;
            panel.GetPart<RenderPart>().RenderLayer=0;
            return panel;
        }

        // An intact room needs a complete shell, including its corners. Test
        // the plan before allocating anything. A door is framed by two walls,
        // with a floor on one side and the exterior on the other.
        static bool Enclosed(string[] rows)
        {
            char At(int i,int j)=>j>=0 && j<rows.Length && i>=0 && i<rows[j].Length ? rows[j][i] : ' ';
            bool Inside(char c)=>c is 'o' or 'f' or 'b' or 'm';
            bool door=false;
            for(int j=0;j<rows.Length;j++)
            for(int i=0;i<rows[j].Length;i++)
            {
                char c=At(i,j);
                if(c==' ' || c=='#')continue;
                if(Inside(c))
                {
                    for(int u=i-1;u<=i+1;u++)
                    for(int v=j-1;v<=j+1;v++)
                        if(At(u,v)==' ')return false;
                    continue;
                }
                if(c is not ('|' or '-'))return false;
                int dx=c=='|' ? 1 : 0,dy=1-dx;
                if(At(i+dy,j+dx)!='#' || At(i-dy,j-dx)!='#')return false;
                char a=At(i+dx,j+dy),b=At(i-dx,j-dy);
                if(!(Inside(a) && b==' ' || Inside(b) && a==' '))return false;
                door=true;
            }
            return door;
        }

        // | crosses east-west, - crosses north-south. Thresholds stay bare
        // so closing the leaf can still reject a body or a dropped item.
        // The caller owns the transaction.
        // # stone wall, o oak, f flags, b brick, m mat. Each indoor square
        // has its own destructible floor and independently removable cover.
        internal static bool Room(EntityFactory factory,int west,int north,
            Func<Entity,int,int,bool> place,params string[] rows)
        {
            if(!Enclosed(rows))return false;
            for(int j=0;j<rows.Length;j++)
            for(int i=0;i<rows[j].Length;i++)
            {
                int x=west+i,y=north+j;
                var part=rows[j][i];
                if(part==' ')continue;
                if(part is '|' or '-')
                {
                    var leaf=factory.CreateEntity("VillageDoor");
                    if(leaf?.GetPart<DoorPart>() is not DoorPart hinge || hinge.IsClosed)return false;
                    hinge.QuarterTurns=part=='|' ? 1 : 0;
                    if(!place(leaf,x,y))return false;
                    continue;
                }
                if(part=='#')
                {
                    if(!place(factory.CreateEntity("StoneWall"),x,y))return false;
                    continue;
                }
                var floor=part switch
                {
                    'o'=>Deck.Boards, 'f'=>Deck.Flags, 'b'=>Deck.Brick, 'm'=>Deck.Rush,
                    _=>throw new ArgumentException("Unknown floor material in room plan")
                };
                if(!place(FloorBlock(factory,floor),x,y) || !place(RoofBlock(factory),x,y))return false;
            }
            return true;
        }
    }
}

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

        static Entity FloorBlock(EntityFactory factory,Deck deck)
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

        // A construction plan, never an image. Empty positions preserve existing
        // fixtures, walls and open approaches. The caller owns the transaction.
        // # stone wall, o oak, f flags, b brick, m mat. Each indoor square
        // has its own destructible floor and independently removable cover.
        internal static bool Room(EntityFactory factory,int west,int north,
            Func<Entity,int,int,bool> place,params string[] rows)
        {
            for(int j=0;j<rows.Length;j++)
            for(int i=0;i<rows[j].Length;i++)
            {
                int x=west+i,y=north+j;
                var part=rows[j][i];
                if(part==' ')continue;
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

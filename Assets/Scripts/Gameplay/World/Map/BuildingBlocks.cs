using System;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    // Saved per owner, independent of the dimensions or address of the building.
    // The values are part of the save format. Append new modules at the end.
    internal static class BuildingBlocks
    {
        internal const string Boards="Building.Boards", Canopy="Building.Canopy",
            Framing="Building.Framing", Trade="Building.Trade";
        internal enum Deck { None, Boards, Sill }
        internal enum Roof { None, LeftPitch, Gable, RightPitch, Run, OpenBay, Eave }
        internal enum Frame { None, LeftPost, RightPost, LeftBase, RightBase }
        internal enum Sign { None, Aid, Timber, Produce }

        internal static Deck Flooring(Entity e)=>e?.BlueprintName=="Floor" ?
            (Deck)e.GetIntProperty(Boards) : Deck.None;
        internal static Roof Roofing(Entity e)=>e?.BlueprintName=="CampAwning" ?
            (Roof)e.GetIntProperty(Canopy) : Roof.None;

        internal static int Wear(long hp,int maximum)
            => hp<=0 ? -1 : hp*2<=maximum ? 2 : hp<maximum ? 1 : 0;

        internal static Entity FloorBlock(EntityFactory factory,Deck deck,Frame frame,Sign sign)
        {
            var floor=factory.CreateEntity("Floor");
            if(floor?.GetPart<RenderPart>() is not RenderPart render ||
               floor.GetPart<PhysicsPart>() is not PhysicsPart physics)return null;
            physics.Solid=false;
            physics.Takeable=false;
            render.DisplayName="timber floor";
            render.RenderLayer=0;
            floor.SetIntProperty(Boards,(int)deck);
            floor.SetIntProperty(Framing,(int)frame);
            floor.SetIntProperty(Trade,(int)sign);
            floor.AddPart(new DestructiblePart { HP=18,MaxHP=18 });
            return floor;
        }

        internal static Entity RoofBlock(EntityFactory factory,Roof roof,Sign sign)
        {
            var panel=Zone.FixedCanopy(factory,Canopy,
                sign==Sign.Aid?"first-aid shelter roof":sign==Sign.Timber?"timber store roof":sign==Sign.Produce?"produce porch roof":"roof panel",
                "This section shelters the square beneath it. Its boards and the surrounding roof sections can be broken separately.");
            if(panel==null)return null;
            panel.SetIntProperty(Canopy,(int)roof);
            panel.SetIntProperty(Trade,(int)sign);
            panel.GetPart<ShadePart>().Radius=0;
            // Keep dropped equipment and occupants above the structural owners.
            panel.GetPart<RenderPart>().RenderLayer=1;
            return panel;
        }

        internal static Frame Post(bool left,bool right,bool front)
            => left ? (front ? Frame.LeftBase : Frame.LeftPost)
                : right ? (front ? Frame.RightBase : Frame.RightPost) : Frame.None;

        internal static Roof Panel(bool left,bool right,bool peak,bool back,bool front)
            => back ? (left ? Roof.LeftPitch : right ? Roof.RightPitch : peak ? Roof.Gable : Roof.Run)
                : front ? Roof.Eave : Roof.OpenBay;

        // A building recipe chooses real tiles. Other footprints can place the
        // same components individually. The caller owns collision checks and
        // rollback along with any other objects placed in its zone transaction.
        internal static bool Porch(EntityFactory factory,int west,int north,int width,int depth,
            Sign use,Func<Entity,int,int,bool> place)
        {
            if(width<3 || depth<2)return false;
            for(int i=0;i<width;i++)
            {
                int x=west+i;
                if(!place(factory.CreateEntity("StoneWall"),x,north-1))return false;
                for(int j=0;j<depth;j++)
                {
                    bool left=i==0,right=i==width-1,front=j==depth-1;
                    var roof=Panel(left,right,i==width/2,j==0,front);
                    var floor=front?Deck.Sill:Deck.Boards;
                    if(!place(FloorBlock(factory,floor,Post(left,right,front),right && front && use!=Sign.Produce?use:Sign.None),x,north+j)
                       || !place(RoofBlock(factory,roof,roof==Roof.Gable?use:Sign.None),x,north+j))return false;
                }
            }
            return true;
        }
    }
}

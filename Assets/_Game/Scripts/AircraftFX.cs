using UnityEngine;

namespace BayBay
{
    // Shared immutable data. Only the six imported aircraft opt into this layer.
    internal sealed class AircraftFX
    {
        internal readonly Color Core, Edge;
        internal readonly float Pitch, Width, Length, Spin;
        internal readonly Vector3 Bolt;
        internal readonly Vector3[] Outline;
        internal readonly string Motor, Burn, Skid, Boost, Mini, Drift, Fly, Gun, Hit, Break, Q, E, C, Ult;

        AircraftFX(string id, Color core, Color edge, float pitch, float width, float length,
            Vector3 bolt, int points, float inset, float aspect, float spin)
        {
            Core=core; Edge=edge; Pitch=pitch; Width=width; Length=length; Bolt=bolt; Spin=spin;
            Motor=id+"_Motor"; Burn=id+"_Burn"; Skid=id+"_Skid"; Boost=id+"_Boost";
            Mini=id+"_Mini"; Drift=id+"_Drift"; Fly=id+"_Fly"; Gun=id+"_Gun";
            Hit=id+"_Hit"; Break=id+"_Break"; Q=id+"_Q"; E=id+"_E"; C=id+"_C"; Ult=id+"_Ult";
            Outline=new Vector3[points];
            for(int i=0;i<points;i++)
            {
                float angle=2*Mathf.PI*i/points + (points==4 ? Mathf.PI/4 : 0);
                float radius=i%2==0 ? inset : 1;
                Outline[i]=new Vector3(Mathf.Sin(angle)*aspect,Mathf.Cos(angle),0)*radius;
            }
        }

        static readonly AircraftFX phantom=new("PhantomX",new(.62f,.19f,1),new(.2f,.62f,1),1.06f,.74f,1.23f,
            new(.32f,.32f,8),3,1,1.32f,115);
        static readonly AircraftFX seraph=new("Seraph",new(.09f,1,.81f),new(1,.83f,.36f),.94f,.92f,.93f,
            new(.67f,.67f,3),40,1,1,0);
        static readonly AircraftFX inferno=new("Inferno",new(1,.27f,.035f),new(1,.82f,.09f),.86f,1.38f,.88f,
            new(.82f,.82f,7),20,.69f,1.08f,36);
        static readonly AircraftFX kite=new("Kite",PlaneController.Lime,new(.06f,1,.78f),1.22f,.68f,1.51f,
            new(.74f,.17f,6),8,.28f,1.48f,0);
        static readonly AircraftFX anvil=new("Anvil",new(.1f,.71f,1),new(1,.49f,.21f),.72f,1.52f,.79f,
            new(1,.48f,9),4,1,1.56f,0);
        static readonly AircraftFX mirage=new("Mirage",PlaneController.Rose,new(.57f,.24f,1),1.13f,.86f,1.32f,
            new(.26f,.59f,6),12,.47f,1,-140);

        internal static AircraftFX Find(string id)=>id switch
        {
            "PhantomX"=>phantom, "Seraph"=>seraph, "Inferno"=>inferno,
            "Kite"=>kite, "Anvil"=>anvil, "Mirage"=>mirage, _=>null
        };
    }

    public partial class Fx
    {
        // Local-space outlines expand in the plane normal to flight, leaving the reticle clear.
        internal static void Wave(AircraftFX fx, Vector3 pos, Quaternion facing, float radius, float life, bool echo=false)
        {
            var e=Rent(Shape.Wave,pos,echo?fx.Edge:fx.Core,radius,life);
            if(e==null)return;
            e.node.rotation=facing;
            e.spin=echo?-fx.Spin:fx.Spin;
            e.line.positionCount=fx.Outline.Length;
            e.line.SetPositions(fx.Outline);
            e.line.widthMultiplier=(echo?.085f:.14f)*fx.Width;
        }
    }
}

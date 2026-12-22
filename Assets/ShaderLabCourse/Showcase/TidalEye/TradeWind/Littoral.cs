using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Stable roots on basalt, independent floating bell flowers in the tide and a
    // low crown of airborne spray under each actual cascade. All three passes
    // receive the same geometry, including the planar mirror.
    internal sealed class Littoral
    {
        public readonly Mesh Growth;
        readonly Mesh bell, spark, petals, plume;
        static readonly V X=V.right,Y=V.up,Z=V.forward;
        static readonly Vector2[] Marks={
            new Vector2(-54,16),new Vector2(-32,14.5f),new Vector2(-10,18),
            new Vector2(34,15.4f),new Vector2(56,17.8f),new Vector2(100,16.5f)};
        static readonly Vector2[] Floats={
            new Vector2(-58,13),new Vector2(-48,20),new Vector2(-44,18),new Vector2(-28,14),
            new Vector2(-12,20),new Vector2(28,26),new Vector2(31,27),new Vector2(37,28),
            new Vector2(45,24),new Vector2(50,31),new Vector2(53,31),new Vector2(-125,6),
            new Vector2(-103,10),new Vector2(-125,32),new Vector2(-107,48),new Vector2(82,31),
            new Vector2(89,34),new Vector2(102,36),new Vector2(-71,-7),new Vector2(-74,-9),
            new Vector2(-69.5f,-5),new Vector2(-70.6f,-3.2f),new Vector2(-68,-4.3f),
            new Vector2(-57,-9),new Vector2(-54,-10),new Vector2(-52,-9),new Vector2(-53,-12),
            new Vector2(-23,21),new Vector2(-25,19),new Vector2(-26,22)};
        static V Axis(float a)=>new V(Cos(a),0,Sin(a));

        static void Seed(InkMesh m,V p,float radius,string color,float kind)
        {
            for(int i=0;i<4;i++)
            {
                V a=p+Axis(i*PI*.5f)*radius,b=p+Axis((i+1)*PI*.5f)*radius;
                m.Tri(p+Y*radius*1.54f,a,b,color,kind);
                m.Tri(p-Y*radius,a,b,color,kind);
            }
        }
        // The midrib divides the folded leaf into independent colour planes.
        static void Frond(InkMesh m,V p,float az,float length,float height,float width,bool iris)
        {
            V along=Axis(az),side=V.Cross(along,Y);
            V heart=p+along*length*.43f+Y*(height*.66f+width*.42f);
            V ridge=heart+Y*width*.32f;
            V tip=p+along*length+Y*height;
            for(int s=-1;s<=1;s+=2)
            {
                V edge=heart+side*width*s;
                m.Face(p,edge,ridge,iris?"402D83":"123F4B",-6,-6.5f,-6.5f);
                m.Face(ridge,edge,tip,iris?(s<0?"905AD6":"5542AE"):(s<0?"168985":"125969"),-6.5f,-6.5f,-7);
                m.Face(tip,edge,V.Lerp(edge,ridge,.13f),iris?"F6A5E7":"5BDEBB",-7,-6.5f,-6.5f);
            }
        }
        static void Fan(InkMesh m,V root,float radius,float seed)
        {
            using var cluster=m.Group(root);
            for(int i=0;i<9;i++)
            {
                using var leaves=m.Detail(i<5?2:i<7?1:0);
                float a=seed+i*2.39996f, u=i/9f;
                Frond(m,root,a,radius*(.88f-.38f*u),radius*(.12f+.89f*u+.11f*Sin(7*a)),radius*(.15f-.054f*u),false);
            }
            V bend=root+Axis(seed)*.12f*radius+Y*radius*.74f;
            V crown=root+Axis(seed)*.34f*radius+Y*radius*1.2f;
            m.Rod(root,bend,radius*.044f,"125258",5,radius*.03f);
            m.Rod(bend,crown,radius*.031f,"236775",5,radius*.022f);
            for(int j=0;j<7;j++)
            {
                using var petals=m.Detail(j%2==0?2:1);
                float a=seed+2*PI*j/7;
                Frond(m,crown,a,radius*.46f,radius*(.22f+.14f*Sin(a*3)),radius*.13f,true);
            }
            Seed(m,crown+Y*.084f*radius,.13f*radius,"71FCE6",-6);
            using var motes=m.Detail(0);
            for(int j=0;j<4;j++)
            {
                V mote=crown+Axis(j*1.62f+seed)*radius*(.33f+j*.15f)+Y*radius*(.47f+.43f*Abs(Sin(seed+j*6.7f)));
                Seed(m,mote,.027f*radius,j%2==0?"FFE5AC":"7AFFF4",-8);
            }
        }

        public Littoral(Func<Mesh,Mesh> own)
        {
            var m=new InkMesh();
            void Grove(float x,float y,float z,float size,int n)
            {
                for(int i=0;i<n;i++)
                {
                    float a=x*19+z+i*2.39996f;
                    float s=size*(i==0?1:.28f+.48f*Abs(Sin(a*2.41f)));
                    Fan(m,new V(x,y,z)+Axis(a)*size*.56f*Sqrt(i),s,a);
                }
            }
            Grove(37,11.37f,42,5.7f,6); Grove(42,11.4f,39,2.3f,4);
            Grove(53,11.42f,40,4.8f,6); Grove(57,11.44f,44,2.7f,3);
            Grove(88,16.85f,54,4.1f,6); Grove(120,20.9f,53,5.6f,6);
            Grove(22,1.46f,-128,2.9f,4); Grove(5,1.5f,-127,3.4f,5);
            for(int j=0;j<8;j++)
            {
                V basePoint=new V(26+4.6f*j,-.14f,31.4f+2*Sin(j*2.1f));
                float h=1.4f+.9f*Cos(j*.97f);
                m.Gem(basePoint,new V(3.2f,h,2.1f),"344058",7);
                Grove(basePoint.x,.88f*h-.32f,basePoint.z,1.68f+.82f*Sin(j*.8f),3);
            }
            Grove(86,16.76f,50,6.5f,5);
            Grove(114,20.73f,53,5.2f,5);
            Growth=own(m.Bake("Tidal gardens / trumpet lilies",true));
            m=new InkMesh();
            Fan(m,V.zero,.89f,1.04f);Fan(m,new V(.77f,-.24f,.23f),.56f,4);
            petals=own(m.Bake("Drifting lanterns"));
            m=new InkMesh();
            m.Rod(-Y*.53f,Y*.38f,.98f,"142F42",12,.89f);
            m.Rod(Y*.37f,Y*.89f,.9f,"BE462C",12,.61f);
            m.Rod(Y*.87f,Y*1.13f,.63f,"F8D895",12,.42f);
            m.Rod(Y,Y*1.81f,.2f,"214657",8,.16f);
            m.Rod(Y*1.71f,Y*1.81f,.46f,"EF9C45",9);
            m.Rod(Y*1.81f,Y*2.59f,.29f,"FFEBA1",8);
            m.Rod(Y*2.57f,Y*2.92f,.52f,"27616A",9,.09f);
            for(int i=0;i<4;i++)
            {
                V d=Axis(i*PI*.5f);
                m.Rod(d*.31f+Y*1.82f,d*.31f+Y*2.59f,.033f,"18364B",4);
                m.Rod(d*.77f+Y*.56f,d*.29f+Y*1.72f,.038f,"1F2936",4);
            }
            bell=own(m.Bake("Bell buoy"));
            m=new InkMesh();
            Seed(m,V.zero,.56f,"6BFFE2",-6);
            spark=own(m.Bake("Call / answer"));
            m=new InkMesh();
            for(int i=0;i<58;i++)
            {
                float a=i*2.4f,s=.031f+.054f*Abs(Cos(i*17));
                V p=Axis(a)*(.41f+1.21f*Abs(Sin(7.43f*i)))+Y*(.26f+1.42f*Abs(Cos(i*37.2f)));
                m.Tri(p-X*s,p+X*s,p+Y*s*3.4f,"C1F7EE");
                m.Tri(p-Z*s,p+Z*s,p+Y*s*3.4f,"E1F6EE");
            }
            plume=own(m.Bake("Outfall / salt spray"));
        }

        public void Draw(float t,GallerySky sky,V boat,Vector4 wave,Vector4 impact,float speed,Action<Mesh,Matrix4x4> draw)
        {
            float storm=sky.Squall.x;
            float Water(float x,float z)=>SeaSwell.Surface(x,z,t,storm,sky.Breeze,wave,impact);
            for(int i=0;i<Marks.Length+Floats.Length;i++)
            {
                bool mark=i<Marks.Length;
                Vector2 pt=mark?Marks[i]:Floats[i-Marks.Length];
                float x=pt.x,z=pt.y;
                Vector2 fromHull=new Vector2(x-boat.x,z-boat.z);
                float range=fromHull.magnitude;
                float signal=wave.z-Vector2.Distance(pt,new Vector2(wave.x,wave.y));
                float flash=signal>0?wave.w*Exp(-signal*.033f):0;
                float push=(1-SmoothStep(0,1,InverseLerp(2,9,range)))*(.65f+.35f*Clamp01(speed/8));
                if(!mark)
                {
                    Vector2 shift=fromHull.normalized*(push*3.4f)+new Vector2(Sin(t*.62f+i),Cos(t*.51f+i))*.48f;
                    x+=shift.x;z+=shift.y;
                }
                float h=Water(x,z), pitch=Clamp((Water(x+.7f,z)-h)*62,-26,26);
                float roll=Clamp((h-Water(x,z+.7f))*62,-26,26);
                float impulse=flash*Sin(signal*.21f)+push*Sin(t*6+i);
                V p=new V(x,h+.19f*impulse-(mark?0:.2f),z);
                var q=Quaternion.Euler(roll+11*impulse,0,pitch)*Quaternion.Euler(0,i*78+4*Sin(t+i),0);
                draw(mark?bell:petals,Matrix4x4.TRS(p,q,V.one*(mark?1:1.42f+.52f*Sin(i*3.55f)+flash*.31f)));
                if(mark && flash>.012f)
                    draw(spark,Matrix4x4.TRS(p+q*Y*2.22f,q,V.one*(flash*1.53f)));
            }
            for(int i=0;i<SeaSwell.Outfalls.Length;i++)
            {
                var p=SeaSwell.Outfalls[i];
                float spring=1+storm*.36f+.19f*Sin(7*t+i);
                var size=new V(1.05f,spring,1.05f)*(i==4?2.4f:1);
                V basePoint=new V(p.x,Water(p.x,p.y)-.31f,p.y);
                draw(plume,Matrix4x4.TRS(basePoint,Quaternion.Euler(0,t*83+i,0),size));
            }
        }
    }
}

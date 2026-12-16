using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    internal sealed class RescueScene : System.IDisposable
    {
        readonly Mesh ray=DevilRay(),lamp=Lantern(),flare=Signal(),plume=Splash();
        static V Here(Vector2 p,float height=0)=>new V(p.x,height,p.y);
        static Quaternion Heading(Vector2 d)=>Quaternion.Euler(0,-Atan2(d.y,d.x)*Rad2Deg,0);
        public static void Bind(MaterialPropertyBlock dest,Lifeline r)
        {
            dest.SetVector("_Rescue",new Vector4((float)r.Phase,r.Located?1:0,r.Hurt,r.Age));
            if(!r.Active)return;
            dest.SetVector("_Whale",new Vector4(r.Calf.x,r.Calf.y,Lifeline.Refuge.x,Lifeline.Refuge.y));
            dest.SetVector("_Pulse",new Vector4(r.Origin.x,r.Origin.y,r.Radius,r.Repel));
            dest.SetVector("_Eddies",new Vector4(r.EddyA.x,r.EddyA.y,r.EddyB.x,r.EddyB.y));
            dest.SetVector("_Hunter",new Vector4(r.Ray.x,r.Ray.y,r.Flight.x,r.Flight.y));
            dest.SetVector("_Strike",new Vector4(r.Aim.x,r.Aim.y,r.Windup,r.Leap));
        }

        // A pair of scalloped wings, with bioluminescent gill bands and a forked brow.
        // Negative UV tags keep their moving tips identical in direct light, shadow and reflection.
        static Mesh DevilRay()
        {
            var m=new InkMesh();
            const string ink="151137",rim="FF4E5C",ivory="FFEABC";
            V Wing(float u,float v,int side)
            {
                float tip=u*u;
                float span=4.9f-3.15f*u-1.62f*tip;
                float x=.76f-3.9f*tip+span*(1-2*v)+.44f*Sin(PI*v)*Sin(u*10);
                return new V(x,1.25f*Sin(v*PI)*(1-u)-.76f*Sin(PI*u)+tip*.85f,9.3f*u*side);
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<14;i++)
                for(int j=0;j<12;j++)
                {
                    float u=i/14f,v=j/12f;
                    string pigment=j==0 || i==13?rim:j==1 || j==11?ink:
                        j==4 && i>3 && i<11?"F57656":(i+j)%4==0?"352556":"241E4D";
                    m.Quad(Wing(u,v,side),Wing(u+1/14f,v,side),Wing(u+1/14f,v+1/12f,side),Wing(u,v+1/12f,side),pigment,-2);
                    if(j==12-2 && i<10)
                        m.Tri(Wing(u,v,side),Wing(u+.033f,v,side),Wing(u+.03f,v-.188f,side),"A86C9C",-2);
                }
                for(int i=0;i<6;i++)
                {
                    float u=.17f+.088f*i;
                    V a=Wing(u,.23f,side)+V.up*.04f;
                    m.Tri(a,a+new V(-.5f,0,.14f*side),a+new V(-1.32f,.38f,-.16f*side),ivory,-2);
                }
                m.Rod(new V(3.2f,.28f,1.56f*side),new V(5.9f,.54f,2.3f*side),.54f,ink,7,.32f);
                m.Rod(new V(5.9f,.54f,2.3f*side),new V(6.5f,1.25f,1.72f*side),.32f,rim,7,.02f);
                m.Gem(new V(3.91f,.93f,1.16f*side),new V(.46f,.29f,.32f),"FFBB36",8);
            }
            m.Gem(new V(1,.22f,0),new V(4.35f,1.11f,1.94f),ink,12);
            m.Tri(new V(-2,.8f,0),new V(-3.48f,3,0),new V(.5f,1.2f,0),rim,-2);
            for(int i=0;i<15;i++)
            {
                float x=-2-.74f*i;
                float w=.32f*(1-i/15f);
                V p=new V(x,0,0),d=new V(-.75f,.015f,0);
                m.Quad(p-V.forward*w,p+V.forward*w,p+d+V.forward*w,p+d-V.forward*w,i%3==0?rim:ink,-2);
                m.Quad(p,p+V.up*w,p+V.up*w+d,p+d,ink,-2);
            }
            return m.Bake("The squall ray");
        }

        static Mesh Signal()
        {
            var m=new InkMesh();
            for(int i=0;i<4;i++)
            {
                float a=i*PI/2;
                V u=new V(Cos(a),Sin(a),0),v=new V(u.y,-u.x,0);
                m.Quad(u*1.52f,u*.23f+v*.22f,V.zero,u*.23f-v*.22f,"B2FFF6",-1.5f);
                m.Quad(u*1.66f,u*.32f+v*.30f,u*.3f+v*.4f,u*1.66f+v*.06f,"FFCC67",-1.5f);
            }
            return m.Bake("North star");
        }
        static Mesh Lantern()
        {
            var m=new InkMesh();
            V Y(float h)=>new V(0,h,0);
            m.Rod(Y(-3),Y(1.5f),2.21f,"195369",12,1.84f);
            m.Rod(Y(1.5f),Y(1.81f),2,"FFBC42",12);
            m.Rod(Y(1.81f),Y(6.4f),1.34f,"FFF4CF",10,.76f);
            m.Rod(Y(3.3f),Y(4.6f),1.23f,"CB432A",10,1.08f);
            m.Rod(Y(6.2f),Y(6.66f),1.71f,"173552",12);
            m.Rod(Y(6.66f),Y(8.7f),1.13f,"FFCB4B",10);
            for(int i=0;i<8;i++)
            {
                V r=new V(Sin(i*PI/4),0,Cos(i*PI/4));
                m.Rod(Y(6.7f)+r*1.23f,Y(8.7f)+r*1.23f,.086f,"173552",5);
                m.Quad(Y(6.85f)+r*1.18f,Y(8.58f)+r*1.18f,Y(8.58f)+r*1.18f+V.Cross(r,V.up)*.45f,
                    Y(6.85f)+r*1.18f+V.Cross(r,V.up)*.45f,"FFF077",-1.5f);
            }
            m.Rod(Y(8.65f),Y(10.5f),1.78f,"E54B33",10,.21f);
            m.Rod(Y(10),Y(11.5f),.13f,"FFCC45");
            return m.Bake("Haven / signal buoy");
        }
        static Mesh Splash()
        {
            var m=new InkMesh();
            for(int i=0;i<40;i++)
            {
                float a=i*PI/20;
                V r=new V(Cos(a),0,Sin(a)),s=V.Cross(V.up,r);
                V tip=r*1.53f+V.up*(1+.55f*Sin(a*11));
                m.Tri(r-.14f*s,r+.14f*s,tip,i%3==0?"5AD7D8":"F8FFF0");
                m.Gem(tip+V.up*.2f,V.one*.061f,"FFF6E3",4);
            }
            return m.Bake("Manta / spray");
        }

        public void Draw(Voyage v,float t,MarineLife animals,System.Action<Mesh,Matrix4x4> draw)
        {
            var r=v.Rescue;
            var wind=new Vector4(v.Wind.x,v.Wind.y,v.Weather.Gust,v.Weather.Bolt);
            float Water(Vector2 p)=>SeaSwell.Surface(p.x,p.y,t,v.Weather.Storm,wind,r.Wave,v.Contact)+
                (r.Phase==RescueStep.Home?SeaSwell.EddyHeight(p.x,p.y,r.EddyA,r.EddyB)*(1-.85f*r.EddyEase):0);
            void Star(V pos,float k)
            {
                var face=Quaternion.LookRotation(Here(v.Forward),V.up);
                draw(flare,Matrix4x4.TRS(pos,face*Quaternion.Euler(0,0,t*27),V.one*k));
                draw(flare,Matrix4x4.TRS(pos,face*Quaternion.Euler(0,90,-t*31),V.one*k*.79f));
            }
            if(r.Phase!=RescueStep.Listen)
            {
                if(r.Resident)
                {
                    // Mark the rim, leaving the whole approach to the refuge navigable.
                    for(int i=0;i<3;i++)
                    {
                        float a=PI*.5f*i-PI*.5f;
                        Vector2 centre=Lifeline.Refuge+new Vector2(Cos(a),Sin(a))*Lifeline.Range;
                        float size=.295f+.04f*Sin(i*3.71f);
                        float y=Water(centre);
                        float gap=Vector2.Distance(v.Position,centre);
                        if(gap<5)continue;
                        var buoyPoint=Here(centre,y-.06f);
                        draw(lamp,Matrix4x4.TRS(buoyPoint,Quaternion.Euler(0,0,5*Cos(t+i)),V.one*size));
                        Star(buoyPoint+V.up*size*11.84f,.47f);
                    }
                }
                else
                {
                    draw(lamp,Matrix4x4.Translate(Here(Lifeline.Refuge)));
                    Star(Here(Lifeline.Refuge,13.76f),1.45f);
                }
            }
            if(r.Located)
            {
                float jump=r.Won?Sin(PI*Clamp01((r.Age-.23f)/3.5f)):0;
                V whale=Here(r.Calf,Water(r.Calf)-.05f+.42f*Sin(t*2.7f)+jump*9);
                float roll=jump*84;
                float pitch=9*Cos(t*2.7f)+jump*(2-r.Age)*46;
                animals.Swim(true,whale,Heading(r.Nose)*Quaternion.Euler(roll,0,pitch),3.15f,17*Sin(t*4),draw);
                if(!r.Won && r.Phase==RescueStep.Listen)Star(whale+V.up*(4.55f+.41f*Sin(t*2.4f)),.72f);
                if(jump>.01f)
                {
                    for(int i=0;i<11;i++)
                    {
                        float a=i*PI*.19f+t*.64f;
                        Star(whale+new V(Cos(a)*8,Sin(a)*5,Sin(a)*7),.23f*jump);
                    }
                }
            }
            if(r.Resident)
            {
                if(r.Won)
                {
                    float a=r.Age*.36f+.46f;
                    Vector2 p=Lifeline.Refuge+new Vector2(16*Cos(a),13*Sin(a));
                    float jump=Sin(PI*Clamp01((r.Age-2.12f)/3.6f));
                    animals.Swim(true,Here(p,Water(p)-.72f+jump*7),Heading(new Vector2(-Sin(a),Cos(a)))*
                        Quaternion.Euler(-22*jump,0,36*jump*(3.9f-r.Age)),4.9f,12*Sin(t*3.6f),draw);
                }
                return;
            }
            if(!r.Fighting)return;
            float arc=Sin(PI*r.Leap);
            float rise=arc*8.5f+Sin(PI*r.Repel/1.6f)*5.8f;
            V manta=Here(r.Ray,Water(r.Ray)+.29f+.53f*Sin(t*3)+rise);
            var pose=Heading(r.Flight)*Quaternion.Euler(14*Sin(t*2.12f),0,arc*(.5f-r.Leap)*120);
            draw(ray,Matrix4x4.TRS(manta,pose,V.one));
            if(arc>0)draw(plume,Matrix4x4.TRS(Here(r.Aim,-.62f),Quaternion.identity,
                new V(3+6*r.Leap,arc*4.6f,3+6*r.Leap)));
        }

        public void Dispose()
        {
            foreach(var mesh in new[]{ray,lamp,flare,plume})
                if(Application.isPlaying) Object.Destroy(mesh);else Object.DestroyImmediate(mesh);
        }
    }
}

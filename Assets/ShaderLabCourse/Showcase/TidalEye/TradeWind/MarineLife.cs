using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // The animals swim along world-space runs. Pick a new course only while the
    // entire pod is submerged, even if the helmsman turns the ship around.
    internal sealed class MarineLife : System.IDisposable
    {
        const string Ink="10203D", Back="193B60", Pearl="FFF9DA", Surf="BCFFF3";
        const float Hinge=-.82f;
        readonly Mesh dolphin, fluke, humpback, whaleTail, splash, plume;
        Run pod, whale;

        public MarineLife()
        {
            dolphin=Body(false); fluke=Tail(false);
            humpback=Body(true); whaleTail=Tail(true);
            splash=Foam(false); plume=Foam(true);
        }

        // X forward. Body stations are (x, elevation, depth radius, beam radius).
        // A low, wide rostrum and long curved pectorals distinguish the humpback.
        static Mesh Body(bool large)
        {
            var m=new InkMesh();
            var profile=large ? new Vector4[]{
                new Vector4(Hinge-.06f, .025f,.152f,.122f),
                new Vector4(-.52f,.01f,.25f,.216f),
                new Vector4(-.18f,0,.335f,.299f),
                new Vector4( .31f,0,.388f,.351f),
                new Vector4( .75f,0,.344f,.374f),
                new Vector4(1.09f,0,.28f,.35f),
                new Vector4(1.43f,.018f,.173f,.257f),
                new Vector4(1.60f,.052f,.10f,.153f),
                new Vector4(1.67f,.065f,0,0)
            } : new Vector4[]{
                new Vector4(Hinge-.05f,0,.137f,.091f),
                new Vector4(-.48f,0,.185f,.145f),
                new Vector4(-.12f,.012f,.246f,.216f),
                new Vector4( .31f,0,.292f,.25f),
                new Vector4( .79f,0,.269f,.227f),
                new Vector4(1.03f,0,.201f,.176f),
                new Vector4(1.17f,-.051f,.088f,.119f),
                new Vector4(1.48f,-.056f,.060f,.078f),
                new Vector4(1.56f,-.056f,0,0)
            };
            V Point(int i, int j)
            {
                var s=profile[i]; float a=j*PI/8;
                return new V(s.x,s.y+Cos(a)*s.z,Sin(a)*s.w);
            }
            for(int i=0;i<profile.Length-1;i++)
            for(int j=0;j<16;j++)
            {
                int band=Min(j,15-j);
                string color=large ? (band<3 ? Ink : band<5 ? "294561" : "DAEBE3")
                                   : (band<2 ? Back : band<4 ? "488CB1" : band==4 && i<5 ? "80D6D8" : Pearl);
                var a=Point(i,j); var b=Point(i,j+1);
                var c=Point(i+1,j+1); var d=Point(i+1,j);
                m.Tri(a,b,c,color);
                if(i<profile.Length-2) m.Tri(a,c,d,color);
                // Pleated throat and the dark rictus line.
                if(large && i>=3 && band>=5)
                    m.Rod((a+b)*.5f,(c+d)*.5f,.008f,"658298",4);
                if(i>=(large?4:5) && j==4)
                    for(int side=-1;side<=1;side+=2)
                        m.Rod(new V(a.x,a.y,side*a.z),new V(d.x,d.y,side*d.z),.012f,Ink,4,.007f);
            }
            for(int s=-1;s<=1;s+=2)
            {
                V eye=large ? new V(.767f,-.026f,s*.373f) : new V(.969f,.032f,s*.19f);
                m.Gem(eye,V.one*.038f,Ink,6);
                m.Gem(eye+new V(.009f,.011f,s*.03f),V.one*.011f,Pearl,5);
                // A curved sickle fin with a narrow trailing edge.
                V baseA=large ? new V(-.38f,.22f,0) : new V(.14f,.26f,0);
                V baseB=large ? new V(-.79f,.136f,0) : new V(-.46f,.158f,0);
                V crest=large ? new V(-.67f,.39f,0) : new V(-.46f,.679f,0);
                V knuckle=large ? new V(-.55f,.36f,s*.028f) : new V(-.118f,.52f,s*.036f);
                V hollow=large ? new V(-.65f,.268f,s*.014f) : new V(-.292f,.416f,s*.024f);
                m.Tri(baseA,knuckle,hollow,Back); m.Tri(hollow,baseB,baseA,Back);
                m.Tri(hollow,knuckle,crest,Ink);
                m.Tri(baseA,knuckle,new V(knuckle.x,knuckle.y,0),Back);
                m.Tri(crest,knuckle,new V(knuckle.x,knuckle.y,0),Back);
                var p=large?new V(.56f,-.115f,s*.295f):new V(.58f,-.085f,s*.187f);
                var q=large?new V(.19f,-.103f,s*.295f):new V(.26f,-.085f,s*.202f);
                var elbow=large?new V(.19f,-.275f,s*.824f):new V(.26f,-.19f,s*.518f);
                var edge=large?new V(-.086f,-.24f,s*.742f):new V(.064f,-.173f,s*.426f);
                var tip=large?new V(-.437f,-.386f,s*1.21f):new V(-.086f,-.252f,s*.659f);
                m.Quad(p,q,edge,elbow,large?"C1D5DC":Back);
                m.Tri(edge,elbow,tip,large?Pearl:Ink);
                if(!large)continue;
                for(int j=0;j<6;j++)
                {
                    var pimple=V.Lerp(p,elbow,j/6f);
                    m.Gem(pimple,V.one*.031f,Pearl,5);
                    int station=j/2+4;
                    m.Gem(V.Lerp(Point(station,s*2),Point(station+1,s*2),j%2*.5f),
                        V.one*(.017f+.007f*(j%2)),"93A9B0",5);
                }
            }
            return m.Bake(large?"Humpback":"White-sided dolphin");
        }

        static Mesh Tail(bool large)
        {
            var m=new InkMesh();
            m.Rod(new V(Hinge+.06f,0,0),new V(-1.375f,0,0),large?.149f:.116f,Back,9,.045f);
            for(int s=-1;s<=1;s+=2)
            {
                float span=s*(large?.71f:.496f);
                V a=new V(-1.194f,0,0), b=new V(-1.346f,.045f,span*.64f);
                V c=new V(-1.612f,.105f,span), d=new V(-1.529f,.026f,span*.39f);
                V e=new V(-1.648f,.007f,span*.153f), f=new V(-1.48f,0,0);
                m.Quad(a,b,d,f,Back); m.Tri(b,c,d,Ink); m.Tri(d,e,f,Ink);
                m.Tri(a,b,new V(a.x,-.037f,0),Pearl);
            }
            return m.Bake("Horizontal flukes");
        }

        static Mesh Foam(bool jet)
        {
            var m=new InkMesh();
            var rng=new System.Random(jet?417:267);
            float R()=>(float)rng.NextDouble();
            for(int i=0;i<26;i++)
            {
                float theta=i*2*PI/26;
                V u=new V(Sin(theta),0,Cos(theta)),v=V.Cross(V.up,u);
                float h=jet ? .53f+R()*.47f : .19f+R()*.66f;
                V a=jet ? -V.up*.035f : u*.28f-V.up*.25f;
                V b=jet ? u*.075f+V.up*h*.64f : u*.63f+V.up*h*.39f;
                V c=u*(jet?.22f:.91f)+V.up*h;
                float r=jet?.026f:.123f;
                m.Quad(a-r*v,a+r*v,b+r*v,b-r*v,Surf);
                m.Tri(b-r*v,b+r*v,c,i%3==0?Surf:Pearl);
                m.Gem(c+(jet?.053f:.14f)*u+V.up*R()*.18f,
                    new V(r*.5f,r*1.14f,r*.5f),Pearl,4);
            }
            return m.Bake(jet?"Humpback blow":"Breaking surface");
        }

        struct Run
        {
            public int serial;
            public V origin, course, lateral;
            public Quaternion rotation;
        }

        static bool OpenWater(V p)
        {
            if(p.x>-101 && p.x<142 && p.z>12 && p.z<99) return false;
            return (p-new V(-151,0,-42)).sqrMagnitude>32*32 && (p-new V(12,0,-142)).sqrMagnitude>32*32 &&
                   (p-new V(156,0,-97)).sqrMagnitude>32*32 && (p-new V(210,0,73)).sqrMagnitude>32*32;
        }

        static Run SelectRun(int serial,V ship,V forward,bool large)
        {
            ship.y=forward.y=0;
            forward.Normalize();
            for(int k=0;k<12;k++)
            {
                V front=Quaternion.Euler(0,30*((k+1)/2)*(k%2==0?1:-1),0)*forward;
                V side=V.Cross(V.up,front)*(serial%2==0?-1:1);
                V course=large ? -side : front;
                V origin=ship+(large ? 43*front+35*side : -3*front+6*side);
                bool clear=true;
                for(int j=0;j<=10;j++)
                    if(!OpenWater(origin+course*j*(large?3:5))) { clear=false; break; }
                if(clear) return new Run{serial=serial,origin=origin,course=course,lateral=side,
                    rotation=Quaternion.Euler(0,-Atan2(course.z,course.x)*Rad2Deg,0)};
            }
            return new Run{serial=serial};
        }

        void BreakSurface(V center,float age,float radius,System.Action<Mesh,Matrix4x4> draw)
        {
            if(age<=0 || age>=1)return;
            float spread=radius*(.36f+.82f*age);
            float height=radius*Sin(PI*age)*(1-age*.59f);
            center.y=-.32f*radius*age*age;
            draw(splash,Matrix4x4.TRS(center,Quaternion.identity,new V(spread,height,spread)));
        }

        public void Swim(bool large,V p,Quaternion q,float size,float beat,System.Action<Mesh,Matrix4x4> draw)
        {
            var body=Matrix4x4.TRS(p,q,V.one*size);
            draw(large?humpback:dolphin,body);
            var tail=Quaternion.Euler(0,0,beat);
            V pivot=V.right*Hinge;
            draw(large?whaleTail:fluke,body*Matrix4x4.TRS(pivot-tail*pivot,tail,V.one));
        }

        public void Draw(float time,V ship,V forward,System.Action<Mesh,Matrix4x4> draw)
        {
            int cycle=1+FloorToInt(time/12.5f);
            if(cycle!=pod.serial) pod=SelectRun(cycle,ship,forward,false);
            float t=Repeat(time,12.5f);
            // Three staggered pairs of ballistic leaps, including the submerged
            // recovery stroke. Foam is anchored where the body pierced the sea.
            if(t<7 && pod.course!=V.zero)
            for(int i=0;i<3;i++)
            {
                float age=t-i*.39f, size=i==2?.78f:1.03f;
                if(age<0)continue;
                float u=Repeat(age,2.61f)-1.06f;
                V p=pod.origin+pod.course*(8.1f*age)+pod.lateral*(i*2.73f);
                float clear=SmoothStep(0,1,InverseLerp(4,8,V.Distance(p,ship)));
                p.y=1.78f*size-4.905f*u*u-4*(1-clear);
                if(age<5.22f && p.y>-1.8f)
                {
                    var q=pod.rotation*Quaternion.Euler(12*Sin(3*age),0,Atan2(-9.81f*u,8.1f)*Rad2Deg);
                    Swim(false,p,q,size,20*Sin(6.8f*age),draw);
                }
                if(clear<.8f)continue;
                for(int j=0;j<4;j++)
                {
                    float since=age-(j/2)*2.61f-(j%2==0?.40f:1.61f);
                    BreakSurface(p-pod.course*(8.1f*since),since/.72f,size*(j%2==0?.91f:1.28f),draw);
                }
            }

            if(time<3) { whale=default; return; }
            cycle=1+FloorToInt((time-3)/27);
            if(cycle!=whale.serial) whale=SelectRun(cycle,ship,forward,true);
            t=Repeat(time-3,27);
            if(t>8 || whale.course==V.zero)return;
            V pos=whale.origin+whale.course*(3.65f*t);
            float distance=V.Distance(ship,pos);
            float dive=12*SmoothStep(1,0,InverseLerp(7,15,distance));
            // The blow comes first. The whale sounds, reverses pitch and comes
            // down almost on its side, displacing a larger fan of whitewater.
            float y=-1.22f-5*Pow(Abs(t-1.45f)/1.65f,4);
            float jump=t-5.03f;
            pos.y=Max(y,3.72f-4.905f*jump*jump)-dive;
            float turn=SmoothStep(0,1,InverseLerp(2.7f,3.74f,t));
            float pitch=Lerp(-11*(t-1.45f),Clamp(36-42*jump,-31,71),turn);
            float bank=101*SmoothStep(0,1,InverseLerp(4.08f,6.16f,t));
            if(pos.y>-8) Swim(true,pos,whale.rotation*Quaternion.Euler(bank,0,pitch),4.45f,16*Sin(t*3),draw);
            if(dive>.05f)return;
            float breath=InverseLerp(.98f,2.19f,t);
            if(breath>0 && breath<1)
            {
                V vent=pos+whale.course*3.02f+V.up*(1.37f+.594f*(1.45f-t));
                float width=2+7*breath;
                draw(plume,Matrix4x4.TRS(vent,whale.rotation,new V(width,5.4f*Sin(PI*breath),width)));
            }
            BreakSurface(whale.origin+whale.course*14.6f,(t-3.75f)/1.52f,3.7f,draw);
            BreakSurface(whale.origin+whale.course*21.9f,(t-5.66f)/1.94f,7.4f,draw);
        }

        public void Dispose()
        {
            foreach(var mesh in new[]{dolphin,fluke,humpback,whaleTail,splash,plume})
            {
                if(!mesh) continue;
                if(Application.isPlaying) Object.Destroy(mesh); else Object.DestroyImmediate(mesh);
            }
        }
    }
}

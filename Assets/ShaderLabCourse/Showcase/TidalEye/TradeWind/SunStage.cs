using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // A frame is assembled once. The sun and colour passes replay identical poses.
    internal sealed class SunStage : IDisposable
    {
        readonly List<Mesh> assets=new List<Mesh>();
        public readonly List<(Mesh shape,Matrix4x4 pose)> items=new List<(Mesh,Matrix4x4)>(164);
        readonly Action<Mesh,Matrix4x4> add;
        readonly SunMeadow grass;
        readonly SunCanyon walls;
        readonly SunRider rider;
        readonly SunFalcon falcon;
        readonly SunBloom blooms;
        readonly SunSwifts swifts;
        public readonly Mesh spores,quills;
        public Vector4[] Tips=>rider.Tips;
        public Vector4[] Soles=>rider.Soles;
        public V BoardCenter=>rider.BoardCenter;
        readonly Mesh plume,thermal,basalt,wheel,lip,goal;
        Mesh Own(Mesh m){assets.Add(m);return m;}
        public void Dispose()
        {
            foreach(var m in assets)
            {
                if(!m)continue;
                if(Application.isPlaying)UnityEngine.Object.Destroy(m);
                else UnityEngine.Object.DestroyImmediate(m);
            }
            assets.Clear();items.Clear();
        }
        public SunStage()
        {
            add=(m,pose)=>items.Add((m,pose));
            grass=new SunMeadow(Own);walls=new SunCanyon(Own);rider=new SunRider(Own);
            falcon=new SunFalcon(Own);
            blooms=new SunBloom(Own);
            swifts=new SunSwifts(Own);
            quills=Own(SunOrchard.Quills());
            var b=new InkMesh();
            spores=Own(SunOrchard.Spores());
            plume=Own(SunOrchard.Quill());
            for(int s=0;s<3;s++)
            {
                V Edge(float u,float w)
                {
                    float a=u*5.2f+s*PI*2/3;
                    float radius=3.45f+.34f*Sin(5*u)+w;
                    return new V(radius*Cos(a),.16f+u*6.1f+w*.3f,radius*Sin(a));
                }
                for(int i=0;i<29;i++)
                {
                    float u=i/29f,v=(i+1)/29f,w=.35f*Sin(u*PI);
                    b.Quad(Edge(u,0),Edge(v,0),Edge(v,w),Edge(u,w),i%5==0?"8FFFE5":"2CE7E6",1);
                    b.Quad(Edge(u,-.7f),Edge(v,-.7f),Edge(v,-.7f+w*.23f),Edge(u,-.7f+w*.23f),"F3FFE6",1);
                }
                V l=V.up*(1.3f+s*1.06f);
                foreach(int sign in new[]{1,-1})
                    b.Quad(l,l+V.right*sign*1.72f-V.up*.86f,l+V.right*sign*.46f-V.up*.66f,l-V.up*.49f,"73FFDE",1);
            }
            thermal=Own(b.Bake("V / thermal"));
            basalt=Own(SunOrchard.Thorn());
            wheel=Own(SunOrchard.Seed());
            b=new InkMesh();
            foreach(int s in new[]{-1,1})
            {
                V p=V.right*s*13;
                b.Rod(p-V.up,p+V.up*5,.21f,"432838");
                b.Rod(p+V.up*4.7f,p+V.up*6.3f,.42f,"E89A27",5,0);
                for(int j=0;j<3;j++)
                {
                    V a=p+V.up*(4.61f-j*.87f);
                    b.Tri(a,a-V.up*.76f,a-V.right*s*1.45f-V.up*.38f,"FF642B",1);
                }
                for(int k=0;k<=5;k++)
                {
                    V m=new V((k*2+1)*s,.15f+.024f*k*k,-.66f);
                    b.Quad(m-V.right*.88f,m+V.right*.88f,m+V.right*.6f+V.forward*.58f,m-V.right*.55f+V.forward*.58f,"FF9521",1);
                }
            }
            lip=Own(b.Bake("V / leap"));
            b=new InkMesh();
            for(int i=0;i<52;i++)
            {
                float a=(i+.5f)*PI/52;
                V u=new V(Cos(a),Sin(a),0),v=new V(-u.y,u.x,0);
                b.Quad(u*15-v*.49f,u*15+v*.49f,u*16+v*.51f,u*16-v*.51f,"FFDC81",1);
                b.Tri(u*16-v*.45f,u*16+v*.45f,u*(i%4==0?21:17.8f),"F59C34");
                b.Rod(u*14-v*.5f,u*14+v*.5f,.14f,"933544");
            }
            goal=Own(b.Bake("V / daybreak arch"));
        }
        public int RiderStart { get; private set; }
        public int RockEnd { get; private set; }
        public void Arrange(SunRun r)
        {
            items.Clear();
            float t=r.Time,z=r.Z;
            walls.Draw(t,z,add,r.OnFoot);RockEnd=items.Count;grass.Draw(t,r,add);
            blooms.Draw(r,add);
            swifts.Draw(r,add);
            if(r.Flight>0)
            {
                float here=z+18,bank=Cos((here-764)*.041f);
                float x=SunRun.Center(here)+SunRun.FalconLane(here);
                float tangent=(SunRun.Center(here+2)-SunRun.Center(here-2))*.25f+.279f*bank;
                float h=5.3f+20*(1-r.Flight)+.69f*Sin(2.74f*t);
                falcon.Draw(t,new V(x,SunRun.Ground(x,here)+h,here),Atan(tangent)*Rad2Deg,-22*bank,add);
            }
            void Place(Mesh m,V p,Q a)=>add(m,Matrix4x4.TRS(p,a,V.one));
            foreach(int j in SunRun.Lips) if(j>z-7 && j<z+154)
            {
                float x=SunRun.Center(j);
                Place(lip,new V(x,SunRun.Ground(x,j)+.18f,j),Q.identity);
            }
            if(z>SunRun.Finish-350)Place(goal,new V(SunRun.Center(SunRun.Finish),SunRun.Ground(r.X,SunRun.Finish),SunRun.Finish+5),Q.identity);
            for(int i=0;i<SunRun.Route.Length;i++)
            {
                var m=SunRun.Route[i];
                if(m.Z<z-(r.OnFoot?74:10))continue;
                if(m.Z>z+150)break;
                V p=m.Point(t);
                // Skimming past an obstacle must not erase it. Only an actual
                // collision folds the thorn, and pickups bank towards the gauntlet.
                float age=t-r.HitAt[i];
                if(r.HitAt[i]>0)
                {
                    float u=SmoothStep(0,1,age/.22f);
                    if(m.Type==SunRun.Kind.Plume)
                    {
                        if(u<1)
                        {
                            V hand=new V(r.X+.49f,r.Y+1.74f,z-.44f);
                            V arc=V.Lerp(p,hand,u)+V.up*(.55f*Sin(u*PI));
                            add(plume,Matrix4x4.TRS(arc,Q.Euler(0,u*207,62*u),V.one*(1-u)*1.28f));
                        }
                        continue;
                    }
                    if(m.Type==SunRun.Kind.Lift)
                    {
                        if(u<1)add(thermal,Matrix4x4.TRS(p+V.up*(u*4),Q.Euler(0,-t*127-u*70,0),new V(1-u,1+u,1-u)));
                        continue;
                    }
                    float side=Sign(p.x-r.X);
                    if(m.Type==SunRun.Kind.Rock)
                        add(basalt,Matrix4x4.TRS(p,Q.Euler(29*u,0,-42*side*u),new V(1,.99f-.76f*u,1)));
                    else Place(wheel,p+V.up*(2.15f+3*u)+V.right*(side*4*u),Q.Euler(0,0,t*178+180*u));
                    continue;
                }
                switch(m.Type)
                {
                    case SunRun.Kind.Rock:Place(basalt,p,Q.identity);break;
                    case SunRun.Kind.Tooth:Place(wheel,p+2.15f*V.up,Q.Euler(0,0,-m.Offset(t)*27));break;
                    case SunRun.Kind.Lift:Place(thermal,p,Q.Euler(0,-t*127,0));break;
                    default:
                        add(plume,Matrix4x4.TRS(p+.21f*V.up*Sin(m.Z+t*3),Q.Euler(0,27*Sin(3*t+m.Z),11*Cos(t*3)),V.one*1.28f));
                        break;
                }
            }
            RiderStart=items.Count;
            float slope=(SunRun.Center(z+1)-SunRun.Center(z-1))*.5f;
            float dy=SunRun.Ground(r.X+slope,z+1)-SunRun.Ground(r.X-slope,z-1);
            float pitch=r.Air?Clamp(r.Vy*1.03f,-19,22):Atan(.5f*dy)*Rad2Deg+1.9f;
            var foot=new V(r.X,r.Y+.28f+.037f*Sin(t*4)-.105f*r.Thump,z);
            rider.Draw(t,foot,Atan(slope+.54f*r.Lean)*Rad2Deg,r.Lean,pitch,r.Wing,r.Boost,
                r.Air?Clamp01(r.Alt*.44f):0,add,r.Roll,r);
        }
    }
}

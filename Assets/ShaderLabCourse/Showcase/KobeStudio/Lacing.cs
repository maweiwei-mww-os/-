using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace KobeStudio
{
    // Units are shoe lengths. The stations below are measured from both
    // lateral and overhead views. Each sample stores X and half the span
    // across the throat, instead of assuming the last is a constant width.
    internal static class Lacing
    {
        const int Braid=20, FrontMesh=21, Gel=22, Binding=23, Rim=24, Hole=25;
        const int Facet=26, Edge=27, Stitch=28, Lining=29;
        const float Tau=PI*2f;
        static readonly Vector2[] Philly={
            new Vector2(.268f,.099f),new Vector2(.337f,.103f),new Vector2(.412f,.103f),
            new Vector2(.476f,.101f),new Vector2(.53f,.101f),new Vector2(.578f,.103f),
            new Vector2(.637f,.113f)};
        static readonly Vector2[] Fever={
            new Vector2(.275f,.086f),new Vector2(.329f,.089f),new Vector2(.385f,.090f),
            new Vector2(.44f,.093f),new Vector2(.495f,.093f),new Vector2(.555f,.096f),
            new Vector2(.613f,.101f)};
        static readonly Vector2[] Reverse={
            new Vector2(.268f,.094f),new Vector2(.348f,.100f),new Vector2(.432f,.103f),
            new Vector2(.511f,.103f),new Vector2(.581f,.105f),new Vector2(.659f,.110f)};

        static float Ease(float a,float b,float x)
        {
            float t=InverseLerp(a,b,x);
            return t*t*(3-2*t);
        }
        static Vector2[] Rows(Shoe s) => s.Model==4?Philly:s.Model==5?Fever:Reverse;
        static float Tip(Shoe s) => s.Model==4?.654f:s.Model==5?.676f:.68f;
        static float Neck(Shoe s) => s.Model==5?.25f:.234f;
        static float Cap(Shoe s) => s.Model==4?.482f:s.Model==5?.477f:.502f;
        static float HalfWidth(Shoe s,float x)
        {
            float front=s.Model==4?.0775f:s.Model==5?.065f:.079f;
            float rear=s.Model==4?.113f:s.Model==5?.079f:.094f;
            float opening=Ease(.30f,.55f,x);
            return Lerp(front+.004f*opening,rear,Ease(.548f,Tip(s),x));
        }

        // Convert a measured position across the upper to its section parameter.
        // Keep this monotone even at the pinched waist of the fifth model.
        static float Across(Shoe s,float x,float z)
        {
            if(Abs(z)<.00001f)return 0;
            float f=Asin(Min(.82f,Abs(z)/Max(.05f,s.Width(x)*.914f)))*2f/PI;
            float measured=Abs(s.Upper(x,Sign(z)*f).z-s.Center(x));
            float delta=(Abs(z)-measured)/Max(.055f,s.Width(x)*1.41f*Cos(f*PI*.5f));
            return Sign(z)*Clamp(f+delta,0,.56f);
        }
        static V Bed(Shoe s,float x,float z) => s.Upper(x,Across(s,x,z));
        static V Normal(Shoe s,float x,float z)
        {
            float f=Across(s,x,z);
            V a=s.Upper(x+.00075f,f)-s.Upper(x-.00075f,f);
            V b=s.Upper(x,f+.0015f)-s.Upper(x,f-.0015f);
            return V.Cross(b.normalized,a.normalized).normalized;
        }

        public static void Build(Shoe s)
        {
            bool iv=s.Model==4,v=s.Model==5;
            Vector2[] rows=Rows(s);
            int lace=iv?0xFFF6F2:v?0xFF273A:0x93F538;
            int cap=iv?0x4584CD:v?0xFF152E:0xDA0B21;
            int trim=iv?0xBD1531:v?0xFFBC30:0xC81224;
            Tongue(s,cap,trim);
            Crest(s,iv?0xF4F7FF:v?0x071428:0x8FFF30);
            BoundEdge(s);
            for(int side=-1;side<=1;side+=2)
            {
                CollarWing(s,side,rows[rows.Length-1].x);
                for(int i=0;i<rows.Length;i++)
                {
                    Vector2 end=rows[i];
                    Eyelet(s,end.x,side*end.y,i==rows.Length-1);
                    if(i>0)Span(s,rows[i-1],end,side,lace,false,i==rows.Length-1);
                }
            }
            Span(s,rows[0],rows[0],1,lace,true,false);
        }

        static int Piping(Shoe s,float x)
        {
            if(s.Model==4)return x<.37f?0x2057AF:x<.6f?0x152D6C:0x173D88;
            return s.Model==5?0x0B1933:0xF92730;
        }

        // The last hole sits on a turned-up wing of the quarter. Roll its
        // lip over the side of the tongue, returning it to the collar seam.
        static void CollarWing(Shoe s,int side,float last)
        {
            float start=last-.044f;
            float X(float u)=>Lerp(start,.741f,u);
            V Lip(float u)
            {
                float x=X(u);
                V toe=s.Upper(x,side*.414f);
                float rise=Ease(start,last+.006f,x);
                float angle=Clamp01((.807f-x)/.144f);
                V collar=s.Upper(x,side*.593f*Sqrt(1-angle*angle));
                V peak=new V(x,s.Crown(x)+.006f,s.Center(x)+side*.56f*s.Width(x));
                V edge=V.Lerp(toe-V.up*.006f,peak,rise);
                return V.Lerp(edge,collar,Ease(.675f,.741f,x));
            }
            V Facing(float u,float v)
            {
                float x=X(u);
                V lower=s.Upper(x,.523f*side)-V.up*.002f;
                V mid=s.Upper(x,.47f*side);
                V upper=Lip(u);
                mid=V.Lerp(mid,(lower+upper)*.5f,Ease(.689f,.738f,x));
                return V.Lerp(V.Lerp(lower,mid,v),V.Lerp(mid,upper,v),v);
            }
            int trim=s.Model==4?0xBC1335:s.Model==5?0x14182A:0xCC1423;
            s.Grid(52,12,1,0xFFFFFF,Facing);
            s.Grid(52,8,Lining,Shade(trim,.72f),(u,v)=>Lip(u)-v*(.023f*V.up+.009f*side*V.forward));
            s.Tube(60,14,Binding,trim,s.Model==5?.0067f:.0061f,Lip);
        }

        // Rolled trim and saddle stitch around the U-shaped tongue cutout.
        static void BoundEdge(Shoe s)
        {
            var rows=Rows(s);
            float end=rows[rows.Length-1].x-.027f,start=Neck(s);
            float half=HalfWidth(s,start)+.001f;
            float nose=.029f;
            V Path(float t,float offset)
            {
                float x,z;
                if(t<.39f || t>.61f)
                {
                    float lerp=t<.39f?1-t/.39f:(t-.61f)/.39f;
                    x=Lerp(start+nose,end,lerp);
                    // The tongue fans over the facing near the collar. Keep
                    // the stitch channel inside the holes on the narrow waist.
                    float rail=Min(HalfWidth(s,x)+.001f,s.Width(x)*.534f);
                    z=Sign(t-.5f)*(rail+offset);
                }
                else
                {
                    float angle=(t-.5f)*PI/.22f;
                    x=start+nose-(nose+offset)*Cos(angle);
                    z=(half+offset)*Sin(angle);
                }
                float rim=s.Model==6?.0035f:.0029f;
                V n=Normal(s,x,z);
                return Bed(s,x,z)+n*rim;
            }
            int edge=s.Model==4?0x224B93:s.Model==5?0x0A1429:0xFF2933;
            float r=s.Model==6?.0048f:.0037f;
            s.Tube(196,10,Edge,edge,r,t=>Path(t,0));
            int thread=s.Model==4?0x295591:s.Model==5?0x192B44:0xFC5147;
            s.Tube(194,7,Stitch,thread,.00084f,t=>Path(t,.0058f));
            if(s.Model!=6)
                s.Tube(68,7,Stitch,thread,.00083f,t=>Path(.347f+.306f*t,.0115f));
        }

        static void Eyelet(Shoe s,float x,float z,bool finalRow)
        {
            V c=Bed(s,x,z),n=Normal(s,x,z);
            V axis=(Bed(s,x+.0008f,z)-Bed(s,x-.0008f,z)).normalized;
            V perp=V.Cross(axis,n).normalized;
            V Radial(float u)=>Cos(Tau*u)*axis+Sin(Tau*u)*perp*.915f;
            float r=finalRow?.0104f:.0088f;
            int color=Piping(s,x);
            s.Grid(28,2,Hole,0x120C13,(u,v)=>c+(.0012f+.00035f*v)*n+Radial(u)*r*v);
            float gauge=finalRow && s.Model==4?.00212f:s.Model==6?.0018f:.00087f;
            s.Grid(28,10,Rim,color,(u,v)=> c+n*(.0016f+gauge*Sin(Tau*v))+Radial(u)*(r+gauge*Cos(Tau*v)));
        }

        static int Shade(int color,float gain)
        {
            int Scale(int p)=>Clamp(RoundToInt((p&255)*gain),0,255);
            return (Scale(color>>16)<<16)|(Scale(color>>8)<<8)|Scale(color);
        }

        // Longitudinal cross-section of the tongue. The flexible mesh follows
        // the instep. Its padded crown folds back and cups both collar wings.
        static V Face(Shoe s,float x,float f)
        {
            float t=Tip(s),w=HalfWidth(s,x);
            float x0=x+.028f*(1-Sqrt(Max(0,1-f*f)))*(1-Ease(Neck(s),Neck(s)+.045f,x));
            V a=Bed(s,x0,w*f);
            float sq=f*f;
            a.y+=.0028f-.0009f*sq+.00034f*Cos(x*143f+sq*4f);
            float v=InverseLerp(.548f,t,x);
            float slope=s.Model==5?.786f:.586f;
            float crown=Lerp(s.Crown(.548f)+.0028f,Cap(s),v*Lerp(slope,1f,v));
            crown=Max(s.Crown(x)+.0026f,crown);
            // A curved cross-section folds the shoulders back into the shoe.
            // The edge drops below the rolled lip instead of leaving a flat
            // padded flap standing clear of the collar in profile.
            float inset=s.Model==4?.055f:s.Model==5?.018f:.017f;
            float bend=sq*(inset+.045f*(1-v));
            float corner=(s.Model==6?.077f:.058f)*sq*sq*sq;
            float curl=s.Model==4?.237f:s.Model==5?.158f:.203f;
            float z=w*f*(1-curl*sq);
            V b=new V(x+bend,crown-.034f*sq-corner,s.Center(x)+z);
            return V.Lerp(a,b,Ease(.555f,.614f,x));
        }

        static V FaceNormal(Shoe s,float x,float f)
        {
            const float e=.00032f;
            V a=Face(s,x+e,f)-Face(s,x-e,f);
            V b=Face(s,x,f+e)-Face(s,x,f-e);
            return V.Cross(b.normalized,a.normalized).normalized;
        }

        static void Tongue(Shoe s,int cap,int piping)
        {
            float tip=Tip(s),neck=Neck(s);
            V Front(float u,float v)=>Face(s,Lerp(neck,tip,u),2*v-1);
            V Back(float u,float v)
            {
                float x=Lerp(neck,tip,u),f=2*v-1;
                float fold=Ease(.527f,.65f,x);
                float pad=.010f+(.009f-.008f*f*f)*fold;
                V normal=V.Lerp(V.up,new V(-.966f,.26f,0),fold).normalized;
                return Front(u,v)-pad*normal;
            }
            int Dye(float u,float v)
            {
                float x=Lerp(neck,tip,u),f=2*v-1;
                float shade=1-.23f*f*f-.13f*Ease(.566f,.31f,x);
                int yarn=s.Model==4?0x1E56AE:s.Model==5?0xFFB322:0xC90620;
                if(s.Model==5) yarn=ColorRamp(yarn,0xFF2832,InverseLerp(.305f,.556f,x));
                float line=x-(s.Model==4?.546f:s.Model==5?.537f:.546f);
                int c=ColorRamp(yarn,cap,Ease(-.003f,.002f,line-.023f*f*f));
                return Shade(c,shade);
            }
            s.Grid(122,56,FrontMesh,Dye,Front);
            s.Grid(72,36,Lining,Shade(piping,.84f),Back);
            V Fold(float u,float v)=>V.Lerp(Front(1,u),Back(1,u),.5f-.5f*Cos(PI*v))
                +(.0075f*Sin(PI*v))*new V(.18f,1,0);
            s.Grid(56,16,Lining,piping,Fold);
            for(int side=0;side<2;side++)
            {
                int k=side;
                V Seam(float u,float v)=>V.Lerp(Front(u,k),Back(u,k),v)
                    +(.0027f*Sin(v*PI)*(2*k-1))*V.forward;
                s.Grid(104,12,FrontMesh,Shade(cap,.82f),Seam);
                s.Grid(16,6,Lining,piping,(u,v)=>V.Lerp(Seam(1,.5f-.5f*Cos(PI*u)),Fold(k,u),v));
                s.Tube(68,10,Binding,Shade(cap,.87f),.0015f,u=>Front(u,k));
                s.Tube(68,10,Binding,piping,.0016f,u=>Back(u,k));
            }
            s.Grid(56,2,FrontMesh,cap,(u,v)=>V.Lerp(Front(0,u),Back(0,u),v));
            s.Tube(56,8,Binding,piping,.0015f,u=>Front(1,u));
        }

        static int ColorRamp(int lo,int hi,float t)
        {
            int Mix(int a,int b)=>RoundToInt(Lerp(a&255,b&255,t));
            return (Mix(lo>>16,hi>>16)<<16)|(Mix(lo>>8,hi>>8)<<8)|Mix(lo,hi);
        }

        // A strand comes out from under the facing and descends through the
        // opposite eyelet. The cross sits on the knit tongue. Tangents along
        // each station permit the lace edges to bend as the strap turns.
        static void Span(Shoe s,Vector2 start,Vector2 end,int sign,int rgb,bool toe,bool finalRow)
        {
            const int slices=52;
            float h=s.Model==4?.00358f:s.Model==5?.0032f:.00369f;
            float w=s.Model==4?.00996f:s.Model==5?.00825f:.00875f;
            V At(float t)
            {
                float a=Lerp(t,t*t*(3-2*t),.71f);
                float x=Lerp(start.x+(toe?0:.0075f),end.x,a);
                float z=sign*Lerp(toe?start.y:HalfWidth(s,start.x)+.007f,-end.y,a);
                // The last pass leaves a recognisable shallow X over the pad.
                if(finalRow)
                    x-=(s.Model==4?.014f:.019f)*Sin(PI*t);
                else if(toe)
                    x-=.0068f*Sin(PI*t);
                float distance=Min(t,1-t);
                float factor=Sin(PI*.5f*Clamp01(distance/.152f));
                float up=Lerp(-.0045f,h+.00325f,factor);
                float bridge=Ease(.33f,0,Abs(t-.5f));
                if(!toe && sign<0)up+=(2*h+.00064f)*bridge;
                if(!toe && sign>0)up+=.00045f*bridge;
                float f=z/HalfWidth(s,x);
                V n=Normal(s,x,z);
                V top=Bed(s,x,z);
                float throat=Ease(.97f,.53f,Abs(f));
                if(x>.536f)
                {
                    float fold=throat*Ease(.536f,.569f,x);
                    var skin=Face(s,x,Clamp(f,-1,1));
                    V padNormal=FaceNormal(s,x,Clamp(f,-1,1));
                    if(skin.y>top.y)
                    {
                        fold*=Ease(0,.004f,skin.y-top.y);
                        top=V.Lerp(top,skin-.0029f*padNormal,fold);
                        n=V.Lerp(n,padNormal,fold).normalized;
                    }
                }
                return top+n*up;
            }

            var points=new V[slices+1];
            var width=new V[slices+1];
            var depth=new V[slices+1];
            for(int i=0;i<=slices;i++)points[i]=At(i/(float)slices);
            if(finalRow)
            {
                // Distribute the change in direction at the rounded wing
                // over the length of the cord, leaving both eyelets fixed.
                var raw=(V[])points.Clone();
                for(int i=1;i<slices;i++)
                {
                    int reach=Min(4,Min(i,slices-i));
                    V smoothed=raw[i];
                    for(int k=1;k<=reach;k++)smoothed+=raw[i-k]+raw[i+k];
                    points[i]=V.Lerp(raw[i],smoothed/(2*reach+1),.82f);
                }
            }
            for(int i=0;i<=slices;i++)
            {
                float t=i/(float)slices;
                float x=Lerp(start.x,end.x,t);
                V tangent=(points[Min(slices,i+1)]-points[Max(0,i-1)]).normalized;
                V axis=(s.Upper(x+.001f,0)-s.Upper(x-.001f,0)).normalized;
                V shortAxis=V.Cross(tangent,axis).normalized;
                V longAxis=V.Cross(shortAxis,tangent);
                float twist=.125f*Sin(PI*t)*Sin(t*Tau+start.x*17f);
                float taper=.706f+.294f*Clamp01(Min(t,1-t)*8f);
                width[i]=(longAxis*Cos(twist)+shortAxis*Sin(twist))*w*taper;
                depth[i]=(shortAxis*Cos(twist)-longAxis*Sin(twist))*h;
            }
            float SoftSquare(float x)=>Sign(x)*Pow(Abs(x),.765f);
            int Tint(float t,float v)=>Shade(rgb,Lerp(.58f,1f,Clamp01(Min(t,1-t)*8.6f)));
            V Point(float u,float v)
            {
                int i=RoundToInt(u*slices);
                return points[i]+width[i]*SoftSquare(Cos(v*Tau))+depth[i]*SoftSquare(Sin(v*Tau));
            }
            s.Grid(slices,18,Braid,Tint,Point);
        }

        // Six tapered, faceted mouldings, each aligned to the actual cap
        // surface and closed along the perimeter to catch lateral light.
        static void Crest(Shoe s,int color)
        {
            float top=Tip(s)-(s.Model==6?.0185f:.013f);
            float half=s.Model==4?.044f:s.Model==5?.041f:.048f;
            float length=s.Model==4?.043f:s.Model==5?.063f:.05f;
            for(int side=-1;side<=1;side+=2)
            {
                int sign=side;
                void Tile(Vector2 a,Vector2 b,Vector2 c,Vector2 d,bool stem)
                {
                    V Point(float u,float v)
                    {
                        Vector2 uv=Vector2.Lerp(Vector2.Lerp(a,b,u),Vector2.Lerp(c,d,u),v);
                        float x=top-length*uv.y;
                        float f=sign*half*uv.x/HalfWidth(s,x);
                        float edge=Min(Min(u,v),Min(1-u,1-v));
                        float facet=1f-Abs(2*(stem?u:v)-1);
                        float lift=.0013f+.0017f*Clamp01(edge*7.8f)+.0015f*facet;
                        return Face(s,x,f)+lift*FaceNormal(s,x,f);
                    }
                    s.Grid(20,10,Gel,color,Point);
                    for(int k=0;k<=1;k++)
                    {
                        float e=k;
                        V drop=new V(.0038f,-.0038f,0);
                        s.Grid(20,2,Facet,Shade(color,.64f),(u,v)=>Point(u,e)+drop*v);
                        s.Grid(10,2,Facet,Shade(color,.64f),(u,v)=>Point(e,u)+drop*v);
                    }
                }
                Tile(new Vector2(.028f,.104f),new Vector2(.924f,0),
                     new Vector2(.033f,.256f),new Vector2(.995f,.074f),false);
                Tile(new Vector2(.056f,.297f),new Vector2(.989f,.126f),
                     new Vector2(.414f,.416f),new Vector2(.823f,.241f),false);
                Tile(new Vector2(.037f,.337f),new Vector2(.332f,.450f),
                     new Vector2(.043f,1),new Vector2(.152f,.952f),true);
            }
        }
    }
}

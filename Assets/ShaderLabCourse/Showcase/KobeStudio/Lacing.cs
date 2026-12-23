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
        static float Tip(Shoe s) => s.Model==4?.654f:s.Model==5?.686f:.69f;
        static float Neck(Shoe s) => s.Model==5?.25f:.234f;
        static float Cap(Shoe s) => s.Model==4?.489f:s.Model==5?.487f:.512f;
        static float HalfWidth(Shoe s,float x)
        {
            float front=s.Model==4?.078f:s.Model==5?.068f:.079f;
            float rear=s.Model==4?.121f:s.Model==5?.092f:.104f;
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
        // The V has a deeper padded throat and the upper rows of the IV
        // have a turned-up backing. Taper under the exposed ends of the tape.
        static float Padding(Shoe s,float x)
        {
            if(s.Model==5) return (.007f+.015f*Ease(.364f,.52f,x))*Ease(.242f,.278f,x)*Ease(.677f,.592f,x);
            return .0022f*Ease(.24f,.278f,x)+.0035f*Ease(.42f,.568f,x);
        }
        static V Seat(Shoe s,float x,float z)
        {
            return Bed(s,x,z)+V.up*Padding(s,x);
        }
        static void Stay(Shoe s,int side,Vector2[] rows)
        {
            float end=rows[rows.Length-1].x;
            V At(float u,float v)
            {
                float x=Lerp(rows[0].x-.024f,end+.025f,u);
                float rail=Min(HalfWidth(s,x),s.Width(x)*.528f);
                float z=rail+Lerp(-.004f,.041f,v);
                float f=Across(s,x,side*z)+side*.116f*Ease(.39f,1,v);
                float fade=Ease(0,.04f,u)*Ease(1,.956f,u)*Ease(1,.48f,v);
                return s.Upper(x,f)+V.up*((Padding(s,x)+.001f)*fade-.0007f*(1-fade));
            }
            int paint=s.Model==5?0x101D36:0xffffff;
            s.Grid(120,16,s.Model==5?Edge:1,paint,At);
            if(s.Model==5)
            {
                V Skive(float t)=>At(t,.62f)+.00075f*V.up;
                s.Tube(124,7,Stitch,0x233957,.00079f,Skive);
            }
            s.Grid(120,5,Edge,Piping(s,.51f),(u,v)=>At(u,0)-v*.027f*V.up);
        }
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
            int lace=iv?0xEAE1DE:v?0xF9222D:0x86EE33;
            int cap=iv?0x3874C9:v?0xFA1728:0xCE1021;
            int trim=iv?0xBD1531:v?0xFFBC30:0xC81224;
            Tongue(s,cap,trim);
            Crest(s,iv?0xF4F7FF:v?0x071428:0x8FFF30);
            BoundEdge(s);
            for(int side=-1;side<=1;side+=2)
            {
                Stay(s,side,rows);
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
                V collar=s.Upper(x,side*(s.Model==4?.618f:s.Model==5?.569f:.593f)*Sqrt(1-angle*angle));
                V peak=new V(x,s.Crown(x)+.009f+Padding(s,x),s.Center(x)+side*.594f*s.Width(x));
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
                return Seat(s,x,z)+n*rim;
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
            V c=Seat(s,x,z),n=Normal(s,x,z);
            V axis=(Bed(s,x+.0008f,z)-Bed(s,x-.0008f,z)).normalized;
            V perp=V.Cross(axis,n).normalized;
            V Radial(float u)=>Cos(Tau*u)*axis+Sin(Tau*u)*perp*.915f;
            float r=finalRow?.0102f:s.Model==6?.0093f:.0089f;
            int color=Piping(s,x);
            s.Grid(28,2,Hole,0x120C13,(u,v)=>c+(.0012f+.00035f*v)*n+Radial(u)*r*v);
            float gauge=finalRow && s.Model==4?.00212f:s.Model==6?.0027f:.0013f;
            s.Grid(28,10,Rim,color,(u,v)=> c+n*(.0016f+gauge*Sin(Tau*v))+Radial(u)*(r+gauge*Cos(Tau*v)));
            // Low annular reinforcement lies on the facing under the rolled
            // eyelet. It still catches side light at the lowest camera angles.
            float skirt=s.Model==6?.0069f:.0049f;
            s.Grid(32,7,Rim,Shade(color,.79f),(u,v)=>
                c+n*(.0023f*(1-v*v)-.0007f)+Radial(u)*(r+v*skirt));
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
            V a=Seat(s,x0,w*f);
            float sq=f*f;
            a.y+=.0028f-.0009f*sq+.00034f*Cos(x*143f+sq*4f);
            float v=InverseLerp(.548f,t,x);
            float slope=s.Model==5?.786f:.586f;
            float crown=Lerp(s.Crown(.548f)+Padding(s,.548f)+.0028f,Cap(s),v*Lerp(slope,1f,v));
            crown=Max(s.Crown(Min(x,.662f))+Padding(s,x)+.0026f,crown);
            // A curved cross-section folds the shoulders back into the shoe.
            // The edge drops below the rolled lip instead of leaving a flat
            // padded flap standing clear of the collar in profile.
            float inset=s.Model==4?.055f:s.Model==5?.018f:.017f;
            float bend=sq*(inset+.045f*(1-v));
            float corner=(s.Model==6?.064f:.052f)*sq*sq*sq;
            float curl=s.Model==4?.237f:s.Model==5?.158f:.203f;
            float z=w*f*(1-curl*sq);
            float fold=(s.Model==4?.006f:s.Model==6?.004f:.0015f)*Sin(f*3.8f+1f)*Ease(.598f,t,x);
            V b=new V(x+bend+fold,crown-.036f*sq-corner+.0025f*f,s.Center(x)+z);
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
            const int slices=72;
            float h=s.Model==4?.0036f:s.Model==5?.00353f:.00435f;
            float w=s.Model==4?.0094f:s.Model==5?.0082f:.0085f;
            V At(float t)
            {
                float a=Lerp(t,t*t*(3-2*t),.25f);
                float x=Lerp(start.x+(toe?0:.013f),end.x,a);
                float startZ=toe?start.y:start.y+.0015f;
                float z=sign*Lerp(startZ,-end.y,a);
                // Form a shallow saddle under the tongue crest. Never fold
                // the tape back on itself at the last pair of eyelets.
                if(finalRow) x-=(s.Model==4?.012f:.013f)*Sin(PI*t);
                else if(toe) x-=.0068f*Sin(PI*t);
                else x+=.0024f*Sin(Tau*t)*sign;
                V bed=Seat(s,x,z), n=Normal(s,x,z);
                float f=Clamp(z/HalfWidth(s,x),-1,1);
                float spine=Face(s,x,f).y;
                float rise=Max(0,spine-bed.y-.0028f);
                // Contact with the cap is resolved in height, without moving
                // the tape sideways when the folded tongue normal switches.
                float gap=Min(t,1-t);
                float contact=Ease(0,.144f,gap);
                bed.y+=rise*contact;
                float arch=Ease(0,.454f,gap);
                float bridge=toe?0:sign<0?(2*h+.0012f)*arch:.0009f*arch;
                bed.y+=(sign<0?.003f:.001f)*arch*Ease(.32f,.614f,x);
                float up=h+.00415f+bridge;
                float turn=Sin(PI*.5f*Clamp01(gap/.121f));
                float below=-.0056f;
                if(!toe && t<.5f)
                {
                    // The returning ribbon runs *under* the facing until it
                    // reaches the rolled edge. Keep its outer end submerged
                    // and let the tape emerge from behind that edge.
                    float rail=Min(HalfWidth(s,x),s.Width(x)*.528f);
                    float run=rail-Abs(z)+(s.Model==4?.004f:0);
                    turn=Ease(-.010f,.014f,run);
                    below=-.012f;
                }
                V lift=V.Lerp(n,V.up,arch*.75f).normalized;
                return bed+lift*Lerp(below,up,turn);
            }

            var points=new V[slices+1];
            var width=new V[slices+1];
            var depth=new V[slices+1];
            for(int i=0;i<=slices;i++)points[i]=At(i/(float)slices);
            // A flat woven strap has finite bending stiffness. Relax its
            // tangent over a few millimeters while fixing both anchor points.
            var raw=new V[slices+1];
            for(int step=0;step<3;step++)
            {
                System.Array.Copy(points,raw,slices+1);
                for(int i=1;i<slices;i++)
                {
                    int count=Min(finalRow?6:3,Min(i,slices-i));
                    V total=raw[i]*(count+1);
                    for(int k=1;k<=count;k++) total+=(raw[i-k]+raw[i+k])*(count+1-k);
                    points[i]=total/((count+1)*(count+1));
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
                float twist=.195f*Sin(PI*t)*Sin(t*Tau+start.x*17f)+.15f*sign*Cos(PI*t);
                float taper=.667f+.333f*Ease(0,.152f,Min(t,1-t));
                width[i]=(longAxis*Cos(twist)+shortAxis*Sin(twist))*w*taper;
                depth[i]=(shortAxis*Cos(twist)-longAxis*Sin(twist))*h;
            }
            float SoftSquare(float x)=>Sign(x)*Pow(Abs(x),s.Model==4?.718f:.898f);
            int Tint(float t,float v)
            {
                // The lower ribbon loses diffuse light where it runs under
                // its partner. Follow the crossing angle of each lace row.
                float span=Max(.032f,end.x-start.x-.011f);
                float under=(!toe&&sign>0)?Ease(w*2.11f,w*.66f,Abs(t-.5f)*span*2):0;
                float pinch=Ease(toe||t>.5f?.17f:.26f,.026f,Min(t,1-t));
                float edge=Pow(Abs(Cos(Tau*v)),7);
                return Shade(rgb,(1-.41f*pinch)*(1-.61f*under)*(1-.237f*edge));
            }
            V Point(float u,float v)
            {
                int i=RoundToInt(u*slices);
                return points[i]+width[i]*SoftSquare(Cos(v*Tau))+depth[i]*SoftSquare(Sin(v*Tau));
            }
            s.Grid(slices,22,Braid,Tint,Point);
        }

        // Six tapered, faceted mouldings, each aligned to the actual cap
        // surface and closed along the perimeter to catch lateral light.
        static void Crest(Shoe s,int color)
        {
            float top=Tip(s)-(s.Model==6?.0135f:.0105f);
            float half=s.Model==4?.0456f:s.Model==5?.042f:.047f;
            float length=s.Model==4?.039f:s.Model==5?.059f:.055f;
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
                        float lift=.0006f+.0016f*Clamp01(edge*7.8f)+.00245f*facet;
                        return Face(s,x,f)+lift*FaceNormal(s,x,f);
                    }
                    int Plane(float u,float v)
                    {
                        float t=stem?u:v;
                        return Shade(color,Lerp(1,.772f,Ease(.459f,.545f,t)));
                    }
                    s.Grid(20,12,Gel,Plane,Point);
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

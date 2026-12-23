using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace KobeStudio
{
    // All positions are in last space, with a unit length from toe to heel.
    internal static class Lacing
    {
        const int Braid = 20, Knit = 21, Gel = 22, Binding = 23, Rim = 24, Hole = 25;
        const float Tau = PI * 2f;

        public static void Build(Shoe s)
        {
            bool iv = s.Model == 4, v = s.Model == 5;
            float[] stations = iv ? new[] { .266f,.337f,.409f,.472f,.528f,.578f,.629f } :
                               v ? new[] { .281f,.343f,.404f,.461f,.513f,.565f,.625f } :
                                   new[] { .261f,.346f,.430f,.510f,.576f,.637f };
            int lace = iv ? 0xFFF3EC : v ? 0xFC1523 : 0x8EFB28;
            int edge = iv ? 0x254797 : v ? 0x081632 : 0xE11125;
            int cap = iv ? 0x3A73C0 : v ? 0xFA1124 : 0xDB0A24;
            int piping = iv ? 0xCC192F : v ? 0xFFBC2B : 0xC7101D;

            Tongue(s, stations[0] - .035f, cap, piping);
            Crest(s, iv ? 0xF8FCFF : v ? 0x071329 : 0x8AFF29);

            for (int sign = -1; sign <= 1; sign += 2)
            {
                for (int i = 0; i < stations.Length; ++i)
                {
                    float x = stations[i];
                    Eyelet(s, x, sign * StationWidth(x), edge);
                    if (i > 0) Span(s, stations[i-1], x, sign, lace, false);
                }
            }
            Span(s, stations[0], stations[0], 1, lace, true);
        }

        static float StationWidth(float x)
        {
            return Lerp(.255f, .285f, InverseLerp(.28f, .64f, x));
        }

        // Contact frame on the actual curved shell. A horizontal eyelet plane
        // would sink through the upper or float above the higher lace rows.
        static V Frame(Shoe s, float x, float f, out V along, out V across)
        {
            along = (s.Upper(x+.0006f,f) - s.Upper(x-.0006f,f)).normalized;
            V n = V.Cross(s.Upper(x,f+.001f) - s.Upper(x,f-.001f), along).normalized;
            across = V.Cross(along,n);
            return n;
        }

        static void Eyelet(Shoe s, float x, float f, int color)
        {
            V c = s.Upper(x,f);
            V n = Frame(s,x,f,out V along,out V across);
            V Radial(float t) => Cos(Tau*t)*along + Sin(Tau*t)*across;
            float r = s.Model == 6 ? .0105f : .0111f;
            s.Grid(28,3,Hole,0x100B12,(u,v) => c + (.0004f+.0009f*v)*n + Radial(u)*r*v);
            s.Grid(28,10,Rim,color,(u,v) => c + (.0011f+.00145f*Sin(v*Tau))*n
                + Radial(u)*(r+.00175f*Cos(v*Tau)));
            if (s.Model == 4)
                s.Grid(28,6,Rim,0x27305A,(u,v) => c + (.0002f+.0007f*Sin(v*Tau))*n
                    + Radial(u)*(.0139f+.0009f*Cos(v*Tau)));
        }

        static int Shade(int rgb, float factor)
        {
            int Scale(int x) => RoundToInt((x & 255) * factor);
            return (Scale(rgb>>16)<<16) | (Scale(rgb>>8)<<8) | Scale(rgb);
        }

        // One end emerges from below the eye stay. The other bends down into
        // its grommet. At each crossing the two flat braids get distinct lofts.
        static void Span(Shoe s, float start, float end, int side, int rgb, bool toe)
        {
            const int slices = 42;
            V At(float t)
            {
                float a = Lerp(t,t*t*(3f-2f*t),.84f);
                float x = Lerp(toe ? start : start+.009f, end, a);
                float f = side * Lerp(toe ? StationWidth(start) : .183f, -StationWidth(end), a);
                float distance = Min(t,1f-t);
                float arc = Clamp01(distance/.16f);
                float h = -.0047f+.015f*Sin(arc*.5f*PI);
                if (!toe && side == -1)
                {
                    float b = Clamp01(1f-Abs(t-.46f)/.34f);
                    h += .0091f*b*b*(3f-2f*b);
                }
                if (toe) h += .0008f*Sin(PI*t);
                V point=s.Upper(x,f) + Frame(s,x,f,out _,out _)*h;
                // The final cross bends forward over the freestanding tongue.
                if (end>.6f)
                {
                    float bend=Sin(PI*t);
                    point+=new V(.003f,.010f,0)*bend*bend;
                }
                return point;
            }

            // Sweep a flattened braid, with its wide axis along the shoe at
            // the holes, twisting slightly as it drapes over the instep.
            var points = new V[slices+1];
            var width = new V[slices+1];
            var depth = new V[slices+1];
            for (int i=0;i<=slices;i++) points[i]=At(i/(float)slices);
            for (int i=0;i<=slices;i++)
            {
                float t=i/(float)slices;
                float x=Lerp(start,end,t);
                V tangent=(points[Min(slices,i+1)]-points[Max(0,i-1)]).normalized;
                V axis=s.Upper(x+.001f,0)-s.Upper(x-.001f,0);
                V shortAxis=V.Cross(tangent,axis).normalized;
                V longAxis=V.Cross(shortAxis,tangent);
                float twist=.19f*Sin(PI*t)*Sin(t*Tau+start*17f);
                float taper=.82f+.18f*Clamp01(Min(t,1-t)*7f);
                width[i]=(longAxis*Cos(twist)+shortAxis*Sin(twist))*(s.Model==4?.0096f:.009f)*taper;
                depth[i]=(shortAxis*Cos(twist)-longAxis*Sin(twist))*.00455f;
            }
            float SoftSquare(float x) => Sign(x)*Pow(Abs(x),.76f);
            int Tint(float t,float v) => Shade(rgb,Lerp(.53f,1f,Clamp01(Min(t,1f-t)*6.6f)));
            V BraidPoint(float u,float v)
            {
                int i=RoundToInt(u*slices);
                return points[i]+width[i]*SoftSquare(Cos(v*Tau))+depth[i]*SoftSquare(Sin(v*Tau));
            }
            s.Grid(slices,14,Braid,Tint,BraidPoint);
        }

        static float Tip(Shoe s) => s.Model == 4 ? .653f : s.Model == 5 ? .664f : .670f;

        // Below the last cross the tongue conforms to the instep. Above it,
        // the padded part flares, curls back around the foot, and stands free.
        static V Face(Shoe s, float x, float v)
        {
            float t=InverseLerp(.575f,.635f,x);
            float fold=t*t*(3f-2f*t);
            float cap=s.Model==4?.471f:s.Model==5?.483f:.49f;
            float p=(x-.6f)/(Tip(s)-.6f);
            float vv=v*v;
            float corner=vv*vv*vv*InverseLerp(.61f,Tip(s),x);
            float width=Lerp(.045f,.095f,InverseLerp(.609f,Tip(s),x));
            V basePoint=s.Upper(x,v*Lerp(.172f,.202f,InverseLerp(.24f,.59f,x)));
            basePoint.y+=.0044f-.0015f*vv+.00065f*Cos(x*135f+vv*4f)-.01f*(1f-InverseLerp(.24f,.278f,x));
            V tipPoint=new V(x+.069f*vv-.012f*corner-.012f*p*(1f-p),
                .365f+(cap-.365f)*p+.011f*p*(1f-p)-.031f*vv-.044f*corner,
                s.Center(x)+width*v);
            return V.Lerp(basePoint,tipPoint,fold);
        }

        static V Normal(Shoe s,float x,float v)
        {
            const float e=.0003f;
            V a=Face(s,x+e,v)-Face(s,x-e,v);
            V b=Face(s,x,v+e)-Face(s,x,v-e);
            // The raw cross product of two sub-millimetre differences is
            // smaller than Unity's normalization epsilon. Scale it first.
            return V.Cross(b.normalized,a.normalized).normalized;
        }

        static void Tongue(Shoe s,float neck,int cap,int piping)
        {
            float tip=Tip(s);
            V Front(float u,float v) => Face(s,Lerp(neck,tip,u),2f*v-1f);
            V Back(float u,float v)
            {
                float x=Lerp(neck,tip,u);
                float f=2f*v-1f;
                float pad=.012f+.012f*InverseLerp(.54f,.645f,x)-.005f*f*f;
                V normal=V.Lerp(V.up,new V(-.96f,.16f,0),InverseLerp(.49f,.64f,x));
                return Face(s,x,f)-pad*normal;
            }

            int Dye(float u,float v)
            {
                float x=Lerp(neck,tip,u);
                float a=Clamp01((x-neck)*90f);
                float shade=.82f+.18f*InverseLerp(.57f,.64f,x);
                return Shade(cap,shade*(.65f+.35f*a)*(1f-.18f*Abs(2*v-1)));
            }
            s.Grid(124,54,Knit,Dye,Front);
            s.Grid(56,24,Knit,Shade(piping,.82f),Back);
            V Fold(float u,float v)=>V.Lerp(Front(1,u),Back(1,u),.5f-.5f*Cos(PI*v))
                +(.013f*Sin(PI*v))*new V(.12f,1,0);
            s.Grid(54,16,Knit,piping,Fold);
            for(int side=0;side<2;side++)
            {
                int k=side;
                V Seam(float u,float v)=>V.Lerp(Front(u,k),Back(u,k),v)
                    +(.003f*Sin(v*PI)*(2*k-1))*V.forward;
                s.Grid(124,12,Knit,cap,Seam);
                s.Grid(16,6,Knit,piping,(u,v)=>V.Lerp(Seam(1,.5f-.5f*Cos(PI*u)),Fold(k,u),v));
                s.Tube(80,8,Binding,Shade(cap,.83f),.0016f,u=>Front(u,k));
                s.Tube(80,8,Binding,piping,.0018f,u=>Back(u,k));
            }
            s.Grid(34,2,Knit,cap,(u,v)=>V.Lerp(Front(0,u),Back(0,u),v));
            s.Tube(38,9,Binding,piping,.0022f,u=>Front(1,u));
        }

        // The six separate raised elements follow the curvature of the tongue.
        static void Crest(Shoe s, int color)
        {
            float top=Tip(s)-.009f;
            for (int side=-1;side<=1;side+=2)
            {
                int sign=side;
                void Tile(Vector2 a,Vector2 b,Vector2 c,Vector2 d)
                {
                    V Point(float u,float v)
                    {
                        var uv=Vector2.Lerp(Vector2.Lerp(a,b,u),Vector2.Lerp(c,d,u),v);
                        float x=top-.049f*uv.y;
                        float f=sign*.058f*uv.x/Lerp(.045f,.095f,InverseLerp(.609f,Tip(s),x));
                        float edge=Min(Min(u,v),Min(1f-u,1f-v));
                        float lift=.0012f+.0021f*Clamp01(edge*8f)+.00055f*Sin(PI*v)*Sin(PI*u);
                        return Face(s,x,f)+lift*Normal(s,x,f);
                    }
                    s.Grid(24,14,Gel,color,Point);
                    for(int k=0;k<=1;k++)
                    {
                        float e=k;
                        s.Grid(24,2,Gel,color,(u,v)=>Point(u,e)+new V(.003f,-.002f,0)*v);
                        s.Grid(14,2,Gel,color,(u,v)=>Point(e,u)+new V(.003f,-.002f,0)*v);
                    }
                }
                Tile(new Vector2(.027f,0),new Vector2(.95f,.135f),
                     new Vector2(.027f,.103f),new Vector2(1,.244f));
                Tile(new Vector2(.027f,.143f), new Vector2(.978f,.281f),
                     new Vector2(.24f,.287f),new Vector2(.82f,.389f));
                Tile(new Vector2(.027f,.187f),new Vector2(.195f,.292f),
                     new Vector2(.027f,1),new Vector2(.142f,.87f));
            }
        }
    }
}

using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace KobeStudio
{
    // TPU islands cast onto a knitted carrier. Distances follow the surface
    // around the toe and over both sides. There is no top/side UV boundary.
    internal static class Scutes
    {
        const int Segments=256;
        const int Corners=16;
        static readonly float[] Radius={1.01f,1,.90f,.74f,.38f,0};
        static readonly float[] Level={-.0016f,.00034f,.00176f,.00237f,.00266f,.00272f};

        // Parametrize one cross-section by physical arc length. The densest
        // samples are against the vertical returns underneath the lace stays.
        static float Param(float u)
        {
            return Sin(PI*.5f*u);
        }

        public static void Build(Shoe s)
        {
            var arc=new float[Segments+1];
            var rng=new System.Random(4921600);
            float Vary()=>2*(float)rng.NextDouble()-1;
            float x=.0039f;
            int row=0,placed=0;
            while(x<.828f)
            {
                float phase=Repeat((row++%2==0?.045f:.545f)+.26f*Sin(26*x)+x*11.55f,1);
                float spacing=.0132f+.008f*SmoothStep(0,1,x/.28f)-.0039f*SmoothStep(0,1,(x-.35f)/.23f);
                V previous=s.Upper(x,0);
                arc[0]=0;
                for(int j=1;j<=Segments;j++)
                {
                    V pt=s.Upper(x,Param((float)j/Segments));
                    arc[j]=arc[j-1]+V.Distance(previous,pt);
                    previous=pt;
                }
                for(int side=-1;side<=1;side+=2)
                {
                    int k=1;
                    for(float length=spacing*(side<0?1-phase:phase);length<arc[Segments]-.004f;length+=spacing)
                    {
                        float d=Max(.0001f,length+spacing*(.071f*Vary()+.166f*Sin(17*x+length*12)*side));
                        while(k<Segments && arc[k]<d) ++k;
                        float f=side*Param((k-1+InverseLerp(arc[k-1],arc[k],d))/Segments);
                        V p=s.Upper(x,f);
                        float rim=s.Rim(x,side);
                        if(p.y<rim+.005f || p.y>.405f || p.x>.718f+1.47f*(p.y-.15f))continue;
                        // The wings return beneath the TPU counter and collar.
                        if(x>.66f && p.y>.379f-.685f*(x-.66f))continue;
                        float rail=.077f+.012f*SmoothStep(0,1,(x-.45f)/.16f);
                        if(x>.231f && Abs(p.z-s.Center(x))<rail+.004f)continue;
                        if(x>.234f && Abs(p.z-s.Center(x))<.119f && p.y>s.Crown(x)-.018f)continue;
                        float eps=.00065f;
                        V along=s.Upper(x+eps,f)-s.Upper(x-eps,f);
                        V across=s.Upper(x,Clamp(f+eps,-1,1))-s.Upper(x,Clamp(f-eps,-1,1));
                        V n=V.Cross(across.normalized,along.normalized).normalized;
                        if(n.sqrMagnitude<.8f) continue;
                        V t=V.ProjectOnPlane(V.right,n).normalized;
                        if(t.sqrMagnitude<.8f) t=along.normalized;
                        V b=V.Cross(t,n).normalized;
                        float tilt=.44f+.59f*Vary()+.16f*Sin(x*27);
                        V a0=t*Cos(tilt)+b*Sin(tilt);
                        V b0=b*Cos(tilt)-t*Sin(tilt);
                        float zone=SmoothStep(0,1,(x-.35f)/.19f);
                        float density=Lerp(1,.79f,zone)+.09f*Sin(26*x+34*p.y)*zone;
                        float size=.433f*spacing*density*(1+.095f*Vary());
                        float cap=.98f+.132f*Vary();
                        float skew=Vary()*.117f;
                        float r0=Vary(),r1=Vary();
                        float opacity=.917f+.076f*Vary();
                        int k0=RoundToInt(opacity*255);
                        int tint=k0*0x010101;
                        // Raised lip, rounded corners and a slightly asymmetrical
                        // crown give each piece its own moving highlight.
                        placed++;
                        s.Grid(Corners,5,40,tint,(u,v)=>{
                            int j=RoundToInt(v*5);
                            float angle=u*PI*2;
                            float w=Cos(angle),h=Sin(angle);
                            float rough=1+.069f*Cos(3*angle+r0*3)+.053f*Sin(4*angle+2*r1);
                            // A rounded quadrilateral, transitioning to smaller polygons
                            // toward the toe. Rotate the corners per island, not per row.
                            float box=1/Sqrt(Sqrt(w*w*w*w+h*h*h*h));
                            float m=size*Radius[j]*rough*Lerp(1,box,.535f);
                            return p+a0*(m*(w*.932f+skew*h))+b0*(m*h)+
                                n*(Level[j]*cap-.00028f*h*Radius[j]);
                        });
                    }
                }
                // Follow the change in the vamp slope to avoid elongated cells
                // on the almost vertical nose of the shoe.
                float slope=(s.Crown(x+.001f)-s.Crown(x-.001f))/.002f;
                float stride=.939f*spacing/Sqrt(1+slope*slope);
                x+=Max(.0055f,stride);
            }
            if(placed<400) throw new InvalidOperationException("Incomplete TPU surface: "+placed);
        }
    }
}

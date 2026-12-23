using UnityEngine;
using static UnityEngine.Mathf;

namespace KobeStudio
{
    internal static class Sole
    {
        // Distances scaled to one shoe length. Sample both long edges separately:
        // the arch is cut away much further on the instep than on the outside.
        static readonly float[] Stations =
        {
            0,.012f,.032f,.065f,.11f,.165f,.215f,.25f,.304f,.36f,.41f,.463f,
            .51f,.57f,.624f,.68f,.732f,.8f,.865f,.915f,.95f,.98f,.996f,1
        };
        // Ordinates in thousandths of a length. Two rows per generation, lateral first.
        static readonly float[][] Roll =
        {
            new float[]{111,76,55,39,24,12,5,2,0,0,0,2,5,6,6,6,5,2,0,3,12,27,44,59},
            new float[]{111,82,61,43,28,16,8,5,2,0,12,30,47,48,36,22,20,13,0,3,11,27,44,59},
            new float[]{93,72,58,47,30,14,6,2,0,0,0,1,3,5,7,7,4,0,1,4,11,29,44,58},
            new float[]{93,75,56,43,32,21,8,4,0,0,2,16,44,56,47,23,9,0,1,7,16,39,46,58},
            new float[]{133,107,89,64,43,25,11,4,0,0,0,4,9,15,15,12,4,0,1,5,11,26,42,55},
            new float[]{133,97,76,57,38,21,9,5,1,0,5,12,35,56,48,25,9,2,0,3,9,23,41,55}
        };

        static float Ease(float a,float b,float x)
        {
            float t=Clamp01((x-a)/(b-a));
            return t*t*(3-2*t);
        }

        static float Dome(float x,float center,float radius)
        {
            float t=(x-center)/radius;
            return Max(0,1-t*t);
        }

        static float Height(int row,float x)
        {
            float[] h=Roll[row], a=Stations;
            int i=0;
            while(i<a.Length-2 && x>a[i+1]) ++i;
            int left=Max(i-1,0), right=Min(i+2,a.Length-1);
            float dx=a[i+1]-a[i], t=(x-a[i])/dx;
            float m=dx*(h[i+1]-h[left])/(a[i+1]-a[left]);
            float n=dx*(h[right]-h[i])/(a[right]-a[i]);
            float y=Lerp(h[i],h[i+1],t*t*(3-2*t))+t*(1-t)*(m*(1-t)-n*t);
            // At the contact edge the return curves under the shoe before
            // rolling up. Avoid a knife edge along the toe and the rear seam.
            float toe=Ease(.13f,0,x);
            float heel=Ease(.924f,1,x);
            float returnLift=row==2?.0064f:row==3?.0094f:row>=4?.0032f:0;
            return Max(0,y)*.001f*(1-(row<2?.18f:.031f)*toe-.43f*heel)
                + returnLift*Dome(x,.052f,.086f);
        }

        // Both surfaces reuse the same cross sections, including the rounded
        // return under the toe and the inward taper beneath the heel counter.
        readonly struct Section
        {
            readonly int model;
            readonly float x,center,width,lateral,medial,outer,inner,rollover,lipWidth;
            public Section(Shoe s,float u)
            {
                model=s.Model;
                x=u;
                center=s.Center(u);
                width=s.Width(u);
                lateral=s.Rim(u);
                medial=s.Rim(u,1);
                int row=(s.Model-4)*2;
                outer=Height(row,u);
                inner=Height(row+1,u);
                rollover=Ease(0,.08f,width);
                // Match the base of the upper as it broadens under the collar.
                lipWidth=Abs(s.Upper(u,1).z-center)+width*.012f;
            }

            float Return(float v)
            {
                // Distinct toe bumper radii and undercuts, joined to the last
                // just above the front apex. The back of the V rolls further in.
                float apex=model==5?.41f:model==6?.477f:.51f;
                float a=(v-apex)/(v<apex?apex:1-apex);
                float setback=v<apex?(model==6?.006f:.012f):(model==5?.0105f:.006f);
                float back=model==5?.021f:model==4?.014f:.016f;
                float heel=back*Pow(Clamp01(1-v/.6f),2)+.003f*Ease(.62f,1,v);
                return x+a*a*setback*Ease(.081f,0,x)-heel*Ease(.916f,1,x);
            }

            public Vector3 Tread(float t)
            {
                float f=2*t-1, edge=Abs(f);
                float h=Lerp(outer,inner,Ease(.22f,.88f,t));
                // The longitudinal split under the heel and the dished
                // shank are macro features. Molded grooves use the height map.
                float arch=Dome(x,.567f,.124f)*Dome(t,.538f,.338f);
                h+=(model==4?.009f:.014f)*arch;
                h+=.009f*Dome(t,.5f,.045f)*Ease(.83f,.96f,x)*rollover;
                h+=.0055f*Pow(edge,12)*rollover;
                return new Vector3(Return(0),h,center+.966f*f*width);
            }

            public Vector3 Wall(int side,float v)
            {
                float top=side<0?lateral:medial;
                float b=side<0?outer:inner;
                float y=Lerp(b+.0055f*rollover,top,v);
                float bevel=1-Pow(Clamp01(1-v/.267f),2.45f);
                float radius=Lerp(width*(.966f+.038f*bevel),lipWidth,Ease(.48f,1,v));
                float relief;
                if(model==4)
                {
                    float rail=y-top+.035f;
                    float grooves=Ease(.38f,.47f,x)*Ease(.017f,.024f,y)*Ease(-.001f,-.005f,rail);
                    relief=.0028f*Ease(-.002f,.007f,rail)-.0021f*Dome(rail,0,.0036f);
                    relief-=.00044f*Dome(Repeat((x+.80f*y)/.033f,1),.5f,.127f)*grooves;
                    float plate=Min(.027f-y,.084f-Abs(x-.805f)-.87f*y);
                    if(side<0) relief+=.002f*Ease(-.002f,.002f,plate)-.0013f*Dome(plate,0,.0024f);
                }
                else if(model==5)
                {
                    float wing=x-.636f-(y-.018f)*1.47f;
                    relief=.0053f*Ease(-.008f,.008f,wing)-.002f*Dome(wing,0,.006f);
                    if(side<0)
                    {
                        float slash=x+1.46f*(y-.016f)-.524f;
                        relief+=.0042f*Ease(.006f,-.004f,slash)-.0015f*Dome(slash,0,.004f);
                        relief-=.002f*Dome(y,.044f-.225f*Abs(x-.869f),.004f)*Ease(.71f,.8f,x);
                    }
                    else relief+=.0024f*Dome(v,.51f,.121f)*Ease(.46f,.32f,x);
                }
                else
                {
                    float heel=Ease(.63f,.79f,x+1.3f*(y-.028f));
                    float ridge=y-.026f-.003f*(x-.784f);
                    relief=heel*(.004f*Ease(-.006f,.004f,ridge)-.0024f*Dome(ridge,0,.004f));
                    relief-=.0021f*Dome(v,.755f,.055f)*Ease(.694f,.827f,x);
                    relief+=.0052f*Dome(x+.66f*(y-.092f),.465f,.068f)*Ease(.24f,.81f,v);
                }
                float depth=relief*rollover*Ease(0,.13f,v)*Ease(1,.91f,v);
                float waist=model==5?.006f:model==6?.0038f:.0021f;
                depth+=rollover*Sin(v*PI)*(waist*Dome(x,.83f,.22f)-.0044f*Dome(x,.54f,.136f));
                return new Vector3(Return(v),y,center+side*(radius+depth));
            }

            public Vector3 Ledge(int side,float v)
            {
                var p=Wall(side,1);
                p.z=Lerp(p.z,center,v*.21f);
                p.y-=.006f*v;
                return p;
            }
        }

        public static void Build(Shoe shoe)
        {
            const int slices=512;
            var sections=new Section[slices+1];
            for(int i=0;i<=slices;++i)
                sections[i]=new Section(shoe,(float)i/slices);
            Section At(float u)=>sections[RoundToInt(u*slices)];

            shoe.Grid(slices,156,16,0xffffff,(u,t)=>At(u).Tread(t));
            foreach(int side in new[]{-1,1})
            {
                shoe.Grid(slices,40,side<0?17:18,0xffffff,(u,v)=>At(u).Wall(side,v));
                shoe.Grid(slices,1,19,0xffffff,(u,v)=>At(u).Ledge(side,v));
            }
        }
    }
}

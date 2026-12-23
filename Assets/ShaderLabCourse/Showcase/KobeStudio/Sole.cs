using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace KobeStudio
{
    // Longitudinal coordinates run from the tip to the heel.  The quarter
    // height on the sidewall tracks the seam between rubber and injected foam.
    internal static class Sole
    {
        const int Foam=10, Rubber=11, Carbon=13, Ice=15;
        const float Join=.25f;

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

        // The outsole touches the floor only at the ball of the foot and heel.
        static float Roll(int model,float x)
        {
            float toe=model==4 ? .057f : (model==5 ? .066f : .076f);
            float arch=model==4 ? .003f : (model==5 ? .016f : .012f);
            return toe*Pow(Max(0,1-x/.247f),2.32f)
                +arch*Dome(x,.553f,.174f)
                +.041f*Pow(Max(0,(x-.898f)/.102f),2.7f);
        }

        static float Rim(Shoe s,float x)
        {
            // The V's heel counter rests above a swept triangular foam wedge.
            if(s.Model!=5) return s.Rim(x);
            float wing=Min(.019f+.70f*(x-.636f),.170f-.417f*(x-.852f));
            return Max(s.Rim(x),wing);
        }

        static float Seam(int model,float x)
        {
            float b=Roll(model,x);
            if(model==4) return b+.020f+.003f*Ease(.30f,.46f,x);
            if(model==5)
                return b+.023f+.011f*Dome(x,.321f,.125f)+.015f*Dome(x,.779f,.053f)
                    +.020f*Ease(.070f,0,x);
            // Orange rubber sweeping up the forefoot, then pinching down at the waist.
            float h=.036f+.022f*Ease(.263f,.466f,x)-.051f*Ease(.451f,.562f,x);
            return b+Lerp(Min(h,.022f+.42f*x),.020f, Ease(.49f,.55f,x));
        }

        static Vector3 Footprint(Shoe s,float x,float f)
        {
            float X=x+.021f*Ease(.16f,0,x)-.017f*Ease(.868f,1,x);
            return new Vector3(X,.007f+Roll(s.Model,x),s.Center(x)+.894f*f*s.Width(x));
        }

        static Vector3 Wall(Shoe s,float side,float x,float v)
        {
            int m=s.Model;
            float top=Rim(s,x), baseY=Roll(m,x)+.007f;
            float seam=Clamp(Seam(m,x),baseY+.007f,top-.006f);
            float y=v<Join ? Lerp(baseY,seam,v/Join) : Lerp(seam,top,(v-Join)/(1-Join));
            float w=s.Width(x);
            float curve=1-Pow(Clamp01(1-v/.44f),2.2f);
            float X=x+(.021f*Ease(.16f,0,x)-.017f*Ease(.868f,1,x))*(1-curve);
            X-=.004f*Dome(v,.57f,.43f)*Ease(.053f,0,x);
            float r=.894f+.116f*curve-.013f*Ease(.51f,.80f,v)-.032f*Ease(.915f,1,v);
            float relief=-.0017f*Dome(v,Join,.045f);
            if(m==4)
            {
                // Diagonal cuts through the white foam and its overhanging rail.
                float f=Repeat((x+.67f*y)/.032f,1);
                float grooves=Ease(.39f,.53f,x)*Ease(.012f,.023f,y)*Ease(.056f,.045f,y);
                relief-=.00165f*Dome(f,.5f,.135f)*grooves;
                relief+=.0033f*Ease(.55f,.72f,v)-.0035f*Dome(v,.705f,.066f);
                relief-=.002f*Dome(v,.295f,.063f)*Ease(.48f,.33f,x);
                float insetPlate=Min(.027f-y,.084f-Abs(x-.805f)-.87f*y);
                relief+=.002f*Ease(-.002f,.002f,insetPlate)
                        -.0013f*Dome(insetPlate,0,.0024f);
            }
            else if(m==5)
            {
                float slash=x-.635f-(y-.019f)*1.44f;
                relief+=.0055f*Ease(-.009f,.005f,slash);
                float line=Lerp(.573f,.37f,Ease(.18f,.423f,x));
                relief-=.0021f*Dome(v,line,.042f)*Ease(.52f,.30f,x);
                relief-=.0025f*Dome(y,.035f+(x-.722f)*.263f,.005f)*Ease(.71f,.82f,x);
            }
            else
            {
                float heel=Ease(.652f,.78f,x+1.3f*(y-.028f));
                float ridge=y-.026f-.003f*(x-.784f);
                relief+=heel*(.004f*Ease(-.006f,.004f,ridge)-.0024f*Dome(ridge,0,.004f));
                relief-=.0021f*Dome(v,.76f,.055f)*Ease(.75f,.84f,x);
                relief+=.0052f*Dome(x+.66f*(y-.092f),.465f,.068f)*Ease(.24f,.81f,v);
            }
            float inset=relief*Ease(0,.074f,w)*Ease(0,.12f,v)*Ease(1,.908f,v);
            return new Vector3(X,y,s.Center(x)+side*(r*w+inset));
        }

        static void Side(Shoe s,int sign)
        {
            void Panel(int nx,int ny,int material,int color,Func<float,float> start,Func<float,float> end,
                       float low,float high)
            {
                s.Grid(nx,ny,material,color,(u,t)=>{
                    float v=Lerp(low,high,t);
                    return Wall(s,sign,Lerp(start(v),end(v),u),v);
                });
            }
            // Recessed ledge under the upper, closing the join even at the rounded toe.
            s.Grid(240,1,Foam,s.Model==4?0x264497:s.Model==5?0x0C1728:0xB82026,(u,v)=>{
                var p=Wall(s,sign,u,1);
                p.z=Lerp(p.z,s.Center(u),v*.20f);
                p.y-=.006f*v;
                return p;
            });
            if(s.Model==4)
            {
                float Split(float v)=>.464f-.088f*Pow(Clamp01((v-.145f)/.855f),.68f);
                Panel(106,10,Ice,0x2747A2,t=>0,Split,0,Join);
                Panel(106,23,Foam,0x1940A4,t=>0,Split,Join,1);
                Panel(192,10,Rubber,0xDFDFDC,Split,t=>1,0,Join);
                Panel(192,23,Foam,0xECEBE6,Split,t=>1,Join,1);
            }
            else if(s.Model==5)
            {
                Panel(240,27,Foam,0x162C46,t=>0,t=>1,Join,1);
                Panel(46,10,Rubber,0x111520,t=>0,t=>.158f,0,Join);
                Panel(30,10,Rubber,0xF41E26,t=>.158f,t=>.292f,0,Join);
                Panel(38,10,Rubber,0x101622,t=>.292f,t=>.449f,0,Join);
                Panel(52,10,Carbon,0x1A1D20,t=>.449f,t=>.637f,0,Join);
                Panel(94,10,Rubber,0x101726,t=>.637f,t=>1,0,Join);
                // Carbon arch plate, with a shallow elliptical opening.
                s.Grid(56,12,Carbon,0x202126,(u,v)=>{
                    float x=.435f+.21f*u;
                    var p=Wall(s,sign,x,Join+.225f*Sqrt(Dome(x,.540f,.105f))*v);
                    p.z+=sign*.0012f*(1-v*.93f);
                    return p;
                });
            }
            else
            {
                Panel(240,25,Foam,0xEF1C2A,t=>0,t=>1,Join,1);
                Panel(144,15,Ice,0xF83C1C,t=>0,t=>.555f,0,Join);
                Panel(112,15,Rubber,0xD51123,t=>.555f,t=>1,0,Join);
            }
        }

        // Fade deflection over several ribs near a compound split. Adjacent
        // ribs use the same continuous map so their edges never cross.
        static void Treads(Shoe s,float from,float to,int count,int rgb,int part)
        {
            s.Grid(count*3,18,part,rgb,(u,v)=>Footprint(s,Lerp(from,to,u),2*v-1));
            for(int row=0;row<count;row++)
            {
                int n=row;
                s.Grid(5,18,part,rgb,(u,v)=>{
                    float h=Min(1,Min(u,1-u)*5)*Clamp01(18*Min(v,1-v));
                    float t=Clamp01((v*18-1)/16);
                    float bend=Abs(Repeat(7*t,1)-.5f)*2;
                    if(s.Model==5) bend=.34f*Sin(t*2*PI)+Dome(t,.39f,.112f)-.52f*Dome(t,.53f,.13f);
                    float f=(n+.06f+u*.88f)/count;
                    if(s.Model==6) bend=.6f*bend+.28f*Cos(t*6*PI+.8f*f*count);
                    float wave=.73f*bend*Clamp01(Min(f,1-f)*count*.38f);
                    float x=Lerp(from,to,f+wave/count);
                    float z=(2*t-1)*(.999f-h*.022f);
                    var p=Footprint(s,x,z);
                    p.y-=.007f*h;
                    return p;
                });
            }
        }

        public static void Build(Shoe s)
        {
            Side(s,-1);
            Side(s,1);
            if(s.Model==4)
            {
                Treads(s,0,.464f,27,0x234AB5,Ice);
                Treads(s,.464f,1,32,0xDDDCD7,Rubber);
            }
            else if(s.Model==5)
            {
                Treads(s,0,.158f,9,0x111723,Rubber);
                Treads(s,.158f,.292f,8,0xE91723,Rubber);
                Treads(s,.292f,.449f,9,0x111723,Rubber);
                s.Grid(32,14,Carbon,0x272933,(u,v)=>Footprint(s,Lerp(.449f,.637f,u),2*v-1));
                Treads(s,.637f,1,24,0x111723,Rubber);
            }
            else
            {
                Treads(s,0,.555f,32,0xFF421B,Ice);
                Treads(s,.555f,1,28,0xD31423,Rubber);
            }
        }
    }
}

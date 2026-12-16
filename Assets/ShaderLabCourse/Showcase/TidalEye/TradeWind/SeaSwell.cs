using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Metres and seconds. Keep this spectrum in sync with offshoreField
    // in Breakers.hlsl. Near the vessel the mesh retains every geometric frequency.
    internal static class SeaSwell
    {
        // Cascade contact points, in XZ. The four loggias, Twin Falls and the
        // overhead gardens each feed one of the outflow trains in Breakers.
        public static readonly Vector2[] Outfalls={
            new Vector2(-129.43f,13.5f),new Vector2(-130.81f,27.5f),
            new Vector2(-99.55f,20.5f),new Vector2(-102.04f,48.5f),
            new Vector2(12,-123.08f),new Vector2(-119.06f,80),
            new Vector2(-156.94f,99),new Vector2(-99.76f,135),
            new Vector2(-135.94f,164)
        };

        // Shared with eddyProfile in Breakers.hlsl. The central depression
        // crosses the waterline just inside the five-metre danger ring.
        public static float EddyHeight(float x,float z,Vector2 a,Vector2 b)
        {
            float Profile(Vector2 center)
            {
                float dx=x-center.x, dz=z-center.y;
                float r2=dx*dx+dz*dz;
                return 1.22f*(.044f*r2-1f)*Exp(-.032f*r2);
            }
            return Profile(a)+Profile(b);
        }

        public static float Height(float x, float z, float t, float storm)
            => Spectrum(x,z,t,storm,new Vector4(1,0,storm*.7f,0));

        static float Spectrum(float x,float z,float t,float storm,Vector4 breeze)
        {
            float curvature=.115f+.193f*storm;
            // Second harmonic steepens the crests and widens the troughs, with no DC bias.
            float Crest(float phase)
            {
                float s = Sin(phase);
                return s + curvature * (s * s - .5f);
            }

            // Weight fixed wave vectors by the changing wind. Rotating the
            // vectors themselves would teleport crests far from the origin.
            float weather=storm*(.8f+.28f*breeze.z);
            float rollers=storm*storm;
            float Cross(float u,float v)=>.62f+.49f*Clamp01(u*breeze.x+v*breeze.y);
            return (.321f+.56f*weather*Cross(.928f,.372f))*Crest(.227f*x+.091f*z-1.549f*t)
                 + (.184f+.29f*weather*Cross(.781f,-.625f))*Crest(.31f*x-.248f*z-1.973f*t)
                 + (.107f+.201f*weather*Cross(.258f,.966f))*Crest(.153f*x+.572f*z-2.41f*t)
                 + (.056f+.078f*weather*Cross(.881f,.474f))*Crest(.889f*x+.478f*z-3.146f*t)
                 + rollers*(.56f*Crest(.131f*x+.043f*z-1.163f*t)
                           +.29f*Crest(.164f*x-.027f*z-1.277f*t));
        }

        static float Ease(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
        static float Pulse(float d)=>d*Exp(-d*d);

        public static float Surface(float x,float z,float t,float storm,Vector4 breeze,Vector4 wave,Vector4 impact)
        {
            float canal=(1-Ease(10,26,Abs(x+115)))*Ease(-12,12,z)*(1-Ease(49,68,z));
            float harbour=(1-Ease(49,66,Abs(x+28)))*Ease(10,35,z)*(1-Ease(61,75,z));
            float h=Spectrum(x,z,t,storm,breeze)*(1-Max(.64f*canal,.56f*harbour*storm));
            float Radius(float a,float b)=>Sqrt((x-a)*(x-a)+(z-b)*(z-b));
            if(wave.w>0 && wave.z>=0)h+=.4f*wave.w*Pulse((Radius(wave.x,wave.y)-wave.z)*.38f);
            if(impact.w>0 && impact.z>=0 && impact.z<2.2f)
                h+=.73f*impact.w*(1-Ease(.22f,2.2f,impact.z))*Pulse((Radius(impact.x,impact.y)-impact.z*6)*.79f);
            foreach(var pool in Outfalls)
            {
                if(Abs(x-pool.x)>9 || Abs(z-pool.y)>9)continue;
                float r=Radius(pool.x,pool.y);
                h+=(1-Ease(1,9,r))*.126f*Sin(r*2.64f-t*6.23f);
            }
            return h;
        }
    }
}

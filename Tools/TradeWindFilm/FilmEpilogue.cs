using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // The film driver alone owns the shot initializers. No film setup is included in gameplay builds.
    internal sealed partial class Voyage
    {
        internal void SetFilmCourse(Vector2 position,Vector2 direction,float time,float sail)
        {
            Position=position;
            Heading=Atan2(direction.y,direction.x);
            Clock=time;
            Anchor();
            Canvas=Clamp01(sail);
            UpdateWind();
        }
    }

    // Six four-second shots. Each cut has a physical run-in so the bow is
    // already under sail and the foam, wind and ocean share the same clock.
    internal sealed class FilmEpilogue
    {
        int shot=-1;

        static void Approach(Voyage v,Vector2 mark,Vector2 direction,float lead,float clock,float sail=1)
        {
            v.SetFilmCourse(mark-direction.normalized*lead,direction,clock-3,sail);
            for(int i=0;i<90;i++) v.Advance(1/30f,0,0,false);
        }

        static void Cut(int index,Voyage v)
        {
            switch(index)
            {
                case 0:
                    // Follow the axis of the fossil jaw, between its rock piers.
                    Approach(v,v.Stamps[1],new Vector2(91,42),55,39);
                    break;
                case 1:
                    // Westbound on the northern lip of the falls.
                    Approach(v,v.Stamps[2],Vector2.left,33,50);
                    break;
                case 2:
                    // Tangent to the windmill island's western shoal.
                    Approach(v,v.Stamps[3],new Vector2(-31,-19),37,62);
                    break;
                case 3:
                    Approach(v,v.Stamps[4],new Vector2(21,-33),44,77);
                    break;
                case 4:
                    // The fourth whale breaches at 89.03. The eighth pod starts
                    // at 87.5. Half sail puts both runs on the sunlit side.
                    Approach(v,new Vector2(-63,-71),new Vector2(7,-4),19,87.03f,.742f);
                    break;
                default:
                    Approach(v,new Vector2(-16,-2),Vector2.right,20,98);
                    break;
            }
        }

        public void Frame(float t,float dt,Voyage v,out float orbit,out float elevation,
                          out float distance,out float dusk,out float night,out bool hud)
        {
            int index=Clamp(FloorToInt((t+.0001f)/4f),0,5);
            if(index!=shot) { Cut(index,v); shot=index; }
            float u=Clamp01((t-4*index)*.25f);
            // Carry some camera velocity through the edits.
            float f=Lerp(u,SmoothStep(0,1,u),.63f);
            float helm=0;
            hud=false;
            dusk=SmoothStep(0,1,InverseLerp(7.7f,14.9f,t));
            night=SmoothStep(0,1,InverseLerp(19.48f,21.3f,t));
            dusk*=1-night;
            switch(index)
            {
                case 0:
                    orbit=Lerp(31,9,f);
                    elevation=Lerp(-.74f,5.3f,f);
                    distance=Lerp(98,33,f);
                    break;
                case 1:
                    orbit=Lerp(87,137,f);
                    elevation=Lerp(7.2f,-2.4f,f);
                    distance=Lerp(41,31.4f,f);
                    break;
                case 2:
                    orbit=Lerp(23,52,f);
                    elevation=Lerp(57,16,f);
                    distance=Lerp(131,83,f);
                    helm=.28f*SmoothStep(0,1,InverseLerp(.58f,.92f,u));
                    break;
                case 3:
                    orbit=Lerp(136,82,f);
                    elevation=Lerp(-1.1f,-3.5f,f);
                    distance=Lerp(112,42,f);
                    break;
                case 4:
                    orbit=Lerp(62,89,f);
                    elevation=Lerp(6.7f,-1.8f,f);
                    distance=Lerp(37,29.6f,f);
                    break;
                default:
                    orbit=Lerp(43,58,f);
                    elevation=Lerp(1.65f,.45f,f);
                    distance=Lerp(46,106,f);
                    break;
            }
            v.Advance(dt,0,helm,false);
        }
    }
}

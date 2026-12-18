using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // A tethered observation camera. The hull and the course remain on the surface.
    internal sealed class ReefView
    {
        public bool Diving {get;private set;}
        public bool MorningStart;
        public float Travel {get;private set;}
        public float Wet {get;private set;}
        public float Azimuth,Elevation,Depth=2.87f;
        public bool Engaged => Diving || Travel>0;

        public void Toggle()
        {
            Diving=!Diving;
            if(Diving && Travel==0){Azimuth=Elevation=0; Depth=2.87f;}
        }
        public void Surface(bool snap=false)
        {
            Diving=false;
            if(snap)Travel=Wet=0;
        }
        public void Advance(float dt)
        {
            Travel=MoveTowards(Travel,Diving?1:0,dt*.39f);
            if(Travel<=0)Wet=0;
        }
        public void Aim(Vector3 delta,float wheel)
        {
            Azimuth+=151*delta.x;
            Elevation=Clamp(Elevation+94*delta.y,-58,69);
            Depth=Clamp(Depth-.27f*wheel,.36f,3.31f);
        }
        public void Dive(Voyage voyage,float aspect,Vector4 wave,ref V eye,ref Quaternion aim,ref float fov)
        {
            if(!Engaged){Wet=0;return;}
            float t=voyage.Clock;
            V bow=new V(voyage.Forward.x,0,voyage.Forward.y);
            V right=V.Cross(V.up,bow);
            V hull=new V(voyage.Position.x,0,voyage.Position.y);
            float u=SmoothStep(0,1,Travel);
            float below=SmoothStep(0,1,InverseLerp(.28f,1,Travel));
            V near=hull-6.14f*bow+right*(4.16f+.122f*Sin(t*.49f));
            near.y=-Depth+.078f*Sin(t*.86f);
            var level=Quaternion.LookRotation(bow-.31f*right,V.up);
            var target=level*Quaternion.Euler(8.1f-Elevation+.47f*Sin(.54f*t),Azimuth,.63f*Sin(.57f*t));
            var skimming=Quaternion.LookRotation(bow-.41f*right-.32f*V.up);
            float down=SmoothStep(0,1,InverseLerp(.08f,.64f,Travel));
            float height=Lerp(eye.y,1.63f,down);
            // Complete the approach above the floating bell flowers, then descend.
            eye=V.Lerp(eye,near,SmoothStep(0,1,Travel*1.87f));
            eye+=(bow*.75f-right*1.18f)*Pow(Sin(PI*Travel),4);
            eye.y=Lerp(height,near.y,below);
            aim=Quaternion.Slerp(Quaternion.Slerp(aim,skimming,SmoothStep(0,1,Travel*2)),target,below);
            fov=Lerp(fov,Clamp(64*Max(1,1.25f/aspect),60,97),u);
            var weather=voyage.Weather;
            float y=SeaSwell.Surface(eye.x,eye.z,t,weather.Storm,
                new Vector4(voyage.Wind.x,voyage.Wind.y,weather.Gust,weather.Bolt),wave,voyage.Contact);
            Wet=SmoothStep(0,1,InverseLerp(-.17f,.22f,y-eye.y));
        }
    }
}

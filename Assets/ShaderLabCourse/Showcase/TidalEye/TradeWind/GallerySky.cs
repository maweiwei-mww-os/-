using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // One world clock drives the light disc, the sea reflection, cloth, thunder
    // and the two cloud layers, including when stillTime is scrubbed in Edit mode.
    internal sealed class GallerySky
    {
        public Vector4 Squall, Breeze, Vista, Disk;
        public int LightMode,WeatherMode;
        public bool Helm, MorningStart;
        float bearing;
        Vector3 climate;
        Vector2 hour;
        bool ready;
        static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));

        public void Evaluate(float t,float dt,Vector3 facing,bool instant)
        {
            float u=Repeat(Helm?(MorningStart?4:86)+t*.48f:t,120);
            Vector2 light=new Vector2(.17f+.83f*Ease(32,57,u)-Ease(67,83,u)+.17f*Ease(106,120,u),
                Ease(69,87,u)-Ease(101,118,u));
            if(LightMode==1)light=Vector2.zero;
            if(LightMode==2)light=Vector2.right;
            if(LightMode==3)light=Vector2.up;
            float front=Ease(72,81,u)*(1-Ease(86,94,u));
            float mist=Ease(12,20,u)*(1-Ease(20,31,u));
            Vector3 air=new Vector3(.045f+.89f*front,front*.94f,.04f+mist*.17f+front*.34f);
            if(WeatherMode==1)air=new Vector3(.01f,0,0);
            if(WeatherMode==2)air=new Vector3(.13f,0,.79f);
            if(WeatherMode==3)air=new Vector3(.56f,.81f,.14f);
            if(WeatherMode==4)air=new Vector3(1,1,.28f);
            if(instant || !ready){climate=air;hour=light;ready=true;}
            else
            {
                climate=Vector3.MoveTowards(climate,air,dt*.62f);
                hour=Vector2.MoveTowards(hour,light,dt*.48f);
            }
            float angle=.32f+.42f*Sin(t*.154f)+climate.x*.33f*Cos(t*.73f);
            float gust=climate.x*(.69f+.17f*Sin(t*1.32f)+.14f*Cos(t*2.62f));
            float strike=Clamp01(1-Repeat(t+1,7.44f)*2.7f)*Ease(.64f,.94f,climate.x);
            if(strike>0 && (instant || Squall.w<=0))bearing=Atan2(facing.z,facing.x)+.21f;
            Squall=new Vector4(climate.x,climate.y,climate.z,strike);
            Breeze=new Vector4(Cos(angle),Sin(angle),gust,bearing);
            Vista=new Vector4(hour.y,hour.x,1-hour.y,0);
            float az=.27f+PI*Ease(42,64,u)+PI*Ease(69,91,u)-.86f*Ease(91,99,u)*(1-Ease(108,119,u));
            // Keep an illuminated rim clear of the northern crags at dusk.
            if(Helm)az=.43f+.055f*Sin(t*.038f)+.539f*hour.y;
            float vertical=.355f-.207f*hour.x-(Helm?.147f:.077f)*hour.y;
            var d=new Vector3(Sin(az),vertical,Cos(az)).normalized;
            Disk=new Vector4(d.x,d.y,d.z,0);
        }
        public void Apply(MaterialPropertyBlock block)
        {
            block.SetVector("_Vista",Vista);
            block.SetVector("_Disk",Disk);
            block.SetVector("_Squall",Squall);
            block.SetVector("_Breeze",Breeze);
        }
    }
}

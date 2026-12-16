using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // All forcing evolves on ship time. Opening the chart stops rain, thunder and drift together.
    internal sealed class SeaWeather
    {
        static readonly string[] Names={"随海况","晴朗","海雾","骤雨","雷暴"};
        public int Mode { get; private set; }
        public float Storm {get; private set;}
        public float Rain {get; private set;}
        public float Mist {get; private set;}
        public float Gust {get; private set;}
        public float Flash {get; private set;}
        public float DirectionOffset {get; private set;}
        public float Bolt {get; private set;}
        public float Look=0;
        public string Name => Storm>.71f?"雷暴":Rain>.22f?"骤雨":Mist>.36f?"海雾":Storm>.26f?"起风":"晴朗";
        public string Label => Mode==0?"自动 · "+Name:Names[Mode];
        float next=3.7f, elapsed;

        public void Select(int mode)=>Mode=Clamp(mode,0,Names.Length-1);
        public void Cycle() => Mode=(Mode+1)%Names.Length;

        public void Reset()
        {
            Flash=Storm=Rain=Mist=Gust=DirectionOffset=elapsed=0;
            next=3.7f;
        }

        public void Step(float dt,float t,Vector2 position,Lifeline route,bool current=false)
        {
            // The front travels east. A fast boat can sail across its trailing edge.
            float a=.046f*t-.0105f*position.x+.005f*position.y-1.74f;
            float cloud=SmoothStep(0,1,InverseLerp(-.45f,.92f,Sin(a)));
            float fog=SmoothStep(0,1,InverseLerp(.32f,.96f,Cos(a)));
            Vector3 target=new Vector3(.09f+.88f*cloud,Clamp01((cloud-.31f)*1.55f),fog*.79f+.23f*cloud);
            if(Mode==1) target=new Vector3(.045f,0,0);
            if(Mode==2) target=new Vector3(.16f,.02f,.98f);
            if(Mode==3) target=new Vector3(.49f,.81f,.19f);
            if(Mode==4) target=new Vector3(1,1,.41f);
            if(route.Resident)
            {
                if(Mode==0 && route.Phase==RescueStep.Home)
                {
                    float front=SmoothStep(0,1,Clamp01(route.Time/4.8f));
                    target=Vector3.Lerp(target,new Vector3(.88f,.81f,.25f),front);
                }
                else if(Mode==0 && route.Won && route.Age<22)target=new Vector3(.11f,0,.07f);
            }
            else if(route.Active)
            {
                if(route.Phase==RescueStep.Listen) target=new Vector3(.27f,.08f,.91f);
                else if(route.Phase==RescueStep.Home) target=new Vector3(.94f,.89f,.27f);
                else if(route.Won) target=new Vector3(.08f,0,.05f);
                else target=new Vector3(1,1,.35f);
            }
            if(current && Mode==0)target=new Vector3(.17f,0,.095f);
            float response=Mode!=0?.78f:route.Active?.52f:.34f;
            Storm=MoveTowards(Storm,target.x,dt*response);
            Mist=MoveTowards(Mist,target.z,dt*response);
            Rain=MoveTowards(Rain,target.y,dt*response);
            Gust=Storm*(.55f+.27f*Sin(t*1.51f+position.y*.017f)+.18f*Sin(t*3.11f));
            DirectionOffset=Storm*(.44f*Sin(.75f*t)+.29f*Cos(1.61f*t));
            Flash=Max(0,Flash-dt*2.8f);
            if(Storm<.64f){elapsed=0;return;}
            elapsed+=dt;
            if(elapsed>=next)
            {
                elapsed=0;
                next=5.2f+2.1f*Sin(t*1.47f);
                Flash=1;
                Bolt=Look+.22f*(Cos(t)>0?1:-1);
            }
        }
    }
}

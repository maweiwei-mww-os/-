using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Seconds, independent of the distance-based foot cycle. These short, interruptible
    // clips pose the upper body before and after the actual change of velocity.
    internal sealed class CourierMotion
    {
        static readonly Vector2[] StartKeys={
            new Vector2(0,0),new Vector2(.083f,.94f),new Vector2(.145f,1),new Vector2(.38f,0)};
        static readonly Vector2[] BrakeKeys={
            new Vector2(0,0),new Vector2(.103f,.74f),new Vector2(.197f,1),new Vector2(.39f,.18f),new Vector2(.56f,0)};
        static readonly Vector2[] PivotKeys={
            new Vector2(0,0),new Vector2(.075f,.91f),new Vector2(.14f,1),new Vector2(.28f,.51f),new Vector2(.44f,0)};
        // Look at the board, bring a glove up to the visor, then flick the board
        // into a spin. The hand leads the response instead of moving in unison.
        static readonly Vector2[] WatchKeys={
            new Vector2(0,0),new Vector2(.4f,1),new Vector2(1.62f,1),new Vector2(2.04f,.84f),new Vector2(2.57f,0)};
        static readonly Vector2[] GloveKeys={
            new Vector2(0,0),new Vector2(.21f,0),new Vector2(.53f,1),new Vector2(.82f,.92f),
            new Vector2(1.02f,1),new Vector2(1.28f,0)};
        static readonly Vector2[] FlickKeys={
            new Vector2(0,0),new Vector2(1.02f,0),new Vector2(1.29f,1),new Vector2(1.48f,.81f),
            new Vector2(1.88f,.25f),new Vector2(2.15f,0)};
        static readonly Vector2[] BoardKeys={
            new Vector2(0,0),new Vector2(.33f,0),new Vector2(.89f,.56f),new Vector2(1.22f,.43f),
            new Vector2(1.56f,1),new Vector2(1.84f,.78f),new Vector2(2.05f,.83f),new Vector2(2.49f,0)};
        static float Sample(Vector2[] keys,float t)
        {
            for(int i=1;i<keys.Length;i++)
            {
                var a=keys[i-1];var b=keys[i];
                if(t<=b.x)return SmoothStep(a.y,b.y,(t-a.x)/(b.x-a.x));
            }
            return keys[keys.Length-1].y;
        }
        float start,brake,pivot,rest,gesture,blend,brakePower;
        bool input,fast;
        public float Start=>Sample(StartKeys,start);
        public float Brake=>Sample(BrakeKeys,brake)*brakePower;
        public float Pivot=>Sample(PivotKeys,pivot);
        public float Idle=>Sample(WatchKeys,gesture)*blend;
        public float Glove=>Sample(GloveKeys,gesture)*blend;
        public float Flick=>Sample(FlickKeys,gesture)*blend;
        public float Float=>Sample(BoardKeys,gesture)*blend;
        public float Spin=>SmoothStep(0,360,(gesture-1.26f)/.63f);
        public float Flash=>blend*SmoothStep(0,1,(gesture-1.24f)*13)*SmoothStep(0,1,(1.74f-gesture)*2.4f);
        public float Recovery=>brakePower*SmoothStep(0,1,(brake-.21f)*6)*SmoothStep(0,1,(.65f-brake)*4);
        public float Side {get;private set;}
        public float Lead {get;private set;}
        public float TargetYaw {get;private set;}
        public bool Turning=>pivot<.44f;
        public void Reset()
        {
            start=brake=pivot=5;
            rest=gesture=blend=brakePower=0;
            Side=Lead=1;input=fast=false;
        }
        public void Tick(float dt,SunRun r,float x,float z,bool sprint)
        {
            start+=dt;brake+=dt;pivot+=dt;
            bool held=x*x+z*z>.01f;
            bool free=!r.Air && r.CallAge>1.04f;
            if(held && free)
            {
                float heading=Atan2(x,z)*Rad2Deg;
                float turn=DeltaAngle(r.WalkYaw,heading);
                // Until the old velocity has been braked out, it points in the
                // wrong direction. Steer the turn by intent throughout the clip.
                if(Turning)TargetYaw=heading;
                else if(Abs(turn)>121 && pivot>.46f && r.StridePower>.15f)
                {
                    Side=Sign(turn);TargetYaw=r.WalkYaw+turn;
                    pivot=0;
                    start=brake=5;
                }
                else if(!input || (sprint && !fast))
                {
                    start=0;brake=5;
                }
            }
            if(!held && input && free && r.StridePower>.1f && !Turning)
            {
                Lead=Cos(r.StridePhase+1.15f*r.StridePower)<0?-1:1;
                brakePower=Lerp(.38f,1,r.Running);
                brake=0;start=5;
            }
            if(!free)
            {
                // Relinquish the pose to the jump or the flower interaction.
                start+=dt*3;brake+=dt*4;pivot+=dt*4;
            }
            bool waiting=free && !held && r.StridePower<.01f && !r.Charged;
            if(waiting)
            {
                rest+=dt;
                if(rest>2.8f)
                {
                    gesture=rest-2.8f;blend=1;
                    if(gesture>2.6f){rest=-4.1f;blend=0;}
                }
            }
            else rest=0;
            if(rest<2.8f)blend=MoveTowards(blend,0,dt*7.8f);
            input=held;fast=sprint;
        }
    }
}

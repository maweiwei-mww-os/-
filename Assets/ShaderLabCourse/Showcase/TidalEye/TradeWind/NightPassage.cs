using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // A lookout off the south coast. The arc and the spray use one clock so
    // freezing time or changing the lens cannot detach the splash from the body.
    internal sealed class NightPassage : System.IDisposable
    {
        public const float Period=20;
        static readonly V Origin=new V(-62,0,-79);
        readonly Mesh whale=SongWhale.Build(),spray=BreachSpray.Build();
        readonly WhaleSong voice;
        readonly Vector4[] rings=new Vector4[5];
        Matrix4x4 body;
        Vector4 signal;
        int shot,ripple;
        V press;
        public V Ship {get;private set;}
        public V Velocity {get;private set;}
        public NightPassage(Transform parent,bool audio)
        {
            if(audio)voice=new WhaleSong(parent);
        }
        public bool ToggleMusic(float time)=>voice!=null && voice.Toggle(time);
        public void Sound(float time,float volume,bool paused)=>voice?.Tick(time,volume*.25f,paused);
        static float Fade(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
        static V Course(float t)
        {
            float angle=(t-7.5f)*(2*PI/Period);
            return Origin+new V(-21.6f+12.6f*Sin(angle),0,-10.5f+6.4f*Cos(angle));
        }

        internal static Matrix4x4 Arc(float t)
        {
            float u=t-7.5f;
            // Lift, roll and recover. Pitch follows the tangent more slowly
            // than a rigid body so the peduncle can finish its kick.
            float pitch=.76f*Atan2(-2.1f*u,6.3f)*Rad2Deg;
            float roll=17*Cos(u*.64f)-4;
            var pivot=new V(6.3f*u,12.6f-1.05f*u*u,0);
            return Matrix4x4.TRS(pivot,Quaternion.AngleAxis(pitch,V.forward)*Quaternion.AngleAxis(roll,V.right),V.one);
        }

        public void Pose(float time,GallerySky sky,Vector4[] wake)
        {
            float t=Repeat(time,Period);
            float choir=Fade(1,5.8f,t)*(1-Fade(10,17,t));
            signal=new Vector4(1,t,choir,time);
            body=Matrix4x4.Translate(Origin)*Arc(t);
            sky.Disk=new V(.314f,.32f,1).normalized;
            Ship=Course(time);
            Velocity=(Course(time+.04f)-Course(time-.04f))/.08f;
            for(int i=0;i<wake.Length;i++)
            {
                float past=time-.408f*i;
                V p=Course(past);
                wake[i]=new Vector4(p.x,p.z,.77f,past);
            }
            void Pulse(int index,float x,float age,float strength)
            {
                float power=Fade(0,.52f,age)*(1-Fade(1.45f,7.6f,age));
                rings[index]=new Vector4(Origin.x+x,Origin.z,age*5.2f+2.1f,power*strength);
            }
            Pulse(0,-22.7f,t-2.68f,1.12f);
            Pulse(1,23.8f,t-9.7f,1.52f);
            for(int i=2;i<rings.Length;i++)
                if(rings[i].w>0)rings[i].w=1-Fade(1.3f,4.8f,time-rings[i].z);
        }

        public void Bind(MaterialPropertyBlock block)
        {
            block.SetVector("_Leap",new Vector4(Origin.x,Origin.z,0,0));
            block.SetVector("_Song",signal);
            block.SetVectorArray("_SongRings",rings);
        }

        // Same ring profile as offshoreField. The boat heaves and rolls as
        // the wave reaches its keel, including ripples placed by the player.
        public float Surge(float x,float z)
        {
            float h=0;
            for(int i=0;i<rings.Length;i++)
            {
                var ring=rings[i];
                if(ring.w<=0)continue;
                float dx=x-ring.x,dz=z-ring.y;
                float radius=i<2?ring.z:(signal.w-ring.z)*4.5f+.65f;
                float d=(Sqrt(dx*dx+dz*dz)-radius)*(i<2?.63f:1.15f);
                h+=d*Exp(-d*d)*ring.w*(i<2?1.24f:.59f);
            }
            return h;
        }

        public void DrawBody(CommandBuffer cmd,Material art,MaterialPropertyBlock block,int pass)
        {
            if(signal.y<2 || signal.y>13.3f)return;
            cmd.DrawMesh(whale,body,art,0,pass==0?23:pass==1?24:25,block);
        }

        public void Spray(CommandBuffer cmd,Material art,MaterialPropertyBlock block)
        {
            if(signal.y>2.4f && signal.y<15.7f)
                cmd.DrawMesh(spray,Matrix4x4.identity,art,0,26,block);
        }

        public void Frame(GalleryFlight flight,float clock)
        {
            float t=Repeat(clock,Period);
            float lift=Fade(1.75f,6.87f,t)*(1-Fade(8.62f,12.97f,t));
            float a=2*PI*(t-7.5f)/Period;
            float slide=Sin(a);
            V eye=Origin+new V(14*slide-4,5.5f-1.32f*lift+3.1f*Fade(11,15,t)*(1-Fade(15,19,t)),-51+10.8f*lift);
            float x=15.8f*slide-1.4f;
            var focus=Origin+new V(x-3.1f*lift,7.45f+2.35f*lift,0);
            if(shot==0)flight.Follow(eye,focus,50-3.8f*lift);
            else if(shot==1)
            {
                var side=Origin+new V(20*slide+15,2.4f+1.8f*lift,-19);
                flight.Follow(side,Origin+new V(21*slide+2,2.7f+8.9f*lift,0),54);
            }
            else flight.Follow(Origin+new V(-18+26*slide,48,-28+9*Cos(a)),Origin+new V(x*.66f,2+lift*5,-4),51);
        }

        public void ChangeLens(GalleryFlight flight)=>shot=flight.Free?0:(shot+1)%3;

        public void Navigate(GalleryFlight flight,ref float clock,ref bool hold,float dt,float aspect)
        {
            if(Input.GetKeyDown(KeyCode.R))
            {
                clock=0;hold=false;shot=0;
                System.Array.Clear(rings,0,rings.Length);
                Frame(flight,clock);
            }
            if(Input.GetKeyDown(KeyCode.C))
            {
                ChangeLens(flight);
                Frame(flight,clock);
            }
            flight.Control(clock,dt,true,true);
            if(!flight.Free)Frame(flight,clock);
            if(Input.GetMouseButtonDown(0))press=Input.mousePosition;
            if(!hold && Input.GetMouseButtonUp(0) && (Input.mousePosition-press).sqrMagnitude<25)
                Ping(flight,new Vector2(press.x/Screen.width,press.y/Screen.height),aspect,clock);
        }

        internal bool Ping(GalleryFlight flight,Vector2 uv,float aspect,float time)
        {
            float fov=Clamp(flight.Lens*Max(1,1.21f/aspect),20,100);
            float lens=Tan(fov*Deg2Rad*.5f);
            var dir=flight.Look*new V((2*uv.x-1)*lens*aspect,(2*uv.y-1)*lens,1);
            var eye=flight.Eye;
            if(dir.y>=-.008f)return false;
            float d=-eye.y/dir.y;
            if(d>145)return false;
            // Refine the hit against the moving sea rather than a flat plane.
            V hit=eye+d*dir;
            for(int j=0;j<3;j++)
            {
                float h=GalleryWorld.Water(hit.x,hit.z,time,.01f)+Surge(hit.x,hit.z);
                hit=eye+dir*((h-eye.y)/dir.y);
            }
            rings[2+ripple]=new Vector4(hit.x,hit.z,time,1);
            ripple=(ripple+1)%3;
            return true;
        }

        public void Dispose()
        {
            voice?.Dispose();
            foreach(var m in new[]{whale,spray})
                if(Application.isPlaying)Object.Destroy(m);else Object.DestroyImmediate(m);
        }
    }
}

using System.Threading.Tasks;
using UnityEngine;
using static System.Math;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // The observer clock owns this stereo stem. Synthesis uses no Unity APIs
    // so the first breach can be prepared without blocking camera movement.
    internal sealed class WhaleSong : System.IDisposable
    {
        public const int SampleRate=24000;
        const int Frames=20*SampleRate;
        const double Step=2*PI/SampleRate;
        readonly GameObject bus;
        readonly AudioSource source;
        Task<float[]> pending;
        AudioClip clip;
        bool playing,requested;
        float startTime;

        public WhaleSong(Transform parent)
        {
            bus=new GameObject("Trade Wind / whale song"){hideFlags=HideFlags.HideAndDontSave};
            bus.transform.SetParent(parent,false);
            source=bus.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=0;
            source.loop=false;
            source.volume=0;
            source.priority=48;
        }

        public bool Toggle(float time)
        {
            if(requested){Stop();return false;}
            if(!clip && pending==null)pending=Task.Run(Render);
            startTime=time;
            requested=true;
            return true;
        }

        void Stop()
        {
            source.Stop();
            requested=playing=false;
        }

        public void Tick(float time,float volume,bool paused)
        {
            if(!bus || !requested)return;
            float elapsed=time-startTime;
            if(volume<=0 || elapsed<0 || elapsed>=NightPassage.Period)
            {
                Stop();
                return;
            }
            if(paused)
            {
                if(playing)source.Stop();
                playing=false;
                return;
            }
            if(pending!=null)
            {
                if(!pending.IsCompleted)return;
                if(pending.IsFaulted){Debug.LogException(pending.Exception);pending=null;Stop();return;}
                clip=AudioClip.Create("Night passage / sounding",Frames,2,SampleRate,false);
                clip.hideFlags=HideFlags.HideAndDontSave;
                clip.SetData(pending.Result,0);
                pending=null;
                source.clip=clip;
            }
            if(!clip)return;
            int cursor=Min((int)(elapsed*SampleRate),Frames-1);
            int error=Abs(cursor-source.timeSamples);
            if(playing && !source.isPlaying){Stop();return;}
            if(!playing || error>SampleRate/5)
            {
                source.volume=0;
                source.timeSamples=cursor;
                if(!playing)source.Play();
                playing=true;
            }
            source.volume=Mathf.MoveTowards(source.volume,Mathf.Clamp01(volume),Time.unscaledDeltaTime*5);
        }

        public void Dispose()
        {
            pending=null;
            if(source){source.Stop();source.clip=null;}
            Release(clip);
            Release(bus);
        }

        static void Release(Object asset)
        {
            if(!asset)return;
            if(Application.isPlaying)Object.Destroy(asset);
            else Object.DestroyImmediate(asset);
        }

        // Interleaved stereo, prior to the player's volume control. Keep the
        // offline take and the runtime clip sample-identical.
        public static float[] Render()
        {
            var pcm=new float[Frames*2];
            var random=new System.Random(8245);
            // Two different registers answer across the bay, gliding through
            // the same A and D as the existing strings and glass floats.
            Call(pcm,random,.04,3.4,58,74,55,.54,.16,-.45,-.3);
            Call(pcm,random,.99,2.4,168,220,151,.37,.061,.56,.31);
            // Starts match the eight spray launches in BreachSpray.Build.
            // Vary the size and pitch as the contact moves from head to fluke.
            Splash(pcm,random,2.84,-.16,.50,2.28);
            Splash(pcm,random,3.68,-.29,.78,3.55);
            Splash(pcm,random,4.62,-.38,.39,2.17);
            Splash(pcm,random,5.21,-.49,.31,2.43);
            Call(pcm,random,3.81,2.36,88,111,78,.33,.13,-.32,-.16);
            Call(pcm,random,5.01,4.27,117,220,137,.62,.24,-.25,.21);
            Call(pcm,random,7.58,2.14,279,329,212,.27,.069,-.56,-.28);
            Call(pcm,random,8.89,2.27,162,186,78,.28,.14,.14,.37);
            Splash(pcm,random,9.83,.45,.70,3.56);
            Splash(pcm,random,10.74,.32,1.01,4.94);
            Splash(pcm,random,11.63,.22,.56,2.77);
            Splash(pcm,random,12.18,.15,.45,3.59);
            Call(pcm,random,14.61,3.24,64,110,68,.47,.15,.52,.32);
            Call(pcm,random,16.29,2.67,170,147,97,.64,.085,-.41,-.64);
            Reverberate(pcm);
            return pcm;
        }

        static double Ease(double t)
        {
            t=Max(0,Min(1,t));
            return t*t*(3-2*t);
        }

        // A slow vocal fold sweeps between three notes. Breath roughens the
        // upper partials while the lower voice stays nearly sinusoidal.
        static void Call(float[] pcm,System.Random rng,double start,double length,
            double from,double crest,double to,double bend,double gain,double left,double right)
        {
            int at=(int)(start*SampleRate),n=Min(Frames-at,(int)(length*SampleRate));
            double phase=0,breath=0,angle=rng.NextDouble()*2*PI;
            for(int i=0;i<n;i++)
            {
                double t=i/(double)SampleRate,u=i/(double)n;
                double hz=from+(crest-from)*Ease(u/bend)+(to-crest)*Ease((u-bend)/(1-bend));
                breath+=.069*(2*rng.NextDouble()-1-breath);
                double flutter=Sin(13*t+angle+1.6*Sin(4.1*t));
                double air=1+.105*flutter+.18*Sin(5*t+angle);
                phase+=Step*hz*(1+.012*flutter+.024*Sin(7.3*t)+.08*breath);
                double p=phase+.29*Sin(phase+.5*flutter)+.13*breath;
                double voice=Sin(p)+(.23+.25*air)*Sin(2*p-.12)+.19*Sin(3*p)+.086*Sin(4*p);
                double sound=voice*air*gain*Ease(u/.29)*Ease((1-u)/.43);
                double pan=left+(right-left)*Ease(u);
                pcm[2*(at+i)]+=(float)(sound*(1-pan));
                pcm[2*(at+i)+1]+=(float)(sound*(1+pan));
            }
        }

        // Coherent pressure wave underneath two independent fans of spray.
        static void Splash(float[] pcm,System.Random rng,double start,double pan,double gain,double length)
        {
            int at=(int)(start*SampleRate),n=Min(Frames-at,(int)(length*SampleRate));
            for(int ear=0;ear<2;ear++)
            {
                double low=0,sub=0,mid=0,high=0,phase=0;
                double side=1+(ear==0?-pan:pan);
                for(int i=0;i<n;i++)
                {
                    double t=i/(double)SampleRate;
                    double x=rng.NextDouble()*2-1;
                    low+=.035*(x-low);
                    sub+=.008*(low-sub);
                    mid+=.18*(x-mid);
                    high+=.72*(x-high);
                    phase+=Step*(69-29*gain+(38+42*gain)*Exp(-8*t));
                    double thud=(.22*gain*Sin(phase)+1.67*(low-sub))*Exp(-3.8*t);
                    double foam=(.47*(mid-low)+.145*(high-mid))*Ease(t/.24)*Exp(-3.1*t/length);
                    double surf=thud+foam*(1+.19*Sin(15*t)+.12*Sin(32*t+ear));
                    pcm[2*(at+i)+ear]+=(float)(surf*side*gain*Ease(t/.034)*Ease((length-t)/.93));
                }
            }
        }

        // Four uneven, damped reflection paths. A normalized Hadamard mix
        // spreads each return between both ears and keeps feedback bounded.
        static void Reverberate(float[] pcm)
        {
            var delay=new float[4][] {new float[1453],new float[2281],new float[3109],new float[4591]};
            var tail=new float[4];
            float dcL=0,dcR=0;
            for(int i=0;i<Frames;i++)
            {
                for(int k=0;k<4;k++)
                    tail[k]+=.27f*(delay[k][i%delay[k].Length]-tail[k]);
                float a=tail[0]+tail[1],b=tail[0]-tail[1],c=tail[2]+tail[3],d=tail[2]-tail[3];
                float l=pcm[2*i],r=pcm[2*i+1];
                delay[0][i%delay[0].Length]=l+.37f*(a+c);
                delay[1][i%delay[1].Length]=r+.37f*(b+d);
                delay[2][i%delay[2].Length]=r+.37f*(a-c);
                delay[3][i%delay[3].Length]=l+.37f*(b-d);
                float fade=(float)Ease((Frames-i-1)/(double)SampleRate);
                l=Limit(l+.216f*(tail[0]+tail[2]));
                r=Limit(r+.216f*(tail[1]+tail[3]));
                dcL+=.003f*(l-dcL);
                dcR+=.003f*(r-dcR);
                pcm[2*i]=(l-dcL)*fade;
                pcm[2*i+1]=(r-dcR)*fade;
            }
        }

        static float Limit(float x)=>x/(1+.48f*x*x);
    }
}

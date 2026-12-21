using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Non-streaming clips. The mixer only changes gains and playback speeds.
    // All audio data and Unity objects belong to this one voyage.
    internal sealed partial class SeaSound : System.IDisposable
    {
        const int Rate=16000;
        enum Layer { Swell, Wind, Rain, Thunder, Timber }
        readonly GameObject bus;
        readonly AudioSource swell,wind,rainfall,thunder,signals;
        readonly System.Collections.Generic.List<AudioClip> clips=new System.Collections.Generic.List<AudioClip>(22);
        readonly AudioClip[] cues=new AudioClip[8];
        readonly float[] cooldown=new float[8];
        readonly System.Random weather=new System.Random(9047);
        float clock,delay=-1,thunderLock;
        bool playing,lit,disposed,onLand;

        public SeaSound(Transform parent)
        {
            bus=new GameObject("Trade Wind / open sea"){hideFlags=HideFlags.HideAndDontSave};
            bus.transform.SetParent(parent,false);
            swell=Voice(Bed(Layer.Swell,7.13f),true);
            wind=Voice(Bed(Layer.Wind,5.87f),true);
            rainfall=Voice(Bed(Layer.Rain,4.09f),true);
            thunder=Voice(Bed(Layer.Thunder,3.75f),false);
            signals=Voice(null,false);
            cues[1]=Chime("Sounding",true,880);
            cues[2]=Chime("Aboard",false,587.33f,880);
            cues[3]=Bed(Layer.Timber,.43f);
            cues[4]=Chime("Safe passage",false,293.66f,440,587.33f,739.99f,1174.66f);
            cues[5]=Chime("Cast off",false,293.66f,440);
            cues[6]=Chime("Silk tide",false,440,659.25f,880,987.77f,1318.51f);
            cues[7]=Chime("First flight",false,146.83f,220,293.66f,369.99f,440,587.33f,880,1108.73f,1318.51f,1760);
        }

        AudioSource Voice(AudioClip clip,bool loop)
        {
            var source=bus.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=0;
            source.priority=loop?136:44;
            source.clip=clip;
            source.loop=loop;
            source.volume=loop?0:1;
            return source;
        }

        AudioClip Bake(string label,float[] data,int channels)
        {
            var clip=AudioClip.Create("Offshore / "+label,data.Length/channels,channels,Rate,false);
            clip.hideFlags=HideFlags.HideAndDontSave;
            clip.SetData(data,0);
            clips.Add(clip);
            return clip;
        }

        AudioClip[] strokes;
        int lastStroke;
        // Bubbles trapped by a blade produce short pitched transients. The
        // broader rustling bed decays as the water closes over the blade.
        public void Oar(float strength)
        {
            if(!playing || onLand || disposed)return;
            if(strokes==null)
            {
                strokes=new AudioClip[3];
                for(int n=0;n<3;n++)
                {
                    var samples=new float[Rate*2];
                    var rng=new System.Random(231+n);
                    float R()=>(float)rng.NextDouble();
                    for(int ch=0;ch<2;ch++)
                    {
                        float low=0,mid=0,high=0;
                        for(int j=0;j<Rate;j++)
                        {
                            float t=j/(float)Rate,x=R()*2-1;
                            low+=.04f*(x-low);mid+=.23f*(x-mid);high+=.63f*(x-high);
                            float swirl=Exp(-4.1f*t)*(.8f+.2f*Sin(53*t+n)+.16f*Cos(29*t+ch));
                            samples[2*j+ch]=Min(1,t*69)*Min(1,12*(1-t))*
                                (swirl*(.96f*mid+.6f*low)+.48f*Exp(-12*t)*(high-mid));
                        }
                        for(int k=0;k<135;k++)
                        {
                            float f=290+2270*R(),start=.01f+.54f*Pow(R(),2);
                            float gain=(.017f+.06f*R())*Exp(-3.1f*start);
                            for(int j=0;j<760;j++)
                            {
                                float t=j/(float)Rate;
                                samples[2*(RoundToInt(start*Rate)+j)+ch]+=gain*Min(1,980*t)*Exp(-117*t)*Sin(2*PI*f*t*(1+3*t));
                            }
                        }
                    }
                    strokes[n]=Bake("Ash oars "+n,samples,2);
                }
            }
            signals.pitch=.89f+.14f*strength;
            signals.PlayOneShot(strokes[lastStroke++%strokes.Length],.21f*strength);
        }

        // Low, middle and upper bands of independent noise in each ear.
        // Rain adds irregular impacts on the deck, rather than raising the wind bed.
        AudioClip Bed(Layer layer,float seconds)
        {
            int n=RoundToInt(Rate*seconds);
            int overlap=layer==Layer.Thunder || layer==Layer.Timber?0:Rate/12;
            float[] data=new float[n*2];
            var rng=new System.Random(3890+(int)layer);
            for(int ear=0;ear<2;ear++)
            {
                float low=0,rumble=0,body=0,spray=0,hit=0;
                for(int i=0;i<n+overlap;i++)
                {
                    float x=(float)rng.NextDouble()*2-1;
                    low+=.026f*(x-low);
                    rumble+=.008f*(low-rumble);
                    body+=.131f*(x-body);
                    spray+=.553f*(x-spray);
                    float bass=low-rumble,mid=body-low,air=spray-body;
                    float t=i/(float)Rate;
                    float s;
                    switch(layer)
                    {
                        case Layer.Swell:
                            s=2.1f*bass+.54f*mid+.146f*air;
                            break;
                        case Layer.Wind:
                            s=1.2f*bass+.72f*mid+.078f*air;
                            break;
                        case Layer.Rain:
                            hit=x>.993f?(x-.993f)*127:hit*.992f;
                            s=(.25f+hit)*air+.28f*mid+.07f*(x-spray);
                            break;
                        case Layer.Thunder:
                            float roll=Exp(-1.25f*t)+.75f*Exp(-3.9f*Abs(t-.58f))+
                                .5f*Exp(-2.37f*Abs(t-1.38f));
                            s=(3.15f*bass+4.8f*rumble+.37f*mid*Exp(-2*t))*roll*
                                Min(1,t*32)*Min(1,(seconds-t)*3);
                            break;
                        default:
                            float strike=Exp(-13*t)+.42f*Exp(-38*Abs(t-.114f));
                            s=(1.68f*body+.41f*air+.34f*Sin(2*PI*123*t))*strike*
                                Min(1,t*350)*Min(1,(seconds-t)*32);
                            break;
                    }
                    // Soft limiting for transients. Crossfade the tail into the
                    // loop head with constant power and no silent gap.
                    s/=1+.36f*s*s;
                    int j=2*(i%n)+ear;
                    if(i>=n)
                    {
                        float a=(i-n)/(float)overlap;
                        data[j]=data[j]*Sqrt(a)+s*Sqrt(1-a);
                    }
                    else data[j]=s;
                }
            }
            return Bake(layer.ToString(),data,2);
        }

        // The radio answers in the same D major pentatonic scale as the glass floats.
        AudioClip Chime(string label,bool ping,params float[] notes)
        {
            const int beat=Rate/8;
            var data=new float[Rate+(notes.Length-1)*beat];
            for(int note=0;note<notes.Length;note++)
            {
                float phase=0,energy=1;
                float decay=Exp((ping?-8.5f:-5.8f)/Rate);
                for(int i=0;i<Rate;i++)
                {
                    float t=i/(float)Rate;
                    phase+=2*PI*notes[note]/Rate*(ping?1+.11f*energy*energy:1);
                    float strike=.47f*Sin(phase)+.13f*Sin(phase*2.016f)*energy;
                    float sample=strike*energy*Min(1,t*140)*Min(1,(1-t)*8);
                    data[i+beat*note]+=sample;
                    if(ping && i<Rate*3/4) data[i+Rate/4]+=.25f*sample;
                    energy*=decay;
                }
            }
            return Bake(label,data,1);
        }

        public void Cue(int id)
        {
            if(disposed || !playing || !bus || id<=0 || id>=cues.Length || cooldown[id]>0) return;
            cooldown[id]=id==3?.32f:.18f;
            signals.PlayOneShot(cues[id],id==3?.29f:id==4?.25f:.19f);
        }

        void SetPlaying(bool value,bool land=false)
        {
            if(playing==value && (!value || land==onLand)) return;
            if(playing)
            {
                if(onLand) StopCanyon();
                swell.Stop();
                wind.Stop();
                rainfall.Stop();
                thunder.Stop();
                signals.Stop();
                swell.volume=wind.volume=rainfall.volume=0;
                delay=-1;
            }
            playing=value;
            onLand=land;
            if(!playing) return;
            wind.Play();
            if(onLand) StartCanyon();
            else { swell.Play(); rainfall.Play(); }
        }

        public void Canyon(float dt,bool audible,SunRun run)
        {
            if(disposed || !bus) return;
            SetPlaying(audible,true);
            if(!playing)return;
            for(int i=1;i<cooldown.Length;i++)cooldown[i]-=dt;
            MixCanyon(dt,run);
            if(run.Cue<0) Cue(3);
            else if(run.Cue>=2) Cue(run.Cue==5?7:run.Cue==4?4:run.Cue==3?6:2);
        }

        public void Mix(float dt,bool audible,float storm,float rain,float speed,float flash,float wet=0)
        {
            if(disposed || !bus) return;
            SetPlaying(audible);
            bool strike=!lit && flash>.08f;
            if(strike || flash<.02f) lit=strike;
            if(!playing) return;
            clock+=dt;
            for(int i=1;i<cooldown.Length;i++) cooldown[i]-=dt;
            float sail=Clamp01(speed/19);
            float gust=Sin(clock*1.24f+.87f*Sin(clock*.34f));
            float tide=Sin(clock*2.12f+.68f*Sin(clock*.71f));
            float ease=1-Exp(-dt*4);
            float wash=(.039f+.078f*sail+.048f*storm)*(1+.26f*tide);
            float rush=(.018f+.109f*storm+.022f*sail)*(1+.27f*gust);
            swell.volume=Lerp(swell.volume,Lerp(wash,.078f+.041f*sail,wet),ease);
            wind.volume=Lerp(wind.volume,rush*(1-.86f*wet),ease);
            rainfall.volume=Lerp(rainfall.volume,.112f*rain*(1+.12f*gust)*(1-wet),ease);
            swell.pitch=Lerp(.78f+.3f*sail+.085f*tide,.31f+.05f*tide,wet);
            wind.pitch=Lerp(.69f+.38f*storm+.109f*gust,.34f,wet);
            thunderLock=Max(0,thunderLock-dt);
            if(strike && thunderLock<=0)
            {
                delay=.64f+(float)weather.NextDouble()*1.07f;
                thunderLock=delay+4.8f;
            }
            if(delay>=0 && (delay-=dt)<0)
            {
                thunder.pitch=.86f+.2f*(float)weather.NextDouble();
                thunder.volume=.16f+.14f*storm;
                thunder.Play();
            }
        }

        static void Release(Object obj)
        {
            if(!obj) return;
            if(Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }

        public void Dispose()
        {
            if(disposed) return;
            disposed=true;
            if(bus) SetPlaying(false);
            foreach(var clip in clips) Release(clip);
            Release(bus);
        }
    }
}

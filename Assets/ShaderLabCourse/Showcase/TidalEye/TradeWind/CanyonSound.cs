using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // The canyon voices live on the same bus as the ocean. Clips are synthesised
    // once, on first entry. The audio thread never reads simulation state.
    internal sealed partial class SeaSound
    {
        AudioSource runners,brush,board,canopy,resonance;
        AudioClip release,touchdown,wetStep,grassStep,pulse,bloom,launch,gale;
        readonly System.Random calls=new System.Random(37109);
        float callIn=2.7f,lastTime,previousCall,previousLaunch,previousGale;
        int lastFoot;
        bool airborne,tracking;

        void StartCanyon()
        {
            if(!runners)
            {
                runners=Voice(Scrape(false),true);
                brush=Voice(Scrape(true),true);
                board=Voice(null,false);
                release=BoardEdge(false);
                touchdown=BoardEdge(true);
                canopy=Voice(ForestCall(),false);
                resonance=Voice(null,false);
                wetStep=Footfall(false);
                grassStep=Footfall(true);
                pulse=Bellflower(false);
                bloom=Bellflower(true);
                launch=AirRush(true);
                gale=AirRush(false);
            }
            runners.Play();
            brush.Play();
        }

        void StopCanyon()
        {
            tracking=false;
            runners.Stop(); brush.Stop(); board.Stop(); canopy.Stop();
            resonance.Stop();
            runners.volume=brush.volume=0;
            wind.panStereo=0;
        }

        // Independent, irregular pockets of spray and leaf chatter. Each loop
        // crossfades its overrun into its head so there is no click at wrap.
        AudioClip Scrape(bool leaves)
        {
            int count=leaves?49280:37120,fade=Rate/16;
            var samples=new float[count];
            var rng=new System.Random(leaves?919:7021);
            float low=0,mid=0,high=0,packet=0,flutter=0;
            for(int i=0;i<count+fade;i++)
            {
                float x=(float)rng.NextDouble()*2-1;
                low+=.046f*(x-low);
                mid+=.224f*(x-mid);
                high+=.74f*(x-high);
                packet*=leaves?.9982f:.985f;
                if(rng.NextDouble()<(leaves?.0019:.008))packet=(float)rng.NextDouble();
                flutter+=.026f*(packet-flutter);
                float s=leaves?
                    (.21f+flutter)*(.83f*(mid-low)+.54f*(high-mid))+.6f*(packet-flutter)*x:
                    (.63f+flutter)*(.8f*(mid-low)+.26f*(high-mid))+.28f*packet*(x-high);
                s/=1+.46f*s*s;
                if(i<count)samples[i]=s;
                else
                {
                    float k=(i-count)/(float)fade;
                    samples[i-count]=s*Sqrt(1-k)+samples[i-count]*Sqrt(k);
                }
            }
            return Bake(leaves?"Sedge":"Wet runners",samples,1);
        }

        AudioClip BoardEdge(bool down)
        {
            var data=new float[down?Rate/2:Rate/3];
            var rng=new System.Random(621);
            float mid=0,low=0,phase=0;
            for(int i=0;i<data.Length;i++)
            {
                float x=(float)rng.NextDouble()*2-1;
                mid+=.35f*(x-mid); low+=.054f*(mid-low);
                float t=i/(float)Rate;
                phase+=2*PI*(68+98*Exp(-41*t))/Rate;
                float s=down?
                    (.42f*Sin(phase)+.97f*low)*Exp(-14*t)+.8f*(mid-low)*Exp(-25*t):
                    (1.29f*low+.52f*(mid-low)+.12f*(x-mid))*Min(1,t*28)*Exp(-9*t);
                data[i]=Clamp(s,-.96f,.96f)*Min(1,t*350)*Min(1,(data.Length-i)/650f);
            }
            return Bake(down?"Board flex":"Lift off",data,1);
        }

        // Heel, toe, then either displaced droplets or the rustle of grass.
        AudioClip Footfall(bool grass)
        {
            var rng=new System.Random(grass?2301:981);
            var data=new float[Rate/4];
            float mid=0,low=0,tick=0,phase=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)Rate,x=(float)rng.NextDouble()*2-1;
                mid+=.32f*(x-mid); low+=.071f*(mid-low);
                float sole=Exp(-35*t)+.6f*Exp(-53*Abs(t-.068f));
                float grit=Min(1,19*t)*Exp(-13*t);
                if(rng.NextDouble()<(grass?.008:.002))tick=(float)rng.NextDouble();
                tick*=grass?.974f:.989f;
                phase+=2*PI*(810+1430*tick)/Rate;
                float detail=grass?(mid-low+.24f*(x-mid))*(.6f+tick):
                    .46f*mid+.21f*tick*Sin(phase);
                float s=(1.47f*low+.15f*Sin(2*PI*97*t))*sole+detail*grit;
                data[i]=Clamp(s,-.93f,.93f)*Min(1,t*450)*Min(1,(data.Length-i)/330f);
            }
            return Bake(grass?"Step in sedge":"Step on slate",data,1);
        }

        AudioClip Bellflower(bool answer)
        {
            var data=new float[answer?Rate*2:Rate/2];
            void Petal(float start,float hz,float gain)
            {
                int from=RoundToInt(start*Rate);
                for(int i=from;i<data.Length;i++)
                {
                    float t=(i-from)/(float)Rate;
                    float p=2*PI*t*hz;
                    float ring=Sin(p)+.29f*Sin(2.027f*p)*Exp(-6*t)+.18f*Sin(.996f*p);
                    data[i]+=gain*ring*Exp((answer?-3.6f:-9)*t)*Min(1,t*72)*Min(1,(data.Length-i)/700f);
                }
            }
            Petal(0,440,.23f);
            if(answer)
            {
                Petal(.058f,659.25f,.22f);
                Petal(.127f,987.77f,.19f);
                Petal(.235f,1174.66f,.125f);
            }
            return Bake(answer?"Bellflower reply":"Ground pulse",data,1);
        }

        // A hollow rising column of air at lift-off. In flight the falling
        // pitch and short pressure wave suggest a close pass over the lens.
        AudioClip AirRush(bool rising)
        {
            int count=rising?Rate:Rate*2/3;
            var data=new float[count*2];
            var rng=new System.Random(rising?911:673);
            for(int ear=0;ear<2;ear++)
            {
                float phase=0,low=0,mid=0;
                for(int i=0;i<count;i++)
                {
                    float u=i/(float)count,x=(float)rng.NextDouble()*2-1;
                    float v=SmoothStep(0,1,u);
                    float pitch=rising?112+353*v:396-292*SmoothStep(0,1,u*2);
                    phase+=2*PI*pitch/Rate;
                    low+=.05f*(x-low); mid+=(.11f+.0008f*pitch)*(x-mid);
                    float env=rising?Sin(PI*u)*(1.16f-u):Exp(-5.7f*u)*Min(1,18*u);
                    float s=(1.73f*low+.69f*(mid-low)+.097f*Sin(phase))*env;
                    data[2*i+ear]=Clamp(s,-.95f,.95f)*Min(1,(count-i)/480f);
                }
            }
            return Bake(rising?"Petal updraft":"Gale",data,2);
        }

        // A pair of bent whistles, followed by two softer reflections from
        // opposite canyon walls. Small fluctuations keep them apart from UI cues.
        AudioClip ForestCall()
        {
            var data=new float[Rate*3];
            void Whistle(float start,float length,float hz,float glide)
            {
                int offset=RoundToInt(start*Rate);
                float phase=0;
                for(int i=0;i<length*Rate;i++)
                {
                    float t=i/(float)Rate,u=t/length;
                    float pitch=hz+glide*u+182*Sin(PI*u)+19*Sin(98*t+.8f*Sin(29*t));
                    phase+=2*PI*pitch/Rate;
                    float env=Sin(PI*u);
                    float s=(.37f*Sin(phase)+.068f*Sin(2*phase+.46f))*env*env;
                    int k=2*(offset+i);
                    data[k]+=s; data[k+1]+=.64f*s;
                    data[k+5729]+=.31f*s; data[k+9618]+=.145f*s;
                }
            }
            Whistle(0,.19f,1051,253);
            Whistle(.237f,.36f,1438,-606);
            Whistle(.785f,.24f,916,116);
            return Bake("Cliff call",data,2);
        }

        void MixCanyon(float dt,SunRun r)
        {
            bool moving=r.Started && !r.Won && r.Retry<=0;
            float pace=moving?Clamp01(r.Speed/41):0;
            float turn=Abs(r.Lean);
            float slip=Clamp01(pace+.25f*turn);
            float contact=r.Air || !moving?0:slip*(1-r.FootBlend);
            float shoulder=Abs(r.Lane+.59f*Sin(.13f*r.Z));
            float verge=SmoothStep(0,1,InverseLerp(4.1f,7.1f,shoulder));
            float wet=.81f+.15f*Sin(.82f*r.Z+.74f*r.Lane)+.04f*Cos(1.96f*r.Z);
            float follow=1-Exp(-dt*19);
            runners.volume=Lerp(runners.volume,contact*(.104f+.097f*turn)*wet*(1-.74f*verge),follow);
            runners.pitch=.71f+.45f*pace+.16f*turn;
            runners.panStereo=.39f*r.Lean;
            brush.volume=Lerp(brush.volume,contact*verge*(.15f+.075f*turn),follow);
            brush.pitch=.76f+.49f*pace;
            brush.panStereo=Clamp(r.Lane*.065f,-.68f,.68f);
            wind.panStereo=-.21f*r.Lean;
            wind.volume=Lerp(wind.volume,.031f+.113f*pace+.068f*r.Danger+
                pace*(.06f*r.Wing+.03f*r.Boost),follow);
            wind.pitch=.73f+.41f*pace+.14f*r.Wing;

            // Suppress stale events after resets, route changes and unpausing.
            int foot=FloorToInt(r.StridePhase/PI);
            if(tracking && r.Time>=lastTime && !r.Won && r.Retry<=0)
            {
                // Age counts up for each active effect. The falling edge fires
                // once even at high frame rates, irrespective of render speed.
                if(r.CallAge<previousCall)
                    resonance.PlayOneShot(r.BloomBurst?bloom:pulse,r.BloomBurst?.24f:.17f);
                if(r.GaleAge<previousGale)resonance.PlayOneShot(gale,.37f);
                if(r.LaunchAge<previousLaunch)resonance.PlayOneShot(launch,.33f);

                if(r.OnFoot && !r.Air && r.StridePower>.08f && foot!=lastFoot)
                {
                    board.panStereo=(foot&1)==0?-.18f:.18f;
                    board.pitch=.91f+.12f*r.StridePower+.044f*Sin(2.13f*foot);
                    float weight=.15f+.21f*r.StridePower;
                    if(verge<1)board.PlayOneShot(wetStep,weight*Sqrt(1-verge));
                    if(verge>0)board.PlayOneShot(grassStep,weight*Sqrt(verge));
                }
                else if(!r.Air && r.Touchdown.z>lastTime && (moving || r.OnFoot))
                {
                    // Match the simulation impulse that drives the ground ripple.
                    float load=r.Touchdown.w;
                    board.pitch=1.14f-.34f*load;
                    board.panStereo=.25f*r.Lean;
                    board.PlayOneShot(touchdown,.094f+.27f*load);
                }
                else if(moving && r.Air && r.LaunchAge>.16f && r.GaleAge>.16f &&
                         ((!airborne && r.Vy>0) || r.Cue==1))
                {
                    board.pitch=.9f+.22f*pace;
                    board.panStereo=-.28f*r.Lean;
                    board.PlayOneShot(release,.23f+.08f*pace);
                }
            }
            previousCall=r.CallAge; previousGale=r.GaleAge; previousLaunch=r.LaunchAge;
            lastFoot=foot;
            lastTime=r.Time; airborne=r.Air; tracking=true;
            callIn-=dt;
            if(callIn<=0 && r.Danger<.45f && !r.Won && !r.Air && r.Cue==0 && r.CallAge>1.6f)
            {
                canopy.panStereo=(float)calls.NextDouble()*1.32f-.48f;
                canopy.pitch=.8f+.37f*(float)calls.NextDouble();
                canopy.volume=.083f-.024f*pace;
                canopy.Play();
                callIn=7.2f+8.9f*(float)calls.NextDouble();
            }
        }
    }
}

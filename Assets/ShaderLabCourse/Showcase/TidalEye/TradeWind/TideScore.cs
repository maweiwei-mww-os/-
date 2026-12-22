using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    /// <summary>One optional, sample-aligned performance and independent interaction cues.</summary>
    internal sealed class TideScore : System.IDisposable
    {
        readonly GameObject bus;
        readonly AudioSource effects;
        AudioSource melody,current,brass;
        double downbeat;
        readonly AudioClip glass,wave;
        TidePhase last;
        int moves,stars,wet,helmDirection;
        bool wheelOpen;
        public float Volume=.55f;
        public bool Muted { get; private set; }
        public float Notice { get; private set; }
        public string Message { get; private set; }
        internal bool Playing => melody && (AudioSettings.dspTime<downbeat ||
            melody.isPlaying || current.isPlaying || brass.isPlaying);

        AudioSource Voice(string part)
        {
            var source=bus.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=0;
            source.volume=0;
            source.priority=32;
            if(part==null) return source;
            source.loop=false;
            source.clip=Resources.Load<AudioClip>("TradeWindScore/"+part);
            if(!source.clip) Debug.LogWarning("Trade Wind / missing score stem "+part);
            return source;
        }

        public TideScore(Transform parent)
        {
            bus=new GameObject("Tides / chamber orchestra"){hideFlags=HideFlags.HideAndDontSave};
            bus.transform.SetParent(parent,false);
            if(!Object.FindObjectOfType<AudioListener>()) bus.AddComponent<AudioListener>();
            effects=Voice(null);
            glass=Cue(false);
            wave=Cue(true);
        }

        internal void Notify(string message)
        {
            Notice=1.62f;
            Message=message;
        }

        internal void StopMusic()
        {
            downbeat=0;
            if(!melody)return;
            melody.Stop();current.Stop();brass.Stop();
        }

        internal void ToggleMusic()
        {
            if(Muted){Notify("已静音，按 K 恢复声音");return;}
            if(Playing){StopMusic();Notify("配乐已停止");return;}
            if(!melody)
            {
                melody=Voice("Base");current=Voice("Flow");brass=Voice("Glory");
            }
            melody.volume=current.volume=brass.volume=0;
            downbeat=AudioSettings.dspTime+.16;
            foreach(var track in new[]{melody,current,brass})
                if(track.clip) track.PlayScheduled(downbeat);
            Notify("配乐播放一次    I  停止");
        }

        // A struck glass partial series in D, and a shaped band of noise with a deep swell.
        static AudioClip Cue(bool surf)
        {
            const int rate=24000;
            float[] data=new float[surf?rate*2:rate];
            var rng=new System.Random(517);
            float smooth=0,bass=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)rate;
                float sample=(float)rng.NextDouble()*2-1;
                smooth=Lerp(smooth,sample,.16f);
                bass=Lerp(bass,smooth,.027f);
                float p=2*PI*t;
                if(surf)
                    data[i]=(2.4f*bass+.39f*smooth+.19f*Sin(p*73.416f))*Sin(t*PI*.5f)*Exp(-.81f*t);
                else
                    data[i]=Min(1,t*120)*Exp(-5.2f*t)*(.44f*Sin(p*587.33f)+.19f*Sin(p*880)+
                        .14f*Sin(p*1174.66f)+.13f*Sin(p*1739)*Exp(-8*t)+.38f*smooth*Exp(-32*t));
            }
            var clip=AudioClip.Create(surf?"Rising water":"Glass float",data.Length,1,rate,false);
            clip.hideFlags=HideFlags.HideAndDontSave;
            clip.SetData(data,0);
            return clip;
        }

        public void Mix(TideJourney game,Voyage voyage,bool paused,float dt,TideAction action,SunRun run=null)
        {
            if(Input.GetKeyDown(KeyCode.K) || action==TideAction.Sound)
            {
                Muted=!Muted;
                if(Muted)StopMusic();
                effects.mute=Muted;
                Notify(Muted?"声音已关闭":"声音已开启");
            }
            Notice=Max(0,Notice-dt);
            bool room=game!=null && game.InRoom;
            TidePhase phase=game==null?TidePhase.Sea:game.Phase;
            bool turn=phase==TidePhase.Turn;
            float flow=room?game.Board.WetCount/(float)game.Board.Total:Clamp01(voyage.Speed/14);
            float swell=phase==TidePhase.Crossing?1:phase==TidePhase.Rise?.82f:
                phase==TidePhase.Clear?.53f:room?.14f*game.Chapter:Clamp01(voyage.Boost)*.58f;
            if(game==null)
            {
                var r=voyage.Rescue;
                float chorus=r.Won?1-SmoothStep(0,1,InverseLerp(4,15,r.Age)):0;
                swell=Max(swell,Max(chorus,voyage.Weather.Storm*.64f));
                flow=Max(flow,r.Phase==RescueStep.Home?.72f:.07f);
            }
            if(voyage.InCurrent && !room)
            {
                flow=.86f;
                swell=voyage.Departed?.44f:.94f;
            }
            if(run!=null)
            {
                flow=run.Won?.43f:run.Speed/41;
                swell=run.Won?1:Max(run.Danger,.43f*run.Wing+.49f*run.Boost);
            }
            float gain=(paused?.19f:1)*Clamp01(Volume/.55f);
            if(Playing)
            {
                float ease=1-Exp(-dt*2.32f);
                float musicGain=gain*.25f;
                melody.volume=Lerp(melody.volume,(turn?.56f:.72f)*musicGain,ease);
                current.volume=Lerp(current.volume,(.07f+.61f*flow)*musicGain,ease);
                brass.volume=Lerp(brass.volume,.72f*swell*musicGain,ease);
            }
            effects.volume=.62f*gain;
            bool wheel=game!=null && game.Helm.Open;
            if(wheel && (!wheelOpen || helmDirection!=game.Helm.Direction))
            {
                effects.pitch=game.Helm.Direction>0?1.5f:game.Helm.Direction<0?1.125f:.75f;
                effects.PlayOneShot(glass,.27f);
            }
            wheelOpen=wheel;
            helmDirection=wheel?game.Helm.Direction:0;
            if(action!=TideAction.None && action!=TideAction.Sound && action!=TideAction.Undo &&
               action!=TideAction.Flood && action!=TideAction.Ebb)
            {
                effects.pitch=action==TideAction.Hint?1.5f:.75f;
                effects.PlayOneShot(glass,.25f);
            }
            if(phase!=last && (phase==TidePhase.Crossing || phase==TidePhase.Rise))
            {
                effects.pitch=phase==TidePhase.Rise?.8f:1;
                effects.PlayOneShot(wave,.85f);
            }
            if(turn && game.Board.Moves!=moves && game.Board.Moves>0)
            {
                effects.pitch=game.Board.WetCount>wet?1.5f:game.Board.LastBridge>0?.5f:1;
                effects.PlayOneShot(glass,.39f);
            }
            if(voyage.Count>stars || (phase==TidePhase.Clear && last!=phase))
            {
                effects.pitch=1;
                effects.PlayOneShot(glass,.56f);
            }
            last=phase;
            moves=room?game.Board.Moves:0;
            wet=room?game.Board.WetCount:0;
            stars=voyage.Count;
        }
        public void Dispose()
        {
            foreach(var source in bus.GetComponents<AudioSource>()) source.Stop();
            foreach(Object o in new Object[]{bus,glass,wave})
                if(Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }
    }
}

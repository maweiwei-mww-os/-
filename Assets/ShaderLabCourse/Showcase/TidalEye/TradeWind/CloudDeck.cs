using UnityEngine;
using UnityEngine.Rendering;
using ShaderLabCourse.Showcase.TradeWind;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase
{
    public sealed partial class TidalEye
    {
        [Header("Trade Wind / Volumetric clouds")]
        public bool volumetricClouds=true;
        [Range(.15f,.85f)] public float cloudCoverage=.50f;
        [Range(0,3)] public float cloudWind=1;
        [Range(24,80)] public int cloudSteps=48;
        [Range(384,1280)] public int cloudResolution=800;

        RenderTexture weatherNoise,skyVolume,cloudShadows;
        bool cloudFallback;
        Vector4 shadeMap,shadeBand,shadeDirection,shadeBreeze;
        float shadeTime;
        internal bool CloudsReady => volumetricClouds && weatherNoise && weatherNoise.IsCreated() && skyVolume && skyVolume.IsCreated() && !cloudFallback;
        internal bool WatchingClouds => watchingClouds;
        const int CloudSize=96;

        enum Watch { None, Clouds, Song }
        Watch watch;
        bool watchingClouds => watch==Watch.Clouds;
        bool hideCloudKeys;
        int cloudView;
        LightSetting savedLight;
        WeatherSetting savedWeather;

        // Leave the active voyage or canyon run intact while sightseeing.
        internal void ToggleCloudView()=>SetWatch(watchingClouds?Watch.None:Watch.Clouds);
        internal void ToggleSong()=>SetWatch(WatchingSong?Watch.None:Watch.Song);
        internal bool WatchingSong => watch==Watch.Song;
        NightPassage song;
        void SetWatch(Watch next)
        {
            if(watch==Watch.None)
            {
                if(touring || !session.CanTour)return;
                savedLight=lighting;savedWeather=weather;
            }
            song?.Dispose();song=null;
            watch=next;
            touring=watch!=Watch.None;
            hold=hideCloudKeys=false;
            atmosphere=new GallerySky();
            flight=new GalleryFlight();
            if(touring)
            {
                lighting=WatchingSong?LightSetting.Night:LightSetting.Sunset;
                weather=WeatherSetting.Clear;
                clock=0;cloudView=0;
                if(WatchingSong)
                {
                    session.score?.StopMusic();
                    song=new NightPassage(transform,Application.isPlaying && !PreviewRun);
                    song.Frame(flight,clock);
                }
                else flight.CloudView(cloudView);
            }
            else
            {
                lighting=savedLight;weather=savedWeather;
                flight.Shot(0,1);
                if(OnLand){DrawLand(Run);return;}
            }
            Draw(touring?clock:session.Clock,view.aspect,0,true,touring);
        }

        internal void NextCloudView()
        {
            cloudView=(cloudView+1)%3;
            flight.CloudView(cloudView);
        }

        bool BakeAtmosphere()
        {
            if(weatherNoise && weatherNoise.IsCreated())return true;
            if(cloudFallback)return false;
            cloudFallback=true;
            if(!SystemInfo.supportsComputeShaders || !SystemInfo.supports3DRenderTextures ||
                !SystemInfo.SupportsRandomWriteOnRenderTextureFormat(RenderTextureFormat.ARGB32))return false;
            var bake=Resources.Load<ComputeShader>("TradeWind/CloudNoise");
            if(!bake || !bake.HasKernel("Bake"))return false;
            Free(weatherNoise);
            weatherNoise=new RenderTexture(CloudSize,CloudSize,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear)
            {
                name="Trade Wind / cloud shape and erosion",hideFlags=HideFlags.HideAndDontSave,
                dimension=TextureDimension.Tex3D,volumeDepth=CloudSize,enableRandomWrite=true,
                autoGenerateMips=false,useMipMap=true,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear
            };
            if(!weatherNoise.Create())return false;
            int kernel=bake.FindKernel("Bake");
            bake.SetInt("_Size",CloudSize);
            bake.SetTexture(kernel,"_Volume",weatherNoise);
            int n=CloudSize/4;
            bake.Dispatch(kernel,n,n,n);
            weatherNoise.GenerateMips();
            cloudFallback=false;
            return true;
        }

        // Screen radiance and world-space sunlight transmission use the same
        // density function. The camera plate keeps its signed depth in alpha.
        bool PaintClouds(int w,int h,V eye,float t,float storm,bool canyon)
        {
            pass.SetVector("_CloudBand",Vector4.zero);
            if(!volumetricClouds || !BakeAtmosphere())return false;
            int limit=Clamp(cloudResolution,384,1280);
            float scale=Min(.625f,limit/(float)Max(w,h));
            int cw=Max(1,RoundToInt(w*scale)),ch=Max(1,RoundToInt(h*scale));
            Target(ref skyVolume,cw,ch,RenderTextureFormat.ARGBHalf,"cloud radiance",0);
            bool emptyShade=!cloudShadows || !cloudShadows.IsCreated();
            Target(ref cloudShadows,256,256,RenderTextureFormat.RHalf,"cloud penumbra",0);
            float bottom=Lerp(83,65,storm);
            float height=Lerp(89,114,storm);
            bool airborne=!canyon && eye.y>=bottom-3;
            float motion=t*cloudWind;
            float clearNight=canyon?0:pass.GetVector("_Vista").x*(1-storm);
            var band=new Vector4(bottom,1f/height,cloudCoverage-.5f-(WatchingSong?.12f:.064f*clearNight),airborne?1:0);
            pass.SetVector("_CloudBand",band);
            pass.SetVector("_CloudMotion",new Vector4(motion,Clamp(cloudSteps,24,80),w,h));
            // Three metres per texel. Snap the map, not the atmosphere.
            var map=new Vector4(Round(eye.x/3)*3,Round(eye.z/3)*3,1f/768,canyon?1:0);
            pass.SetVector("_CloudMap",map);
            pass.SetTexture("_CloudNoise",weatherNoise);
            // Direct illumination changes more slowly than the camera. At
            // 3.25 m/s a tenth of a second moves the shadow by 0.11 texel.
            // Reproject immediately on cell, weather or light changes.
            var direction=Vector4.Lerp(pass.GetVector("_Disk"),pass.GetVector("_Sun"),.51f);
            var breeze=pass.GetVector("_Breeze");
            if(emptyShade || map!=shadeMap || Abs(motion-shadeTime)>=.10f ||
               Abs(band.x-shadeBand.x)>.16f || Abs(band.z-shadeBand.z)>.003f ||
               (direction-shadeDirection).sqrMagnitude>.000003f ||
               Abs(breeze.x-shadeBreeze.x)+Abs(breeze.y-shadeBreeze.y)>.026f)
            {
                cmd.SetRenderTarget(cloudShadows);
                cmd.DrawMesh(quad,Matrix4x4.identity,sky,0,21,pass);
                shadeTime=motion;shadeMap=map;shadeBand=band;
                shadeDirection=direction;shadeBreeze=breeze;
            }
            pass.SetTexture("_CloudShade",cloudShadows);
            // Above the cloud base the ray must stop at the nearest solid
            // or wave, so the view pass runs after those have been drawn.
            if(airborne)return true;
            // The highest unnormalised corner is a conservative bound on all
            // upward rays. An empty premultiplied plate has RGB=0 and T=1.
            float highest=pass.GetVector("_Forward").y+Abs(pass.GetVector("_Right").y)+Abs(pass.GetVector("_Up").y);
            if(highest*1040f<=bottom-eye.y)
            {
                pass.SetTexture("_CloudView",Texture2D.blackTexture);
                return false;
            }
            cmd.SetRenderTarget(skyVolume);
            cmd.DrawMesh(quad,Matrix4x4.identity,sky,0,20,pass);
            pass.SetTexture("_CloudView",skyVolume);
            return false;
        }

        void ReleaseClouds()
        {
            Free(weatherNoise);Free(skyVolume);Free(cloudShadows);
            weatherNoise=skyVolume=cloudShadows=null;
            cloudFallback=false;
        }
    }
}

#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Rendering;
using ShaderLabCourse.Showcase.TradeWind;
using System.IO;
namespace ShaderLabCourse.Showcase
{
    public sealed partial class TidalEye
    {
        public void PreviewBells(string dest,bool movie,bool portViews=false)
        {
            session?.Dispose();
            session=new SailingSession(transform,false,false);
            atmosphere=new GallerySky();
            reef?.Dispose();reef=null;
            int w=portViews?1920:movie?1600:1440,h=w*9/16;
            var camera=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var image=new Texture2D(w,h,TextureFormat.RGB24,false,true);
            skyResolution=w;
            var boat=session.voyage;
            session.hideHud=true;
            var lens=session.reef;
            lighting=LightSetting.Noon;boat.Weather.Select(1);lens.MorningStart=true;
            void Frame(string name,bool jpeg=false)
            {
                Draw(boat.Clock,16f/9,1f/30,true,false);
                var before=RenderTexture.active;
                uniforms.SetFloat("_Postcard",1);
                cmd.Clear();cmd.SetRenderTarget(camera);
                cmd.DrawMesh(quad,Matrix4x4.identity,canvas.sharedMaterial,0,0,uniforms);
                Graphics.ExecuteCommandBuffer(cmd);RenderTexture.active=camera;
                image.ReadPixels(new Rect(0,0,w,h),0,0,false);
                RenderTexture.active=before;
                if(jpeg)File.WriteAllBytes("Frames/"+name+".jpg",image.EncodeToJPG(96));
                else {
                    File.WriteAllBytes(Path.Combine(dest,name+".png"),image.EncodeToPNG());
                    Debug.Log("MedusaBayCheck: "+name+" t="+boat.Clock+" wet="+lens.Wet+" speed="+boat.Speed);
                }
            }
            void Step(float trim=0,float wheel=0,bool boost=false){
                lens.Advance(1f/30); boat.Advance(1f/30,trim,wheel,boost);
            }

            var port=boat.Position;
            if(movie)
            {
                Directory.CreateDirectory("Frames");
                lens.Follow(port,true);
                for(int index=0;index<360;index++)
                {
                    float u=index/359f;
                    lens.OrbitYaw=7+360*(u-Mathf.Sin(2*Mathf.PI*u)*.082f);
                    lens.OrbitPitch=-7+29*Mathf.Sin(u*Mathf.PI*2);
                    lens.Radius=3.78f+.39f*Mathf.Sin(4*u*Mathf.PI);
                    if(index==237)boat.Rescue.Ping(boat.Position);
                    Step();
                    Frame(index.ToString("0000"),true);
                    if(lens.Wet<.96f)throw new System.Exception("Orbit breached the surface on frame "+index);
                    if(index%60==0)Debug.Log("MedusaBayCheck: film "+index);
                }
                Debug.Log("MedusaBayCheck: orbit complete");
                boat.ReturnToPort(true);
                lens.Surface(true);
                reef?.Dispose();reef=null;
                boat.Weather.Select(1);
            }
            Frame("Bay");
            if(portViews)
            {
                session.LookAtPort();
                Frame("Harbor");
                lighting=LightSetting.Sunset;
                Frame("Sunset");
                lighting=LightSetting.Night;
                Frame("Lanterns");
                lighting=LightSetting.Noon;
                if((boat.Position-port).sqrMagnitude>.001f)throw new System.Exception("Port camera moved the ship");
                session.LookAtPort(false);
            }
            lens.Follow(port,true);
            for(int j=0;j<17;j++)Step();
            Frame("Bell");
            if(lens.Wet<.96f)throw new System.Exception("Camera did not submerge");
            session.Camera(16f/9,out var first,out var direction,out _);
            lens.Aim(new Vector3(180f/204f,0,0),0);
            session.Camera(16f/9,out var reverse,out var facing,out _);
            if(Vector3.Distance(first,reverse)<5 || Vector3.Dot(direction*Vector3.forward,facing*Vector3.forward)>-.75f)
                throw new System.Exception("Camera did not orbit");
            Frame("Reverse");
            lens.OrbitYaw=83;lens.OrbitPitch=32;lens.Radius=3.7f;
            Frame("Top");
            if(lens.Wet<.96f)throw new System.Exception("Top view breached the surface");
            lens.OrbitYaw=236;lens.OrbitPitch=-23;lens.Radius=2.19f;
            Frame("Under");
            lens.OrbitYaw=-16;lens.OrbitPitch=-9;lens.Radius=3.14f;
            lighting=LightSetting.Night;
            Frame("Night");
            boat.Rescue.Ping(boat.Position);
            for(int j=0;j<22;j++)Step();
            Frame("Echo");
            lighting=LightSetting.Noon;
            lens.Surface(true);
            lens.Toggle();
            for(int j=0;j<83;j++)Step();
            Frame("Dive");
            lens.Elevation=33;
            Frame("Ceiling");
            lens.Surface();
            for(int j=0;j<80;j++)Step();
            Frame("Return");
            if(lens.Engaged || lens.Wet!=0 || (boat.Position-port).sqrMagnitude>.01f)
                throw new System.Exception("Surfacing changed the voyage");
            Object.DestroyImmediate(image);Object.DestroyImmediate(camera);
            Debug.Log("MedusaBayCheck: passed");
        }
    }
}
#endif

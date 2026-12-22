using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Build once. The light camera, reflected camera and observer each consume the
    // same poses. This keeps details attached to the same physical location.
    internal sealed class GalleryWorld : IDisposable
    {
        public readonly struct Item
        {
            public readonly Mesh Mesh;
            public readonly Matrix4x4 Model;
            public readonly float Surface;
            public Item(Mesh mesh,Matrix4x4 model,float surface)
            { Mesh=mesh;Model=model;Surface=surface; }
        }
        public readonly List<Item> Items=new List<Item>(80);
        readonly List<Mesh> owned=new List<Mesh>();
        readonly Mesh harbor, isles, gardens, palace, windmill, ship, quay, petals;
        internal Mesh HarborMesh=>harbor;
        public readonly Mesh Sea, Spray;
        public Matrix4x4 Wash;
        public Vector4 Vessel,Wind,Power;
        readonly Littoral littoral;
        readonly LoomGrove grove;
        readonly StarManta manta;
        readonly RescueScene rescue=new RescueScene();
        readonly Wayfarer courier=new Wayfarer();
        readonly SkyDrifters flyers=new SkyDrifters();
        readonly MarineLife marine=new MarineLife();
        readonly Action<Mesh,Matrix4x4> append;
        readonly TideCetacean constellation;
        readonly List<TideStage.Part> starParts=new List<TideStage.Part>(16);
        float pigment;
        Mesh Own(Mesh m){owned.Add(m);return m;}
        public GalleryWorld()
        {
            Mesh Make(Action<InkMesh> build,string name)
            {
                var m=new InkMesh();build(m);return Own(m.Bake(name));
            }
            harbor=Make(Harbor.Build,"Lantern harbour");
            isles=Make(Archipelago.Build,"Headlands");
            ship=Make(Clipper.Build,"Trade Wind");
            gardens=Own(HangingGardens.Build());
            palace=Own(LagoonCity.Build());
            quay=Own(Quayside.Build());
            petals=Own(Quayside.Petals());
            windmill=Own(Archipelago.MillSails());
            littoral=new Littoral(Own);
            grove=new LoomGrove(Own);
            manta=new StarManta(Own);
            Sea=Own(SeaLife.Ocean()); Spray=Own(SeaLife.Spray());
            constellation=new TideCetacean(Own);
            append=(mesh,model)=>Items.Add(new Item(mesh,model,pigment));
        }
        public static float Water(float x,float z,float t,float storm)
        {
            float shelter=(1-SmoothStep(0,1,InverseLerp(10,26,Abs(x+115))))*
                SmoothStep(0,1,InverseLerp(-12,12,z))*(1-SmoothStep(0,1,InverseLerp(49,68,z)));
            return SeaSwell.Height(x,z,t,storm)*(1-.64f*shelter);
        }

        public void Arrange(float t,GallerySky sky,SailingSession play,NightPassage song=null)
        {
            Items.Clear();
            var id=Matrix4x4.identity;
            pigment=1;
            append(harbor,id); append(isles,id);append(windmill,Archipelago.MillPose(t));
            pigment=2;
            append(palace,id);append(gardens,id);append(quay,id);append(petals,id);
            pigment=0;
            var voyage=play?.voyage;
            var route=play?.passage;
            bool weaving=route!=null && route.Active;
            var mission=weaving?null:voyage?.Rescue;
            V p,dir;
            float speed;
            if(song!=null)
            {
                p=song.Ship;
                dir=song.Velocity.normalized;
                speed=song.Velocity.magnitude;
            }
            else if(voyage==null)
            {
                p=GalleryFlight.Ship(t);
                V velocity=GalleryFlight.Velocity(t);
                dir=velocity.normalized;
                speed=velocity.magnitude;
            }
            else
            {
                p=new V(voyage.Position.x,0,voyage.Position.y);
                dir=new V(voyage.Forward.x,0,voyage.Forward.y);
                speed=voyage.Speed;
            }
            float storm=sky.Squall.x;
            Vector4 wave=weaving?route.Wave:mission?.Wave??new Vector4(0,0,-1,0);
            Vector4 impact=voyage?.Contact??Vector4.zero;
            float height(float forward,float side=0)
            {
                float x=p.x+dir.x*forward-dir.z*side,z=p.z+dir.z*forward+dir.x*side;
                float h=SeaSwell.Surface(x,z,t,storm,sky.Breeze,wave,impact);
                if(song!=null)h+=song.Surge(x,z);
                if(mission?.Phase==RescueStep.Home)h+=SeaSwell.EddyHeight(x,z,mission.EddyA,mission.EddyB)*(1-.85f*mission.EddyEase);
                return h;
            }
            float bow=height(3.65f),stern=height(-3.65f);
            // Integrate over the keel so a single short crest cannot lift the whole boat.
            float centre=height(0), mean=(bow+stern+height(1.8f)+height(-1.8f)+centre)*.2f;
            p.y=Lerp(centre,mean,.69f+.21f*storm)+.028f-.20f*storm;
            float pitch=Clamp(Atan2(bow-stern,7.3f)*Rad2Deg,-24,24);
            float yaw=-Atan2(dir.z,dir.x)*Rad2Deg;
            float pressure=sky.Breeze.y*dir.x-sky.Breeze.x*dir.z;
            float roll=Clamp((height(0,-1.45f)-height(0,1.45f))*10+pressure*(3+sky.Breeze.z*6),-21,21);
            if(voyage!=null)roll=Clamp(roll+voyage.Rudder*7*Clamp01(speed/9),-23,23);
            var keel=Quaternion.Euler(0,yaw,0);
            pigment=-1;
            append(ship,Matrix4x4.TRS(p,keel*Quaternion.Euler(roll,0,pitch),V.one));
            Wash=Matrix4x4.TRS(p,keel*Quaternion.Euler(roll*.46f,0,pitch*.92f),V.one);
            Vessel=new Vector4(p.x,p.z,dir.x,dir.z);
            Power=voyage==null?new Vector4(.81f,1,0,pressure):
                new Vector4(voyage.Canvas,voyage.Charge,Clamp01(voyage.Boost),pressure);
            Wind=new Vector4(t,speed/12,voyage?.Rudder??0,sky.Vista.y);
            pigment=2;
            append(littoral.Growth,id);
            if(song!=null)return;
            pigment=0;
            littoral.Draw(t,sky,p,wave,impact,speed,append);
            flyers.Draw(t,storm,append,wave);
            courier.Draw(HangingGardens.Lookout,HangingGardens.LookoutYaw+8*Sin(.39f*t),0,0,0,true,false,false,t,append);
            // Marine life keeps its routes in open water, never in the foundations
            // of the new city. No dependence on the spectator's position.
            V pod=new V(-21+32*Cos(.044f*t),0,-36+12*Sin(.08f*t));
            if(mission!=null && mission.Active)rescue.Draw(voyage,t,marine,append);
            if(!weaving && (mission==null || !mission.Located))marine.Draw(t,pod,V.left,append);
            if(route!=null)
            {
                pigment=4;
                int door=route.Seeking || (weaving && route.Light<1)?route.Destination:-1;
                grove.Draw(t,route.Light,route.Finale,route.Gate,door,append);
                if(weaving)
                {
                    var heart=StarPassage.Heart;
                    manta.Draw(t,new V(heart.x,0,heart.y),route.Progress,route.Bloom,route.Finale,append);
                }
            }
            // The celestial whale passes above the suspended grove at twilight.
            starParts.Clear();
            constellation.Draw(starParts,t,1);
            float turn=t*.05236f-2.31f;
            V lead=new V(-117+58*Sin(turn),55+3.5f*Sin(.18f*t),166-16*Cos(turn));
            V local=starParts[0].Model.GetColumn(3);
            var star=Matrix4x4.TRS(lead,Quaternion.Euler(0,-147-turn*Rad2Deg,0),
                V.one*2.45f)*Matrix4x4.Translate(-local);
            pigment=3;
            foreach(var piece in starParts)append(piece.Mesh,star*piece.Model);
        }
        // All three passes share the stage poses, including the ship and the
        // water level of each tile. This also keeps the mirror in sync on turns.
        public void RenderRoom(TideStage stage,int index,MaterialPropertyBlock pass,CommandBuffer commands,Material ink)
        {
            pass.SetFloat("_OnShore",0);
            foreach(var part in stage.Parts)
            {
                pass.SetVector("_Valve",part.Valve);
                commands.DrawMesh(part.Mesh,part.Model,ink,0,index,pass);
            }
            pass.SetVector("_Valve",Vector4.zero);
            pass.SetFloat("_OnShore",-1);
            commands.DrawMesh(ship,stage.Hull,ink,0,index,pass);
            pass.SetFloat("_OnShore",0);
        }

        public void RenderObjects(int index,MaterialPropertyBlock pass,CommandBuffer commands,Material ink)
        {
            foreach(var piece in Items)
            {
                pass.SetFloat("_OnShore",piece.Surface);
                commands.DrawMesh(piece.Mesh,piece.Model,ink,0,index,pass);
            }
            pass.SetFloat("_OnShore",0);
        }
        public void Dispose()
        {
            foreach(var mesh in owned)
                if(Application.isPlaying)UnityEngine.Object.Destroy(mesh);else UnityEngine.Object.DestroyImmediate(mesh);
            rescue.Dispose();
            courier.Dispose();flyers.Dispose();marine.Dispose();Items.Clear();owned.Clear();
        }
    }
}

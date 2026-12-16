using System;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Keep the seven jump distances, climb heights and updraft in CliffRun's local
    // coordinates. Move every visual, including the telegraph and the camera,
    // by the same offset onto the west branch of the suspended gardens.
    internal sealed class GardenTrail : IDisposable
    {
        // The lowest basalt tip clears the water by 17 m, above the masthead.
        static readonly V Offset=new V(-18,21,14);
        readonly WindGarden garden;
        readonly Action<Mesh,Matrix4x4> place;
        Action<Mesh,Matrix4x4> append;
        public Mesh Ruins=>garden.Ruins;

        public GardenTrail()
        {
            // Bake the absolute heights so the waterfalls still end at sea level.
            var sites=new Vector4[CliffRun.Isles.Length];
            for(int i=0;i<sites.Length;i++)
                sites[i]=CliffRun.Isles[i]+new Vector4(Offset.x,Offset.z,0,Offset.y);
            garden=new WindGarden(HangingGardens.BuildTrail(sites));
            place=Place;
        }

        public static V Foot(CliffRun trail)=>trail.Foot+Offset;
        public static Vector4 Pounce(CliffRun trail)=>new Vector4(
            trail.Aim.x+Offset.x,trail.Aim.y+Offset.z,trail.Telegraph,trail.Floor+Offset.y);

        public static void View(CliffRun trail,out V eye,out Quaternion aim,out float fov)
        {
            var target=Foot(trail)+V.up*2.18f;
            var dolly=Quaternion.Euler(trail.Pitch,trail.ViewYaw,0)*V.forward;
            eye=target-dolly*trail.Distance;
            eye.y=Mathf.Max(2.6f+Offset.y,eye.y);
            aim=Quaternion.LookRotation(target-eye);
            fov=trail.Gliding?56:49;
        }

        void Place(Mesh mesh,Matrix4x4 pose)
        {
            pose.m03+=Offset.x;
            pose.m13+=Offset.y;
            pose.m23+=Offset.z;
            append(mesh,pose);
        }

        public void Populate(CliffRun trail,Action<Mesh,Matrix4x4> draw)
        {
            append=draw;
            garden.Populate(trail,place);
            append=null;
        }

        public void Dispose()=>garden.Dispose();
    }
}

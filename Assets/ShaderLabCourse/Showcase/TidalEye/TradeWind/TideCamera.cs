using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // One rig for story shots, a true orthographic camera at rest for precise board picking.
    internal sealed class TideCamera
    {
        public V Eye { get; private set; }
        public Quaternion Look { get; private set; }
        public float Height { get; private set; }
        public Matrix4x4 Projection { get; private set; }
        public float Bars { get; private set; }
        float zoom=1;

        public void Frame(float dt,float aspect,TideJourney game,float travel,V keel,V entrance)
        {
            float intro=SmoothStep(0,1,game.Reveal);
            float close=SmoothStep(0,1,Min(travel*4,(1-travel)*4));
            float film=Max(1-intro,close);
            Bars=film;
            if(game.Phase==TidePhase.Turn)
            {
                if(!game.Helm.Held) zoom=Clamp(zoom-Input.mouseScrollDelta.y*.055f,.79f,1.34f);
            }
            else zoom=MoveTowards(zoom,1,dt*.76f);
            float angle=game.Chapter==0?-48:game.Chapter==1?-8:-58;
            float pitch=Lerp(24,51,intro)-22*close;
            float pan=Lerp(angle,-33,intro)+close*(9+18*Sin(2*PI*travel));
            Look=Quaternion.Euler(pitch,pan,1.65f*Sin(2*PI*travel)*close);
            float extent=(7.12f*game.Board.Size+11.85f)*zoom;
            Height=Lerp(Lerp(16.5f,extent,intro),12.4f+2.1f*Cos(PI*travel),close)*Max(1,1.54f/aspect);
            V center=V.Lerp(entrance+V.up*4+V.forward*2,new V(-.75f,4.61f,.4f),intro);
            center=V.Lerp(center,keel+V.up*4.53f,close*.967f);
            float range=Lerp(86,31,film);
            Eye=center-Look*V.forward*range;
            float h=Height*.5f;
            var ortho=Matrix4x4.Ortho(-h*aspect,h*aspect,-h,h,.15f,310);
            // Match the projection scale on the focus plane to avoid a cut or a zoom jump.
            var perspective=Matrix4x4.Perspective(2*Atan(h/range)*Rad2Deg,aspect,.15f,310);
            for(int i=0;i<16;i++) ortho[i]=Lerp(ortho[i],perspective[i]/range,film);
            Projection=ortho;
        }
    }
}

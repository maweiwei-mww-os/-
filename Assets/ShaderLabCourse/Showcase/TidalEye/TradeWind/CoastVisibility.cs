using UnityEngine;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Use the actual three film transforms. A caster outside the main view can
    // still project a shadow into it, or appear in the water's mirrored view.
    internal sealed class CoastVisibility
    {
        readonly Plane[] view=new Plane[6],mirror=new Plane[6],light=new Plane[6];
        static readonly Matrix4x4 Flip=Matrix4x4.Scale(new V(1,-1,1));
        static readonly Matrix4x4 CameraZ=Matrix4x4.Scale(new V(1,1,-1));
        readonly CoastBlockers blockers=new CoastBlockers();
        internal bool Reference,Inspect,Frozen,FullDetail;
        float focalPixels;
        internal int Near,Middle,Far,DetailSaved,OutsideFull,HiddenFull;
        internal int HarborSubmitted,HarborOriginal,HarborLevel;
        internal bool Unculled=>Reference;
        internal V Eye,TestEye,TestForward;
        internal Matrix4x4 Observer;
        internal float HalfAngle;
        internal V[] Centers=new V[512];
        internal byte[] States=new byte[512];
        internal int MainTotal,MainSubmitted,Outside,OutsideTriangles,Hidden,HiddenTriangles,Count;
#if UNITY_EDITOR
        internal bool SkipBlockers;
        internal int Total,Submitted,SingleSided,Draws,Rejected;
#endif
        internal void ResetInspection(){Inspect=Frozen=Reference=FullDetail=false;}
        // Project one metre at the closest point of the cell. A narrower lens
        // or a larger render target preserves detail at greater distances.
        internal int SelectLevel(Bounds bounds,int previous)
        {
            float distance2=bounds.SqrDistance(TestEye);
            float near=previous<0?12.5f:previous==0?11.5f:13.5f;
            float far=previous<0?5.6f:previous==2?6.1f:5.1f;
            float focal2=focalPixels*focalPixels;
            return distance2*near*near<=focal2?0:distance2*far*far<=focal2?1:2;
        }
        public static Matrix4x4 CameraSpace(V eye,Quaternion aim)
            =>CameraZ*Matrix4x4.TRS(eye,aim,V.one).inverse;

        public void Set(Matrix4x4 camera,Matrix4x4 sun,V eye=default,V forward=default,float halfAngle=0,
            System.Collections.Generic.List<Bounds> solids=null,bool protectShip=false,V ship=default,float focal=0)
        {
            // CPU planes must come from Unity's projection before D3D's
            // reversed Z conversion and the render-target Y inversion.
            Eye=eye;
            Observer=camera;
            if(!Frozen)
            {
                TestEye=eye;TestForward=forward;HalfAngle=halfAngle;
                focalPixels=focal;
                GeometryUtility.CalculateFrustumPlanes(camera,view);
#if UNITY_EDITOR
                if(SkipBlockers)solids=null;
#endif
                blockers.Build(solids,view,eye,forward,protectShip,ship);
            }
            MainTotal=MainSubmitted=Outside=OutsideTriangles=Hidden=HiddenTriangles=Count=0;
            Near=Middle=Far=DetailSaved=0;
            OutsideFull=HiddenFull=HarborSubmitted=HarborOriginal=0;HarborLevel=-1;
            GeometryUtility.CalculateFrustumPlanes(camera*Flip,mirror);
            GeometryUtility.CalculateFrustumPlanes(sun,light);
#if UNITY_EDITOR
            Total=Submitted=SingleSided=Draws=Rejected=0;
#endif
        }

        public static Bounds Transform(Bounds bounds,Matrix4x4 pose,float margin)
        {
            V e=bounds.extents;
            float x=Mathf.Abs(pose.m00)*e.x+Mathf.Abs(pose.m01)*e.y+Mathf.Abs(pose.m02)*e.z;
            float y=Mathf.Abs(pose.m10)*e.x+Mathf.Abs(pose.m11)*e.y+Mathf.Abs(pose.m12)*e.z;
            float z=Mathf.Abs(pose.m20)*e.x+Mathf.Abs(pose.m21)*e.y+Mathf.Abs(pose.m22)*e.z;
            return new Bounds(pose.MultiplyPoint3x4(bounds.center),new V(x+margin,y+margin,z+margin)*2);
        }

        public bool Visible(Bounds bounds,int pass,int triangles=0,bool closed=false,int level=-1,int original=0,bool harbor=false)
        {
            bool shown=GeometryUtility.TestPlanesAABB(pass==0?light:pass==1?mirror:view,bounds);
            // The reflection fragment program clips everything below this height.
            if(pass==1 && bounds.max.y<-.13f)shown=false;
            if(pass==3)
            {
                bool occluded=shown && blockers.Covers(bounds,TestEye);
                if(Inspect && !Reference)
                {
                    int full=level>=0?original:triangles;
                    if(!shown)OutsideFull+=full;
                    else if(occluded)HiddenFull+=full;
                }
                if(Inspect && level>=0 && (Reference || (shown && !occluded)))
                {
                    DetailSaved+=original-triangles;
                    if(harbor){HarborSubmitted+=triangles;HarborOriginal+=original;}
                    if(triangles>0)
                    {
                        if(level==0)Near++;else if(level==1)Middle++;else Far++;
                    }
                }
                if(level>=0 && triangles==0)return false;
                if(Inspect)
                {
                    if(Count==Centers.Length)
                    {
                        System.Array.Resize(ref Centers,Count*2);
                        System.Array.Resize(ref States,Count*2);
                    }
                    Centers[Count]=bounds.center;
                    States[Count++]=(byte)(!shown?1:occluded?2:0);
                    if(!shown){Outside++;OutsideTriangles+=triangles;}
                    else if(occluded){Hidden++;HiddenTriangles+=triangles;}
                    MainTotal+=triangles;
                    if(Reference || (shown && !occluded))MainSubmitted+=triangles;
                }
                shown&=!occluded;
            }
            if(Reference)shown=true;
#if UNITY_EDITOR
            Total+=triangles;
            if(shown)
            {
                Submitted+=triangles;Draws++;
                if(closed && !Reference)SingleSided+=triangles;
            }
            else Rejected++;
#endif
            return shown;
        }

        public bool CanCastIntoView(Bounds bounds,V offset)
        {
            if(Reference)return true;
            bounds.center+=offset*.5f;
            bounds.Expand(new V(Mathf.Abs(offset.x),Mathf.Abs(offset.y),Mathf.Abs(offset.z)));
            return GeometryUtility.TestPlanesAABB(view,bounds);
        }

        public int Pass(int pass,bool closed)
        {
            if(Reference)return pass;
            return closed?(pass==0?33:pass==1?34:35):pass;
        }
    }
}

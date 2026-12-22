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
#if UNITY_EDITOR
        internal bool Reference;
        internal bool Unculled=>Reference;
        internal int Total,Submitted,SingleSided,Draws,Rejected;
#else
        internal bool Unculled=>false;
#endif
        public static Matrix4x4 CameraSpace(V eye,Quaternion aim)
            =>CameraZ*Matrix4x4.TRS(eye,aim,V.one).inverse;

        public void Set(Matrix4x4 camera,Matrix4x4 sun)
        {
            // CPU planes must come from Unity's projection before D3D's
            // reversed Z conversion and the render-target Y inversion.
            GeometryUtility.CalculateFrustumPlanes(camera,view);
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

        public bool Visible(Bounds bounds,int pass,int triangles=0,bool closed=false)
        {
            bool shown=GeometryUtility.TestPlanesAABB(pass==0?light:pass==1?mirror:view,bounds);
            // The reflection fragment program clips everything below this height.
            if(pass==1 && bounds.max.y<-.13f)shown=false;
#if UNITY_EDITOR
            if(Reference)shown=true;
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
#if UNITY_EDITOR
            if(Reference)return true;
#endif
            bounds.center+=offset*.5f;
            bounds.Expand(new V(Mathf.Abs(offset.x),Mathf.Abs(offset.y),Mathf.Abs(offset.z)));
            return GeometryUtility.TestPlanesAABB(view,bounds);
        }

        public int Pass(int pass,bool closed)
        {
#if UNITY_EDITOR
            if(Reference)return pass;
#endif
            return closed?(pass==0?33:pass==1?34:35):pass;
        }
    }
}

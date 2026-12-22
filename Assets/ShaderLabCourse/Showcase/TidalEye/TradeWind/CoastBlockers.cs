using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Each rectangle is strictly inside a solid. Extruding its four edges
    // away from the eye gives a convex shadow volume with a front cap.
    // All eight corners must be behind that single rectangle, even if the
    // target is only partially inside the viewport.
    internal sealed class CoastBlockers
    {
        readonly List<Face> faces=new List<Face>(64);

        readonly struct Face
        {
            readonly int axis;
            readonly float sign,plane,left,right,bottom,top;
            public Face(int axis,V delta,V extent)
            {
                this.axis=axis;
                sign=delta[axis]>0?1:-1;
                plane=Mathf.Abs(delta[axis])-extent[axis];
                int a=(axis+1)%3,b=(axis+2)%3;
                left=(delta[a]-extent[a])/plane;
                right=(delta[a]+extent[a])/plane;
                bottom=(delta[b]-extent[b])/plane;
                top=(delta[b]+extent[b])/plane;
            }
            public bool Covers(V d,V e)
            {
                float z=sign*d[axis],r=e[axis];
                if(z-r<=plane+.03f)return false;
                // For each side test the least favourable support point of
                // the box. The projected slopes may have either sign.
                int a=axis==2?0:axis+1,b=axis==0?2:axis-1;
                return d[a]-e[a]>left*z+Mathf.Abs(left)*r &&
                    d[a]+e[a]<right*z-Mathf.Abs(right)*r &&
                    d[b]-e[b]>bottom*z+Mathf.Abs(bottom)*r &&
                    d[b]+e[b]<top*z-Mathf.Abs(top)*r;
            }
        }

        public void Build(List<Bounds> solids,Plane[] frustum,V eye,V forward,bool protectShip,V ship)
        {
            faces.Clear();
            if(solids==null)return;
            var mask=new Ray(eye,ship-eye);
            float distance=V.Distance(eye,ship);
            foreach(var box in solids)
            {
                V d=box.center-eye,e=box.extents;
                // A close wall cut by the near plane, or a wall that the
                // ship-visibility shader may perforate, cannot prove occlusion.
                if(V.Dot(d,forward)-Mathf.Abs(forward.x)*e.x-Mathf.Abs(forward.y)*e.y-
                    Mathf.Abs(forward.z)*e.z<.25f || !GeometryUtility.TestPlanesAABB(frustum,box))continue;
                if(protectShip)
                {
                    var inflated=box;inflated.Expand(19);
                    if(inflated.Contains(eye) || (inflated.IntersectRay(mask,out float hit) && hit<=distance))continue;
                }
                // Tiny distant occluders are unlikely to contain a whole sector.
                if(e.sqrMagnitude<.0009f*d.sqrMagnitude)continue;
                for(int a=0;a<3;a++)
                    if(Mathf.Abs(d[a])>e[a]+.17f)faces.Add(new Face(a,d,e));
            }
        }
        public bool Covers(Bounds bounds,V eye)
        {
            V delta=bounds.center-eye,e=bounds.extents;
            for(int j=0;j<faces.Count;j++)
                if(faces[j].Covers(delta,e))return true;
            return false;
        }
    }
}

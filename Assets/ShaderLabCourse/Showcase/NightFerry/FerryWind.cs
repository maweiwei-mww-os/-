using UnityEngine;
using System.Collections.Generic;

namespace NightFerry
{
    internal static class FerryWind
    {
        public static Mesh Strips()=>Sheets(22,144,"Sword calligraphy");
        public static Mesh Drifts()=>Sheets(5600,1,"Leaves / embers / rain / fireflies");

        // Each row carries a stable id, two seeds and stroke coordinates.
        static Mesh Sheets(int count,int steps,string label)
        {
            var points=new List<Vector3>();
            var uv=new List<Vector2>();
            var indices=new List<int>();
            var r=new System.Random(20792);
            for(int j=0;j<count;j++){
                var id=new Vector3(j,(float)r.NextDouble(),(float)r.NextDouble());
                for(int i=0;i<=steps;i++){
                    int a=points.Count;
                    points.Add(id);points.Add(id);
                    uv.Add(new Vector2(i/(float)steps,-1));uv.Add(new Vector2(i/(float)steps,1));
                    if(i==steps)continue;
                    indices.Add(a);indices.Add(a+1);indices.Add(a+2);
                    indices.Add(a+2);indices.Add(a+1);indices.Add(a+3);
                }
            }
            var m=new Mesh{name=label,hideFlags=HideFlags.HideAndDontSave};
            m.SetVertices(points);m.SetUVs(0,uv);m.SetTriangles(indices,0);
            m.bounds=new Bounds(Vector3.zero,Vector3.one*400);
            m.UploadMeshData(true);
            return m;
        }
    }
}

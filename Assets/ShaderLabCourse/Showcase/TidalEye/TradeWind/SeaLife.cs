using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    internal static class SeaLife
    {
        // Vessel-centred grid. Resolve the bow and the first 50 m of wake, then
        // progressively coarsen as waveVert filters out short geometric waves.
        public static Mesh Ocean()
        {
            // Preserve the exact same wave samples and shared grid edges.
            // Group the indices alone, leaving the spray in its own last range.
            const int n=240,grid=49,sheet=(n+1)*(n+1),spray=grid*grid*3;
            const int side=4, span=n/side, segment=span*span*6;
            var v=new V[sheet+spray];
            var tags=new Vector2[v.Length];
            int[] index=new int[6*n*n+spray];
            var edge=new float[n+1];
            for(int i=0;i<=n;i++)
            {
                float u=2f*i/n-1f,u2=u*u,u4=u2*u2,u8=u4*u4;
                edge[i]=u*(30+28*u2+26*u4+68*u8+413*u8*u8*u4);
            }
            for(int i=0;i<=n;i++)
            for(int j=0;j<=n;j++)
            {
                int t=i*(n+1)+j;
                v[t]=new V(edge[i],0,edge[j]);
                if(i==n || j==n)continue;
                int k=(i/span*side+j/span)*segment+(i%span*span+j%span)*6;
                index[k++]=t; index[k++]=t+1; index[k++]=t+n+1;
                index[k++]=t+n+1; index[k++]=t+1; index[k++]=t+n+2;
            }
            // One narrow spindrift stroke per cell. waveVert fixes cells to
            // the world, rejects still water and lifts spray off active crests.
            for(int i=0;i<spray;i++)
            {
                int j=i/3;
                v[sheet+i]=new V(j%grid-grid/2,0,j/grid-grid/2);
                tags[sheet+i]=new Vector2(1+i%3,0);
                index[6*n*n+i]=sheet+i;
            }
            var mesh=new Mesh{name="Wind sea",hideFlags=HideFlags.HideAndDontSave,indexFormat=IndexFormat.UInt16};
            mesh.vertices=v;mesh.uv=tags;mesh.subMeshCount=side*side+1;
            for(int i=0;i<side*side;i++)mesh.SetTriangles(index,i*segment,segment,i,true);
            mesh.SetTriangles(index,6*n*n,spray,side*side,true);
            mesh.UploadMeshData(true);
            return mesh;
        }
        public static Mesh Gull()
        {
            var m=new InkMesh();
            const string chalk="FFF6D9",ink="12203A";
            m.Gem(new V(0,0,0),new V(.47f,.107f,.12f),chalk,7);
            m.Gem(new V(.342f,.071f,0),new V(.152f,.118f,.118f),chalk,7);
            m.Rod(new V(.45f,.08f,0),new V(.646f,.061f,0),.05f,"FF981B",5,.008f);
            foreach(int i in new[]{-1,1})
            {
                m.Gem(new V(.38f,.12f,.097f*i),V.one*.018f,ink,5);
                var a=new V(.15f,0,0);
                var b=new V(.24f,.19f,i*.54f);
                var c=new V(-.08f,.16f,i*.81f);
                var d=new V(-.255f,.18f,i*.58f);
                var e=new V(-.26f,-.012f,0);
                m.Face(a,b,d,chalk,5,5.5f,5.5f);m.Face(a,d,e,chalk,5,5.5f,5);
                m.Face(b,c,d,"DFE6E5",5.5f,5.8f,5.5f);
                m.Face(b,new V(-.276f,.015f,i*1.17f),c,ink,5.5f,6,5.8f);
                m.Face(d,c,new V(-.36f,.04f,i*1.058f),ink,5.5f,5.8f,6);
                m.Tri(new V(-.18f,0,0),new V(-.645f,.07f,.21f*i),new V(-.565f,.05f,0),chalk);
            }
            return m.Bake("Kittiwake");
        }

        public static Mesh Spray()
        {
            var m=new InkMesh();
            var random=new System.Random(913);
            for(int i=0;i<520;i++)
            {
                float r=(float)random.NextDouble();
                var v = new V((i%2==0?-1:1)*(1+r), (float)random.NextDouble(), (float)random.NextDouble());
                // Wind values 10..13 encode the three corners of a tapered spray stroke.
                m.Face(v,v,v,i%4==1 ? "A0FFE8" : "FFFDEC",10,11,12);
            }
            // A pair of curling whitewater sheets hug the prow. The shader lifts
            // each station with the local swell before peeling off the crest.
            foreach(int side in new[]{-1,1})
            for(int j=0;j<2;j++)
            for(int i=0;i<52;i++)
            {
                float u=i/52f, v=(i+1)/52f;
                V P(float a,float b)=>new V(a,side,b);
                m.Quad(P(u,0),P(v,0),P(v,1),P(u,1),j==0?"86E6DC":"FFFDE6",20+j);
            }
            return m.Bake("Bow spray");
        }

        public static Mesh Buoys()
        {
            var m=new InkMesh();
            for(int i=0;i<8;i++)
            {
                float x=-54+22*i;
                if(i==6 || i==3)continue;
                var b=new V(x,0,16+2*Sin(i*4));
                m.Rod(b-V.up*.3f,b+V.up*.45f,1.06f,"172741",10,.96f);
                m.Rod(b+V.up*.44f,b+V.up*1.1f,.95f,"F53D24",10,.54f);
                m.Rod(b+V.up*1.09f,b+V.up*1.34f,.547f,"FFF5CE",10,.38f);
                m.Rod(b+V.up*1.34f,b+V.up*2.61f,.12f,"C81A29",6);
                m.Rod(b+V.up*2.6f,b+V.up*3.26f,.45f,"FD4424",7,0);
                for(int j=-1;j<=1;j+=2)m.Rod(b+V.up+.48f*j*V.right,b+2.43f*V.up,.049f,"1A2542",5);
                m.Gem(b+V.up*2.35f,V.one*.17f,"FFDC54");
            }
            return m.Bake("Channel marks");
        }
    }
}

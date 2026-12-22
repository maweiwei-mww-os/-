using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // All draws use the main camera, depth buffer and clock. The ocean samples the
    // pre-interface image, and the underwater volume sees the final signed range.
    internal sealed class ReefWorld : System.IDisposable
    {
        readonly ReefFlow flow=new ReefFlow();
        readonly BellGarden bells=new BellGarden();
        readonly Mesh[] islands=new Mesh[3], species=new Mesh[4];
        readonly Mesh sand, particles;
        readonly ComputeShader school;
        readonly int swim;
        readonly int[] start={0,64,96,124,128};
        ComputeBuffer fish,previous;
        float clock=-10;
        Vector2 lastBoat;
        public Texture Current=>flow.Field;
        public Vector4 Map=>flow.Map;

        public ReefWorld()
        {
            for(int i=0;i<3;i++)islands[i]=ReefGarden.Build(i);
            sand=Floor();
            particles=Spray();
            if(!SystemInfo.supportsComputeShaders || !SystemInfo.supportsInstancing)return;
            var file=Resources.Load<ComputeShader>("TradeWind/Shoal");
            if(!file||!file.HasKernel("Swim"))return;
            school=Object.Instantiate(file);
            school.hideFlags=HideFlags.HideAndDontSave;
            swim=school.FindKernel("Swim");
            fish=new ComputeBuffer(128,32);
            previous=new ComputeBuffer(128,32);
            for(int i=0;i<4;i++)species[i]=ReefFish.Build(i);
        }

        static Mesh Floor()
        {
            const int n=152;
            var points=new V[(n+1)*(n+1)];
            var indices=new int[n*n*6];
            float Axis(int i){
                float u=2f*i/n-1;
                return u*(33+93*Pow(u,6));
            }
            for(int i=0,k=0;i<=n;i++)
            for(int j=0;j<=n;j++){
                int a=i*(n+1)+j;
                points[a]=new V(Axis(i),0,Axis(j));
                if(i==n||j==n)continue;
                indices[k++]=a;indices[k++]=a+1;indices[k++]=a+n+1;
                indices[k++]=a+n+1;indices[k++]=a+1;indices[k++]=a+n+2;
            }
            var m=new Mesh{name="Reef / sand waves",hideFlags=HideFlags.HideAndDontSave};
            m.vertices=points;m.triangles=indices;m.UploadMeshData(true);return m;
        }

        static Mesh Spray()
        {
            const int count=2450;
            var seeds=new V[4*count];
            var corners=new Vector2[4*count];
            var ix=new int[6*count];
            var rng=new System.Random(248603);
            float U()=>(float)rng.NextDouble();
            for(int i=0;i<count;i++){
                var seed=new V(U(),U(),U());
                int a=i*4;
                for(int k=0;k<4;k++){
                    seeds[a+k]=seed;
                    corners[a+k]=new Vector2((k==1||k==2)?1:-1,k>1?1:-1);
                }
                int q=6*i;
                ix[q]=a;ix[q+1]=a+1;ix[q+2]=a+2;
                ix[q+3]=a;ix[q+4]=a+2;ix[q+5]=a+3;
            }
            var m=new Mesh{name="Reef / bubbles",hideFlags=HideFlags.HideAndDontSave};
            m.vertices=seeds;m.uv=corners;m.triangles=ix;m.bounds=new Bounds(V.zero,V.one*999);
            m.UploadMeshData(true);return m;
        }

        public void Step(Vector4 hull,Vector4 wind,Vector4 weather,V eye)
        {
            float t=wind.x;
            flow.Update(t,hull,wind,weather);
            if(!school)return;
            float dt=t-clock;
            Vector2 here=new Vector2(hull.x,hull.y);
            bool reset=dt<0||dt>.55f||(here-lastBoat).sqrMagnitude>100;
            if(dt==0&&!reset)return;
            school.SetVector("_Boat",hull);
            school.SetVector("_Observer",eye);
            school.SetVectorArray("_Bells",bells.Obstacles(eye,t));
            school.SetVector("_Step",new Vector4(t,reset?0:Min(.1f,dt),wind.y,reset?1:0));
            school.SetVector("_Map",flow.Map);
            school.SetTexture(swim,"_Water",flow.Field);
            school.SetBuffer(swim,"_Last",fish);school.SetBuffer(swim,"_Next",previous);
            school.Dispatch(swim,2,1,1);
            var tmp=previous;previous=fish;fish=tmp;
            lastBoat=here;clock=t;
        }
        public void Garden(CommandBuffer cmd,Material ink,MaterialPropertyBlock block,V eye,V sun,int pass,CoastVisibility views)
        {
            block.SetFloat("_BedType",1);
            block.SetVector("_BellHabitat",BellGarden.Habitat);
            int cx=RoundToInt(eye.x/16),cz=RoundToInt(eye.z/16);
            V shadowShift=-sun*(9f/Max(.25f,sun.y));
            for(int x=cx-2;x<=cx+2;x++)for(int z=cz-2;z<=cz+2;z++){
                V root=new V(x*16,0,z*16);
                var offset=root-eye;offset.y=0;
                if(offset.sqrMagnitude>36*36)continue;
                // Include the bed displacement, soft vegetation and the deep
                // offshore shelves. Shadow coverage uses the sun's own volume.
                var box=new Bounds(root-V.up*4.2f,new V(21.4f,11,21.4f));
                int key=unchecked((x*73856093 ^ z*19349663)&0x7fffffff);
                var shape=islands[key%3];
                int lod=offset.sqrMagnitude+eye.y*eye.y>(pass==19?256:576)?1:0;
                if(pass==19 && !views.CanCastIntoView(box,shadowShift))continue;
                if(!views.Visible(box,pass==19?0:3,(int)shape.GetIndexCount(lod)/3))continue;
                float angle=180*(key%2)+(key%17-8)*1.17f;
                float weight=.89f+.015f*(key%15);
                cmd.DrawMesh(shape,Matrix4x4.TRS(root,Quaternion.Euler(0,angle,0),new V(1,weight,1)),ink,lod,pass,block);
            }
        }
        public void Render(CommandBuffer cmd,Material ink,MaterialPropertyBlock block,V eye,CoastVisibility views)
        {
            block.SetFloat("_BedType",0);
            cmd.DrawMesh(sand,Matrix4x4.Translate(new V(FloorToInt(eye.x),0,FloorToInt(eye.z))),ink,0,15,block);
            Garden(cmd,ink,block,eye,V.up,15,views);
            if(school)
            {
                ink.enableInstancing=true;
                block.SetBuffer("_Swimmers",fish);
                for(int i=0;i<4;i++){
                    block.SetInt("_FishStart",start[i]);
                    cmd.DrawMeshInstancedProcedural(species[i],0,ink,16,start[i+1]-start[i],block);
                }
            }
        }
        public void Bells(CommandBuffer cmd,Material ink,MaterialPropertyBlock block,V eye,V look,float time,CoastVisibility views)
            =>bells.Draw(cmd,ink,block,eye,look,time,views);
        public void Air(CommandBuffer cmd,Material ink,MaterialPropertyBlock pass)
            =>cmd.DrawMesh(particles,Matrix4x4.identity,ink,0,18,pass);
        static void Free(Object o)
        {
            if(!o)return;
            if(Application.isPlaying)Object.Destroy(o);else Object.DestroyImmediate(o);
        }
        public void Dispose()
        {
            flow.Dispose();fish?.Dispose();previous?.Dispose();
            foreach(var m in islands)Free(m);
            foreach(var m in species)Free(m);
            Free(sand);Free(particles);Free(school);
        }
    }
}

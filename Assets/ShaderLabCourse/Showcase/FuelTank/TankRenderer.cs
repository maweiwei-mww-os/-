using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ShaderLabCourse.FuelTank
{
    /// <summary>One set of particles, two cameras and a shared filtered density volume.</summary>
    public sealed class TankRenderer : IDisposable
    {
        public RenderTexture Image { get; private set; }
        public Material Display { get; private set; }
        public float Yaw, Pitch, Zoom = 1;
        public int Mode;

        ComputeShader volume;
        CommandBuffer command;
        ComputeBuffer plates, density, bins;
        Mesh shell;
        RenderTexture field, studio, upper, lower;
        MaterialPropertyBlock data;
        int clear, scatter, resolve, measure, probes;
        readonly uint[] bayCounts = new uint[8];
        public readonly float[] WetFraction = new float[4];

        public TankRenderer(int scale)
        {
            try
            {
                Display = new Material(Resources.Load<Shader>("TankView"));
                command = new CommandBuffer { name = "Fuel | reconstruct and compare" };
                data = new MaterialPropertyBlock();
                var fixedPoints = TankGeometry.BuildBaffles();
                plates = new ComputeBuffer(fixedPoints.Length,16);
                plates.SetData(fixedPoints);
                shell = TankGeometry.BuildWire();
                volume = Object.Instantiate(Resources.Load<ComputeShader>("TankVolume"));
                volume.SetFloat("_VolumeScale",TankSph.VolumeScale);
                clear = volume.FindKernel("Clear");
                scatter = volume.FindKernel("Accumulate");
                resolve = volume.FindKernel("Resolve");
                measure = volume.FindKernel("Measure");
                probes = volume.FindKernel("Probes");
                bins = new ComputeBuffer(8,4);
                volume.SetBuffer(measure,"_Bays",bins);
                volume.SetBuffer(probes,"_Bays",bins);
                density = new ComputeBuffer(144*48*80,4);
                foreach (int k in new [] {clear,scatter,resolve})
                    volume.SetBuffer(k,"_Density",density);
                field = new RenderTexture(144,48,0,RenderTextureFormat.RFloat,RenderTextureReadWrite.Linear) {
                    dimension = TextureDimension.Tex3D, volumeDepth = 80, enableRandomWrite = true,
                    wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Fuel density"
                };
                field.Create();
                volume.SetTexture(resolve,"_Field",field);
                volume.SetTexture(probes,"_Field",field);
                studio = Target("Opaque depth",scale,157,true);
                lower = Target("SPH",scale,157,true);
                upper = Target("Surface",scale,134,false);
                Image = Target("Tank",scale,293,false);
                Display.SetTexture("_Image",Image);
            }
            catch { Dispose(); throw; }
        }

        static RenderTexture Target(string name, int scale, int height, bool hdr)
        {
            var rt = new RenderTexture(400*scale,height*scale,hdr ? 24 : 0,
                hdr ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear)
                { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            rt.Create();
            return rt;
        }

        // Call after Render so the four probes sample this step's reconstructed density.
        public void Measure(TankSph tank, float litresPerPoint, float[] result)
        {
            Array.Clear(bayCounts,0,bayCounts.Length);
            if (tank.Count > 0)
            {
                bins.SetData(bayCounts);
                volume.SetInt("_Count",tank.Count);
                volume.SetBuffer(measure,"_Particles",tank.Particles);
                volume.Dispatch(measure,(tank.Count+127)/128,1,1);
                volume.Dispatch(probes,1,1,1);
                bins.GetData(bayCounts);
            }
            for (int i=0;i<4;i++)
            {
                result[i] = bayCounts[i]*litresPerPoint;
                WetFraction[i] = bayCounts[i+4]*.0001f;
            }
        }

        void Draw(int pass,int count=1,int vertices=3)
        {
            if (count>0)
                command.DrawProcedural(Matrix4x4.identity,Display,pass,MeshTopology.Triangles,vertices,count,data);
        }

        public void Render(TankSph tank)
        {
            volume.Dispatch(clear,18,12,20);
            if (tank.Count > 0)
            {
                volume.SetInt("_Count",tank.Count);
                volume.SetBuffer(scatter,"_Particles",tank.Particles);
                volume.Dispatch(scatter,(tank.Count+127)/128,1,1);
            }
            volume.Dispatch(resolve,18,12,20);
            command.Clear();
            if (Mode!=2) Panel(tank,false);
            if (Mode!=1) Panel(tank,true);
            command.SetRenderTarget(Image);
            data.Clear();
            data.SetFloat("_Mode",Mode);
            data.SetTexture("_Upper",upper);
            data.SetTexture("_Lower",lower);
            Draw(5);
            Graphics.ExecuteCommandBuffer(command);
        }

        void Panel(TankSph tank, bool particles)
        {
            var eye = particles ? new Vector3(-.154f,2.086f,-4.458f) : new Vector3(.7633f,1.7759f,-5.6359f);
            var rot = particles ? Quaternion.Euler(19.522f,1.264f,0) : Quaternion.Euler(9.52945f,1.85137f,0);
            float h = particles ? 157 : 134;
            float f = particles ? 370.5f : 439.455f;
            var lens = new Vector4(2*f/400,2*f/h,particles ? 0 : 2*288.776f/400-1,particles ? 0 : 1-2*30.683f/h);
            var pivot = new Vector3(0,.59f,0);
            var turn = Quaternion.Euler(Pitch,Yaw,0);
            // Zoom about the middle of the image, including the off-axis shift.
            float fit = Zoom/(1+.39f*Mathf.Abs(Mathf.Sin(Pitch*Mathf.Deg2Rad)));
            eye = pivot + turn*(eye-pivot);
            rot = turn*rot;
            data.Clear();
            data.SetVector("_Eye",eye);
            data.SetVector("_AxisX",rot*Vector3.right);
            data.SetVector("_AxisY",rot*Vector3.up);
            data.SetVector("_AxisZ",rot*Vector3.forward);
            data.SetVector("_Lens",lens*fit);
            data.SetVector("_SizePx",new Vector4(studio.width,Image.width*h/400,h,particles?1:0));
            data.SetTexture("_Field",field);
            command.SetRenderTarget(particles?lower:studio);
            command.ClearRenderTarget(true,true,Color.black);
            Draw(1);
            data.SetBuffer("_Points",plates);
            data.SetFloat("_Gold",0);
            Draw(2,plates.count,6);
            if (particles)
            {
                data.SetBuffer("_Points",tank.Particles);
                data.SetFloat("_Gold",1);
                Draw(2,tank.Count,6);
            }
            else
            {
                command.SetRenderTarget(upper);
                data.SetTexture("_Scene",studio);
                Draw(3);
            }
            command.DrawMesh(shell,Matrix4x4.identity,Display,0,4,data);
        }

        public static void Remove(Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }

        public void Dispose()
        {
            command?.Release();
            density?.Release();
            plates?.Release();
            bins?.Release();
            Remove(shell); Remove(volume); Remove(Display);
            foreach (var rt in new [] { Image, upper, lower, studio, field })
                if (rt) { rt.Release(); Remove(rt); }
        }
    }
}

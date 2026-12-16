using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using ShaderLabCourse.Showcase;

// Optional frame exporter in the standalone gallery. Uses the live shader and the
// renderer's complete property block; does not request any camera or desktop access.
public sealed class GalleryCapture : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Check()
    {
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-postcards")<0)return;
        var scene=FindObjectOfType<TidalEye>();
        scene.gameObject.AddComponent<GalleryCapture>();
    }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        var scene=GetComponent<TidalEye>();
        var canvas=GetComponent<MeshRenderer>();
        var quad=GetComponent<MeshFilter>().sharedMesh;
        var destination=Path.GetFullPath(Path.Combine(Application.dataPath,"../Postcards"));
        Directory.CreateDirectory(destination);
        var print=new MaterialPropertyBlock();
        var buffer=new CommandBuffer();
        var target=new RenderTexture(1920,1080,0,RenderTextureFormat.ARGB32);
        target.Create();
        var pixels=new Texture2D(1920,1080,TextureFormat.RGBA32,false);
        for(int i=0;i<8;i++)yield return null;
        var eof=new WaitForEndOfFrame();
        int count=0;
        scene.skyResolution=1920;
        for(int k=0;k<120;k++)
        {
            yield return eof;
            scene.RenderAt(k,16/9f);
            canvas.GetPropertyBlock(print);
            print.SetFloat("_Postcard",1);
            var before=RenderTexture.active;
            buffer.Clear();buffer.SetRenderTarget(target);buffer.ClearRenderTarget(false,true,Color.black);
            buffer.DrawMesh(quad,Matrix4x4.identity,canvas.sharedMaterial,0,0,print);
            Graphics.ExecuteCommandBuffer(buffer);
            RenderTexture.active=target;
            pixels.ReadPixels(new Rect(0,0,1920,1080),0,0,false);
            RenderTexture.active=before;
            File.WriteAllBytes(Path.Combine(destination,"Wind-"+k.ToString("000")+".jpg"),pixels.EncodeToJPG(95));
            count++;
        }
        buffer.Release();target.Release();Destroy(pixels);Destroy(target);
        Debug.Log("ATLAS POSTCARDS "+count);
        Application.Quit(count==120?0:1);
    }
}

using UnityEngine;
namespace Gridline {
public partial class World {
    // Fine aggregate normal and roughness variation, encoded for URP Lit.
    void Asphalt(Material material){
        const int size=512;
        var random=new System.Random(1249);
        var normal=new Texture2D(size,size,TextureFormat.RGBA32,true,true);
        var rough=new Texture2D(size,size,TextureFormat.RGBA32,true,true);
        normal.anisoLevel=rough.anisoLevel=8;
        var a=new Color32[size*size];var b=new Color32[a.Length];
        for(int i=0;i<a.Length;i++){
            float x=(float)random.NextDouble()-.5f,y=(float)random.NextDouble()-.5f;
            float u=(i%size)/(float)size,v=(i/size)/(float)size;
            float speckle=Mathf.PerlinNoise(u*24,v*24);
            Vector3 n=new Vector3(x*.44f,y*.44f,1).normalized;
            a[i]=new Color(.5f+n.x*.5f,.5f+n.y*.5f,.5f+n.z*.5f,1);
            // Long patches of standing water beside the two drying tyre paths.
            float path=Mathf.Abs(Mathf.Abs(u-.5f)-.057f);
            float dry=1-Mathf.SmoothStep(0,1,Mathf.Clamp01(path*26));
            float pool=Mathf.PerlinNoise(u*13,Mathf.Cos(v*6.283185f)*1.5f+4);
            float gloss=Mathf.Clamp01(.51f+.43f*pool+.21f*speckle+.07f*x-.29f*dry);
            b[i]=new Color(.035f,0,0,gloss);
        }
        normal.SetPixels32(a);normal.Apply(true,true);rough.SetPixels32(b);rough.Apply(true,true);
        textures.Add(normal);textures.Add(rough);
        material.SetTexture("_BumpMap",normal);material.EnableKeyword("_NORMALMAP");
        material.SetTexture("_MetallicGlossMap",rough);material.EnableKeyword("_METALLICSPECGLOSSMAP");
    }
    void PitMarkings(){
        int i=track.BoxIndex;
        var lane=Group("Pit lane",root.transform);
        for(int j=-Mathf.RoundToInt(70/(float)track.step);j<=i+Mathf.RoundToInt(50/(float)track.step);j++){
            var segment=Group("Apron",lane);
            segment.position=Point(j)-Right(j)*((float)track.width+1.54f)+Vector3.up*.056f;
            segment.rotation=Quaternion.LookRotation(Point(j+1)-Point(j-1));
            float len=(Point(j+1)-Point(j-1)).magnitude*.51f;
            Part(segment,"474F58",Vector3.zero,new Vector3(3.04f,.006f,len));
            Part(segment,"F6F3E7",new Vector3(1.45f,.008f,0),new Vector3(.12f,.005f,len));
            if(j==0)Part(segment,"FFFFFF",new Vector3(0,.009f,0),new Vector3(2.9f,.005f,.32f));
        }
        MergeParts(lane);
        var box=Group("Service bay",root.transform);
        box.position=Point(i)-Right(i)*((float)track.width+1.54f)+Vector3.up*.062f;
        box.rotation=Quaternion.LookRotation(Point(i+1)-Point(i-1));
        for(int side=-1;side<=1;side+=2){
            Part(box,"FFD449",new Vector3(side*1.28f,0,0),new Vector3(.116f,.018f,7));
            Part(box,"FFD449",new Vector3(0,0,side*3.5f),new Vector3(2.66f,.018f,.132f));
        }
        Part(box,"171D28",new Vector3(-1.85f,1.9f,0),new Vector3(.12f,3.8f,.18f));
        Part(box,"FFD449",new Vector3(-1.01f,3.64f,0),new Vector3(1.8f,.8f,.118f));
        for(int k=-1;k<=1;k++)Part(box,"171D28",new Vector3(-1.01f+k*.47f,3.64f,-.074f),new Vector3(.2f,.76f,.035f)).localRotation=Quaternion.Euler(0,0,-23);
        MergeParts(box);
    }
}
}

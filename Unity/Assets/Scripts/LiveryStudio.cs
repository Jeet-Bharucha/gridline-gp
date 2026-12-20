using UnityEngine;
namespace Gridline {
public partial class World {
    readonly Texture2D[] films=new Texture2D[12];
    readonly int[] printed=new int[12];
    readonly Color32[] pixels=new Color32[256*512];
    static Color Shade(int n){
        ColorUtility.TryParseHtmlString("#"+Finishes[n],out var c);return c;
    }
    Texture2D Film(int slot,Design d){
        var t=films[slot];
        if(t!=null&&printed[slot]==d.Code)return t;
        if(t==null){
            t=films[slot]=new Texture2D(256,512,TextureFormat.RGBA32,true);
            t.wrapMode=TextureWrapMode.Clamp;t.anisoLevel=4;
        }
        var inks=new Color32[]{Shade(d.body),Shade(d.trim),new Color32(13,17,26,255),Color.white};
        for(int y=0;y<512;y++)for(int x=0;x<256;x++){
            int ink=d.InkAt(x,y);
            var c=inks[ink];
            if(d.Exposed(ink,x,y)){
                byte tow=(byte)((((x+y)/3+(x-y+512)/3)&3)<2?35:54);
                c=new Color32(tow,(byte)(tow+3),(byte)(tow+7),0);
            }
            pixels[y*256+x]=c;
        }
        t.SetPixels32(pixels);t.Apply(true,false);printed[slot]=d.Code;
        return t;
    }
    public void Dress(Transform vehicle,int slot,Design d){
        var film=Film(slot,d);
        TogglePrint(vehicle,d.StudioTeam);
        if(slot==0){
            studioMark=d.StudioTeam;
            if(model!=null)TogglePrint(model,studioMark);
        }
        var block=new MaterialPropertyBlock();
        foreach(var child in vehicle.GetComponentsInChildren<Transform>(true))
            if(child.name.StartsWith("Aero spec "))child.gameObject.SetActive(child.name=="Aero spec "+d.kit);
        foreach(var r in vehicle.GetComponentsInChildren<MeshRenderer>(true)){
            var m=r.sharedMaterial;
            block.Clear();
            if(m==Paint("D71938")||m==Paint("D61939")||m==Paint("EDECEF")){
                block.SetColor("_BaseColor",m==Paint("D61939")?Color.white:Shade(m==Paint("EDECEF")?d.trim:d.body));
                if(m==Paint("D61939"))block.SetTexture("_BaseMap",film);
                bool exposed=d.carbon==3||d.carbon==1&&m==Paint("EDECEF")||d.carbon==2&&m==Paint("D71938");
                if(exposed&&m!=Paint("D61939"))block.SetColor("_BaseColor",Shade(6));
                block.SetFloat("_Carbon",m==Paint("D61939")?1:exposed?2:0);
                block.SetFloat("_Smoothness",d.finish==0?.84f:d.finish==1?.34f:.73f);
                block.SetFloat("_Metallic",d.finish==2?.72f:.19f);
            }else if(m==Paint("493F3F")){
                block.SetColor("_BaseColor",Shade(d.rims==0?6:d.rims==1?9:d.rims==2?10:d.trim));
                block.SetFloat("_Smoothness",.67f);block.SetFloat("_Metallic",.57f);
            }else if(m==Paint("FCDD37"))block.SetColor("_BaseColor",Shade(d.StudioTeam==0&&d.helmet==1?7:d.helmet));
            else if(m==Paint("313F55"))block.SetColor("_BaseColor",Shade(d.StudioTeam==0&&d.suit==1?6:d.suit));
            else continue;
            r.SetPropertyBlock(block);
        }
    }
    // Spanwise loft of a swept, cambered multi-element front wing.
    void Foil(int layer){
        var mesh=new Mesh{name="Cascade "+layer};
        var v=new Vector3[33*10];var uv=new Vector2[v.Length];var tri=new int[32*10*6];
        int n=0;
        for(int i=0;i<=32;i++){
            float span=(i-16)/16f,a=Mathf.Abs(span);
            for(int j=0;j<10;j++){
                float t=(j<5?j:9-j)*.25f;
                int k=i*10+j;
                float z=2.81f-.158f*layer-.222f*t-.12f*a*a;
                float h=.095f+.04f*layer+.044f*a*a+.044f*Mathf.Sin(a*3.14f)*layer*.33f+
                    (.048f+.016f*layer)*t*t+(j<5?.013f:-.013f);
                v[k]=new Vector3(span*.962f,h,z);uv[k]=new Vector2(span*.5f+.5f,t);
                if(i==0)continue;
                int b=i*10+(j+1)%10;
                tri[n++]=k-10;tri[n++]=k;tri[n++]=b;
                tri[n++]=k-10;tri[n++]=b;tri[n++]=b-10;
            }
        }
        mesh.vertices=v;mesh.uv=uv;mesh.triangles=tri;mesh.RecalculateNormals();meshes.Add(mesh);
        var obj=Group(mesh.name,shell).gameObject;
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial=Paint(layer==3?"EDECEF":layer==1?"D71938":"121723");
    }
}
}

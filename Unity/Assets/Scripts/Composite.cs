using UnityEngine;
namespace Gridline {
public partial class World {
    Texture2D Tow(){
        // Two-over, two-under bundles. Opposite bundle directions respond differently to view angle.
        const int n=256;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,true){anisoLevel=8};
        var px=new Color32[n*n];
        for(int j=0;j<n;j++)for(int i=0;i<n;i++){
            int a=(i+j+256),b=(256+j-i);
            bool warp=(((a/16)+(b/16))&3)<2;
            float t=((warp?a:b)%16+.5f)/16;
            float lift=Mathf.Sin(t*Mathf.PI),strand=Mathf.Sin(38*t)*.05f;
            px[j*n+i]=new Color(.17f+.44f*lift+strand+(warp?.13f:0),warp?.93f:.07f,lift*.92f,1);
        }
        tex.SetPixels32(px);tex.Apply(true,true);textures.Add(tex);return tex;
    }
    void FinishMaterials(){
        var shader=Resources.Load<Shader>("GridlineCoat");
        var fibre=Tow();
        if(shader!=null&&shader.isSupported){
            foreach(string id in new[]{"121723","D71938","D61939","EDECEF"}){
                var surface=Paint(id);
                surface.shader=shader;surface.SetTexture("_FibreMap",fibre);
                surface.SetTexture("_BaseMap",Texture2D.whiteTexture);
                surface.SetColor("_BaseColor",Color.white);
                if(id=="121723"){
                    surface.SetFloat("_Carbon",2);surface.SetFloat("_Smoothness",.72f);
                    surface.SetFloat("_Metallic",.08f);
                }
            }
        }
        var rubberSurface=Paint("29292B");
        var grain=new Texture2D(256,512,TextureFormat.RGBA32,true){anisoLevel=8};
        var pixels=new Color32[256*512];var noise=new System.Random(54);
        for(int x=0;x<256;x++){
            float stripe=(float)noise.NextDouble()*.18f;
            for(int y=0;y<512;y++){
                float fine=(float)noise.NextDouble();
                float marbling=Mathf.PerlinNoise(x*.16f,y*.018f);
                float c=.36f+stripe+.38f*marbling+.15f*fine;
                if(fine>.98f)c*=.58f;
                pixels[x+256*y]=new Color(c,c,c,1);
            }
        }
        grain.SetPixels32(pixels);grain.Apply(true,true);textures.Add(grain);
        rubberSurface.mainTexture=grain;rubberSurface.color=new Color(.205f,.204f,.213f);
        rubberSurface.SetFloat("_Smoothness",.39f);
        ContactPatch();
    }
    void ContactPatch(){
        var shader=Resources.Load<Shader>("GridlineContact");
        if(shader==null||!shader.isSupported)return;
        var mat=new Material(shader);palette["floorAO"]=mat;
        var patch=Part(car,"15161A",new Vector3(0,.012f,.17f),new Vector3(3.4f,6.6f,1),PrimitiveType.Quad);
        patch.localRotation=Quaternion.Euler(90,0,0);
        var r=patch.GetComponent<MeshRenderer>();r.sharedMaterial=mat;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    void Halo(){
        // Continuous swept rail around the cockpit with a forward Y support.
        var verts=new Vector3[41*12];var ids=new int[40*12*6];int at=0;
        Vector3 Loop(float t)=>new Vector3(.318f*Mathf.Sin(t),1.04f-.123f*Mathf.Pow(Mathf.Abs(t)/1.91f,4),.217f+.485f*Mathf.Cos(t));
        for(int i=0;i<=40;i++){
            float t=(i/20f-1)*1.91f;
            var along=(Loop(t+.01f)-Loop(t-.01f)).normalized;
            var horizontal=Vector3.Cross(Vector3.up,along).normalized;
            var vertical=Vector3.Cross(along,horizontal);
            for(int j=0;j<12;j++){
                float a=Mathf.PI*j/6;int p=i*12+j,b=i*12+(j+1)%12;
                verts[p]=Loop(t)+horizontal*(.041f*Mathf.Cos(a))+vertical*(.027f*Mathf.Sin(a));
                if(i==0)continue;
                ids[at++]=p-12;ids[at++]=b-12;ids[at++]=p;
                ids[at++]=p;ids[at++]=b-12;ids[at++]=b;
            }
        }
        var halo=new Mesh{name="Cockpit protection",vertices=verts,triangles=ids};
        halo.RecalculateNormals();meshes.Add(halo);
        var obj=Group("Halo",shell).gameObject;
        obj.AddComponent<MeshFilter>().sharedMesh=halo;
        obj.AddComponent<MeshRenderer>().sharedMaterial=Paint("121723");
        for(int s=-1;s<=1;s+=2){
            Link(Loop(1.91f*s),new Vector3(.312f*s,.756f,-.116f),.069f);
            for(int j=0;j<3;j++){
                float t=.15f+j*.345f;
                Body("Crescent guard","121723",s*.721f,new Vector4(1.72f+.382f*Mathf.Sin(t),.36f+.382f*Mathf.Cos(t),.05f,.009f),
                    new Vector4(1.72f+.382f*Mathf.Sin(t+.18f),.36f+.382f*Mathf.Cos(t+.18f),.05f,.011f),
                    new Vector4(1.72f+.382f*Mathf.Sin(t+.35f),.36f+.382f*Mathf.Cos(t+.35f),.05f,.009f));
            }
            Link(new Vector3(.688f*s,.735f,1.79f),new Vector3(.633f*s,.39f,1.74f),.03f);
            for(int j=0;j<3;j++)
                Part(shell,"121723",new Vector3(s*(.422f+j*.204f),.187f,2.446f),new Vector3(.012f,.139f,.078f)).localRotation=Quaternion.Euler(-27,0,0);
        }
    }
}
}

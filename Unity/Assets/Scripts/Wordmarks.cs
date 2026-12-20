using UnityEngine;
using System.Collections.Generic;
namespace Gridline {
public partial class World {
    int studioMark=-1;
    static void TogglePrint(Transform root,int id){
        foreach(var child in root.GetComponentsInChildren<Transform>(true))
            if(child.name.StartsWith("Team print "))child.gameObject.SetActive(child.name=="Team print "+id);
    }
    // Stroke paths on a 4 by 6 grid, with the baseline at zero.
    static readonly Dictionary<char,string> letters=new Dictionary<char,string>{
        {'V',"062046"},{'O',"103041453616050110"},{'L',"060040"},{'T',"0646 2620"},
        {'C',"461605011040"},{'R',"00063645443303 2340"},{'S',"46160504133342413000"},
        {'A',"002640 1333"},{'J',"06464130100102"},{'D',"00062645312000"},
        {'E',"46060040 0333"},{'N',"00064046"},{'F',"000646 0333"},
        {'I',"0646 2620 0040"},{'P',"00063645443303"},{'U',"060110304146"},
        {'G',"461605011030414323"},{'B',"00063645443303 3342413000"}
    };
    void Wordmarks(Transform parent,bool cloth){
        var titles=Design.Teams;
        for(int id=0;id<titles.Length;id++){
            var verts=new List<Vector3>();var tris=new List<int>();
            string title=titles[id];
            float unit=(cloth?.215f:.585f)/(title.Length*6-2);
            for(int side=-1;side<=1;side+=2){
                if(cloth&&side<0)continue;
                Vector3 Project(Vector2 v){
                    float h=(v.y-3)*unit;
                    float along=(v.x+.21f*(v.y-3)-(title.Length*3-1))*unit;
                    if(cloth){
                        float x=-along;
                        return new Vector3(x,1.235f+h,.133f+.15f*h-.74f*x*x);
                    }
                    float z=.19f+side*along;
                    float f=Mathf.Clamp01((z+.17f)/.22f),b=Mathf.Clamp01((z-.05f)/.49f);
                    float w=.312f+.016f*f-.001f*b;
                    float y=.461f+.029f*f+.045f*b;
                    float radius=.198f+.004f*f-.018f*b;
                    float xSurface=.512f+w*Mathf.Pow(1-Mathf.Pow(Mathf.Abs(h)/radius,2/.72f),.36f);
                    return new Vector3(side*(xSurface+.003f),y+h,z);
                }
                for(int j=0;j<title.Length;j++)foreach(string stroke in letters[title[j]].Split(' ')){
                    for(int p=2;p<stroke.Length;p+=2){
                        Vector2 Read(int i)=>new Vector2(j*6+stroke[i]-'0',stroke[i+1]-'0');
                        var a=Read(p-2);var b=Read(p);
                        var dir=(b-a).normalized;
                        var n=new Vector2(-dir.y,dir.x)*.55f;
                        int count=Mathf.CeilToInt((b-a).magnitude);
                        for(int s=0;s<=count;s++){
                            var mid=Vector2.Lerp(a-dir*.24f,b+dir*.24f,s/(float)count);
                            int k=verts.Count;
                            verts.Add(Project(mid-n));verts.Add(Project(mid+n));
                            if(s>0)tris.AddRange(new[]{k-2,k,k-1,k-1,k,k+1,k-1,k,k-2,k+1,k,k-1});
                        }
                    }
                }
            }
            var mesh=new Mesh{name=title};
            mesh.SetVertices(verts);mesh.SetTriangles(tris,0);
            var normals=new Vector3[verts.Count];
            for(int i=0;i<normals.Length;i++)normals[i]=cloth?Vector3.forward:Vector3.right*Mathf.Sign(verts[i].x);
            mesh.normals=normals;
            meshes.Add(mesh);
            var go=Group("Team print "+id,parent).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=Paint(id==5||id==6||id==8||id==9||id==11?"151B28":"F6F3E7");
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(id==studioMark);
        }
    }
}
}
using UnityEngine;
namespace Gridline {
public partial class World {
    const int marks=384;
    readonly Vector3[] tread=new Vector3[marks*8];
    Mesh rubber;
    int cursor;
    bool drawing;
    Vector3 rear,axis;
    void Trails(){
        rubber=new Mesh{name="Tyre traces"};
        meshes.Add(rubber);rubber.MarkDynamic();
        int[] faces=new int[marks*12];
        for(int i=0;i<marks*2;i++){
            int a=i*4,j=i*6;
            faces[j]=a;faces[j+1]=a+2;faces[j+2]=a+1;
            faces[j+3]=a+1;faces[j+4]=a+2;faces[j+5]=a+3;
        }
        var up=new Vector3[tread.Length];
        for(int i=0;i<up.Length;i++)up[i]=Vector3.up;
        rubber.vertices=tread;rubber.normals=up;rubber.triangles=faces;
        var obj=Group("Braking traces",root.transform).gameObject;
        obj.AddComponent<MeshFilter>().sharedMesh=rubber;
        var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=Paint("191B21");
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    void Trace(Drive d,float dt){
        if(dt==0||d.speed<9||d.kerb>.1||(d.slip<.58&&d.acceleration>-23)){
            drawing=false;return;
        }
        var p=car.position-car.forward*1.72f-Vector3.up*.009f;
        Vector3 normal=car.right;
        if(drawing&&(p-rear).sqrMagnitude<49){
            if((p-rear).sqrMagnitude<.05f)return;
            for(int side=-1;side<=1;side+=2){
                int i=cursor*8+(side>0?4:0);
                tread[i]=rear+axis*(side*.83f-.132f);
                tread[i+1]=rear+axis*(side*.83f+.132f);
                tread[i+2]=p+normal*(side*.83f-.132f);
                tread[i+3]=p+normal*(side*.83f+.132f);
            }
            cursor=(cursor+1)%marks;
            rubber.vertices=tread;rubber.RecalculateBounds();
        }
        rear=p;axis=normal;drawing=true;
    }
}
}

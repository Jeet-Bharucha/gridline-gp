using UnityEngine;
using System.Collections.Generic;

namespace Gridline {
public partial class World {
    // Cross sections are (longitudinal station, centre height, half width, half height).
    Transform Body(string label,string finish,float centre,params Vector4[] sections){
        const int n=40;
        var pos=new List<Vector3>();var ids=new List<int>();
        for(int i=0;i<sections.Length;i++){
            Vector4 q=sections[i];
            for(int j=0;j<n;j++){
                float angle=Mathf.PI*2*j/n, x=Mathf.Cos(angle), y=Mathf.Sin(angle);
                pos.Add(new Vector3(centre+q.z*Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),.72f),q.y+q.w*Mathf.Sign(y)*Mathf.Pow(Mathf.Abs(y),.72f),q.x));
                int a=i*n+j,b=i*n+(j+1)%n;
                if(i>0)ids.AddRange(new[]{a-n,b-n,a,a,b-n,b});
            }
        }
        for(int j=1;j<n-1;j++){
            int p=pos.Count-n;
            ids.AddRange(new[]{0,j+1,j,p,p+j,p+j+1});
        }
        var mesh=new Mesh{name=label};mesh.SetVertices(pos);
        if(finish=="D71938"){
            finish="D61939";
            var uv=new Vector2[pos.Count];
            for(int k=0;k<pos.Count;k++){
                var p=pos[k];
                float flank=centre==0?0:Mathf.Sign(centre)*(.51f-p.y)*.48f;
                uv[k]=new Vector2(.5f+(p.x+flank)*.5f,(p.z+2.25f)*100/512);
            }
            mesh.uv=uv;
        }mesh.SetTriangles(ids,0);mesh.RecalculateNormals();meshes.Add(mesh);
        Transform obj=Group(label,shell);
        obj.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Paint(finish);
        return obj;
    }
    void Link(Vector3 a,Vector3 b,float thickness,string color="121723"){
        var rod=Part(shell,color,(a+b)*.5f,new Vector3(thickness,(b-a).magnitude*.5f,thickness),PrimitiveType.Cylinder);
        rod.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
    }
    Transform tailLamp,seated;
    void BuildCar(){
        car=Group("Apex 01",root.transform);shell=Group("Sprung body",car);
        const string red="D71938",black="121723",gold="FFAF34";
        Body("Venturi floor",black,0,new Vector4(-2.13f,.22f,.52f,.025f),new Vector4(-1.32f,.12f,.58f,.05f),new Vector4(-1.1f,.125f,.89f,.044f),new Vector4(.82f,.125f,.87f,.04f),new Vector4(1.21f,.12f,.32f,.035f));
        Body("Survival cell and nose",red,0,new Vector4(-1.96f,.37f,.17f,.16f),new Vector4(-.6f,.49f,.39f,.35f),new Vector4(-.24f,.485f,.403f,.336f),new Vector4(.12f,.46f,.395f,.32f),new Vector4(.86f,.48f,.34f,.28f),new Vector4(1.24f,.51f,.27f,.18f),new Vector4(1.57f,.47f,.22f,.154f),new Vector4(1.92f,.406f,.167f,.139f),new Vector4(2.22f,.34f,.135f,.11f),new Vector4(2.66f,.245f,.105f,.075f),new Vector4(2.71f,.24f,.066f,.046f));
        Body("Engine cover",red,0,new Vector4(-1.94f,.54f,.065f,.11f),new Vector4(-1.2f,.65f,.21f,.28f),new Vector4(-.53f,.79f,.26f,.37f),new Vector4(-.22f,.91f,.165f,.32f),new Vector4(-.1f,.96f,.142f,.27f));
        Body("Airbox",black,0,new Vector4(-.13f,1.12f,.13f,.104f),new Vector4(-.07f,1.12f,.119f,.085f));
        Body("Cockpit",black,0,new Vector4(-.13f,.78f,.17f,.11f),new Vector4(.27f,.755f,.31f,.117f),new Vector4(.69f,.74f,.21f,.06f));
        Link(new Vector3(0,.74f,.78f),new Vector3(0,1,.68f),.044f);
        for(int k=-3;k<=3;k++)Part(shell,black,new Vector3(.147f*k,.17f,-1.94f),new Vector3(.017f,.165f,.54f)).localRotation=Quaternion.Euler(9,0,0);
        tailLamp=Part(shell,"FF2923",new Vector3(0,.36f,-2.24f),new Vector3(.157f,.124f,.065f));
        for(int s=-1;s<=1;s+=2){
            Body("Undercut sidepod",red,s*.512f,new Vector4(-1.23f,.29f,.058f,.069f),new Vector4(-.76f,.365f,.177f,.155f),new Vector4(-.44f,.418f,.265f,.186f),new Vector4(-.17f,.461f,.312f,.198f),new Vector4(.05f,.49f,.328f,.202f),new Vector4(.54f,.535f,.327f,.184f),new Vector4(.626f,.548f,.317f,.161f),new Vector4(.68f,.55f,.279f,.126f));
            Body("Intake",black,s*.55f,new Vector4(.669f,.55f,.23f,.094f),new Vector4(.691f,.553f,.214f,.083f));
            Body("Intake lip","EDECEF",s*.55f,new Vector4(.63f,.651f,.216f,.015f),new Vector4(.69f,.645f,.224f,.014f),new Vector4(.719f,.635f,.211f,.006f));
            Body("Floor edge",black,s*.815f,new Vector4(-1.18f,.165f,.013f,.028f),new Vector4(-.42f,.179f,.05f,.037f),new Vector4(.77f,.179f,.048f,.021f));
            for(int j=0;j<5;j++)Part(shell,black,new Vector3(.52f*s,.666f-.018f*j,-.07f*j),new Vector3(.18f,.022f,.028f)).localRotation=Quaternion.Euler(0,s*14,0);
            Link(new Vector3(s*.32f,.72f,.5f),new Vector3(s*.66f,.84f,.57f),.025f);
            Body("Mirror housing",red,s*.68f,new Vector4(.525f,.847f,.093f,.039f),new Vector4(.573f,.847f,.098f,.046f),new Vector4(.616f,.848f,.063f,.024f));
            Body("Mirror glass","A7B1BB",s*.68f,new Vector4(.52f,.847f,.081f,.031f),new Vector4(.526f,.847f,.081f,.031f));
            for(int blade=-5;blade<=5;blade++)
                Part(shell,"272D34",new Vector3(s*.55f+blade*.032f,.554f,.693f),new Vector3(.005f,.107f,.006f));
            for(int bolt=0;bolt<4;bolt++)
                Disc(shell,"858E96",s*.988f,.018f,.002f).localPosition=new Vector3(s*.988f,.157f+.023f*bolt,2.65f-.136f*bolt);
            Link(new Vector3(s*.115f,.41f,2.11f),new Vector3(s*.215f,.205f,2.35f),.013f);
            Link(new Vector3(s*.035f,.664f,1.24f),new Vector3(s*.035f,.79f,1.225f),.008f);
            Part(shell,black,new Vector3(s*.83f,.174f,-.08f),new Vector3(.045f,.11f,1.75f));
            Link(new Vector3(s*.12f,.5f,-1.86f),new Vector3(s*.14f,.93f,-2.17f),.078f);
            Part(shell,red,new Vector3(s*.554f,.91f,-2.182f),new Vector3(.04f,.445f,.525f));
            Part(shell,black,new Vector3(s*.963f,.22f,2.44f),new Vector3(.045f,.255f,.64f));
            foreach(int e in new[]{-1,1}){
                float z=e*1.72f;
                var hub=Group("Upright",car);hub.localPosition=new Vector3(s*.83f,.36f,z);
                if(e>0)fronts.Add(hub);
                var tyre=Group("Slick",hub);wheels.Add(tyre);
                float w=e>0?.17f:.21f;
                Slick(tyre,w);
                Disc(tyre,"15161A",s*w,.677f,.009f);
                Disc(tyre,"ED3C37",s*(w+.009f),.572f,.004f);
                Disc(tyre,"14171B",s*(w+.014f),.549f,.004f);
                Disc(tyre,"493F3F",s*(w+.02f),.441f,.005f);
                Disc(tyre,"121723",s*(w+.027f),.19f,.005f);
                Disc(tyre,gold,s*(w+.035f),.091f,.007f);
                Disc(tyre,black,s*(w+.043f),.058f,.005f);
                for(int tick=0;tick<12;tick++){
                    float phi=tick*Mathf.PI/6f;
                    Part(tyre,"A7B1BB",new Vector3(s*(w+.033f),.082f*Mathf.Cos(phi),.082f*Mathf.Sin(phi)),Vector3.one*.011f,PrimitiveType.Sphere);
                }
                for(int j=0;j<6;j++){
                    float a=j*Mathf.PI/3;
                    Part(tyre,black,new Vector3(s*(w+.027f),.145f*Mathf.Cos(a),.145f*Mathf.Sin(a)),new Vector3(.009f,.139f,.023f)).localRotation=Quaternion.Euler(j*60,0,0);
                }
                for(int arm=-1;arm<=1;arm+=2)for(int tier=0;tier<2;tier++)
                    Link(new Vector3(s*.188f,.24f+tier*.24f,z+.32f*arm),new Vector3(s*.719f,.25f+tier*.2f,z),.031f);
                Link(new Vector3(s*.19f,.615f,z-.12f),new Vector3(s*.736f,.23f,z),.037f);
            }
        }
        for(int j=0;j<4;j++)Foil(j);
        Body("Fin", "EDECEF",0,new Vector4(-1.78f,.707f,.012f,.129f),new Vector4(-1.14f,.918f,.014f,.119f),new Vector4(-.48f,1.085f,.016f,.071f));
        for(int side=-1;side<=1;side+=2){
            Link(new Vector3(.09f*side,.97f,-.68f),new Vector3(.18f*side,.72f,-1.36f),.023f,"EDECEF");
            Part(shell,"EDECEF",new Vector3(side*.555f,.82f,-2.44f),new Vector3(.042f,.163f,.044f));
        }
        Part(shell,black,new Vector3(0,.83f,-2.105f),new Vector3(1.09f,.059f,.373f)).localRotation=Quaternion.Euler(-10,0,0);
        Part(shell,red,new Vector3(0,1.015f,-2.295f),new Vector3(1.1f,.055f,.247f)).localRotation=Quaternion.Euler(-36,0,0);
        Part(shell,black,new Vector3(0,.48f,-2.155f),new Vector3(.957f,.04f,.155f));
        foreach(var tyre in wheels)MergeParts(tyre);
        Halo();Details();MergeParts(shell,tailLamp);Coachwork();
        Wordmarks(shell,false);
        seated=Group("Seated driver",shell);
        Part(seated,"FCDD37",new Vector3(0,.96f,.23f),new Vector3(.32f,.34f,.36f),PrimitiveType.Sphere);
        Part(seated,"182A44",new Vector3(0,.984f,.315f),new Vector3(.327f,.122f,.238f),PrimitiveType.Sphere);
    }
    Transform Disc(Transform parent,string color,float x,float diameter,float halfWidth){
        var disc=Part(parent,color,new Vector3(x,0,0),new Vector3(diameter,halfWidth,diameter),PrimitiveType.Cylinder);
        disc.localRotation=Quaternion.Euler(0,0,90);
        return disc;
    }
    void MergeParts(Transform parent,Transform skip=null){
        var byFinish=new Dictionary<Material,List<CombineInstance>>();
        foreach(var filter in parent.GetComponentsInChildren<MeshFilter>()){
            if(filter.transform==skip)continue;
            var mat=filter.GetComponent<MeshRenderer>().sharedMaterial;
            if(!byFinish.ContainsKey(mat))byFinish[mat]=new List<CombineInstance>();
            byFinish[mat].Add(new CombineInstance{mesh=filter.sharedMesh,transform=parent.worldToLocalMatrix*filter.transform.localToWorldMatrix});
            filter.gameObject.SetActive(false);
            Object.Destroy(filter.gameObject);
        }
        foreach(var pair in byFinish){
            var merged=new Mesh();merged.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            merged.CombineMeshes(pair.Value.ToArray());meshes.Add(merged);
            var target=Group("Assembly",parent).gameObject;
            target.AddComponent<MeshFilter>().sharedMesh=merged;
            target.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
        }
    }
}
}

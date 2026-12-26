using System.Collections.Generic;
using UnityEngine;

namespace Gridline {
public partial class World {
    readonly Dictionary<string,Material> palette=new Dictionary<string,Material>();
    readonly List<Mesh> meshes=new List<Mesh>();
    readonly List<Transform> wheels=new List<Transform>(),fronts=new List<Transform>();
    readonly Circuit track;
    public Transform car;
    Transform shell;
    public GameObject root;
    float spin,visualHeading;
    Material Paint(string hex){
        if(palette.ContainsKey(hex))return palette[hex];
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        var m=new Material(shader);
        Color col; ColorUtility.TryParseHtmlString("#"+hex,out col);
        if(hex=="56763B")col=new Color(.33f,.505f,.145f);
        if(hex=="343942")col=new Color(.332f,.341f,.358f);
        m.color=col; m.enableInstancing=true;
        m.SetFloat("_Smoothness",hex=="D71938"?.8f:hex=="42516B"?.68f:.21f);
        if(hex=="D71938")m.SetFloat("_Metallic",.29f);
        bool ground=hex=="56763B"||hex=="697080"||hex=="C9AE80";
        if(ground||hex=="343942"||hex=="121723"||hex=="42516B"||hex=="A7B1BB"||hex=="787E87"){
            m.mainTexture=Pattern(hex);
            if(ground)m.mainTextureScale=Vector2.one*560;
        }
        if(hex=="FFFAE8"||hex=="FF2923"){
            m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",col*2);
        }
        palette[hex]=m;return m;
    }
    Transform Group(string name,Transform parent){
        var g=new GameObject(name);g.transform.SetParent(parent,false);return g.transform;
    }
    Transform Part(Transform parent,string color,Vector3 pos,Vector3 size,PrimitiveType shape=PrimitiveType.Cube){
        var obj=GameObject.CreatePrimitive(shape);
        Object.Destroy(obj.GetComponent<Collider>());
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=pos;obj.transform.localScale=size;
        obj.GetComponent<Renderer>().sharedMaterial=Paint(color);return obj.transform;
    }
    Vector3 Point(int i){
        i=track.Wrap(i);
        return new Vector3((float)track.x[i],(float)track.y[i],(float)track.z[i]);
    }
    Vector3 Right(int i){return Vector3.Cross(Vector3.up,Point(i+1)-Point(i-1)).normalized;}
    void Strip(string color,float left,float right,float h1,float h2,int stripe=-1){
        var vertices=new Vector3[2*(track.Count+1)];
        var uv=new Vector2[vertices.Length];var tris=new List<int>();
        for(int i=0;i<=track.Count;i++){
            int p=2*i;
            float v=i*(float)track.step/14;
            uv[p]=left==right?new Vector2(v,0):new Vector2(0,v);
            uv[p+1]=left==right?new Vector2(v,1):new Vector2(1,v);
            vertices[p]=Point(i)+Right(i)*left+Vector3.up*h1;
            vertices[p+1]=Point(i)+Right(i)*right+Vector3.up*h2;
            if(i==track.Count || (stripe>=0 && i%2!=stripe))continue;
            tris.Add(p);tris.Add(p+2);tris.Add(p+1);
            tris.Add(p+1);tris.Add(p+2);tris.Add(p+3);
        }
        var mesh=new Mesh();mesh.vertices=vertices;mesh.uv=uv;mesh.SetTriangles(tris,0);mesh.RecalculateNormals();if(color=="343942")mesh.RecalculateTangents();meshes.Add(mesh);
        var obj=Group("Circuit surface",root.transform).gameObject;
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial=Paint(color);
    }
    public World(Circuit t){
        Shader.SetGlobalFloat("_GridStudio",0);
        Shader.SetGlobalFloat("_GridWet",0);
        Shader.SetGlobalFloat("_GridNight",t.time=="night"?1:0);
        track=t;root=new GameObject(t.name);float w=(float)t.width;
        Part(root.transform,t.theme=="desert"?"C9AE80":t.theme=="city"?"697080":"56763B",new Vector3(0,-.55f,0),new Vector3(9000,1,9000));
        Strip("343942",-w,w,.02f,.02f);
        for(int side=-1;side<=1;side+=2){
            float a=side*w, b=side*(w+1),c=side*(w+(float)Drive.WallDistance);
            Strip("EEEEEA",Mathf.Min(a,a-side*.16f),Mathf.Max(a,a-side*.16f),.045f,.045f);
            for(int j=0;j<2;j++)Strip(j==0?"E23844":"F9F4E9",Mathf.Min(a,b),Mathf.Max(a,b),.05f,.05f,j);
            Strip("787E87",Mathf.Min(b,c),Mathf.Max(b,c),.02f,.02f);
            Strip("A7B1BB",c,c,side>0?0:1,side>0?1:0);
            Strip("CFD2D6",c-.12f,c+.12f,1,1);
        }
        var grid=Group("Finish",root.transform);
        grid.position=Point(0);grid.rotation=Quaternion.LookRotation(Point(1)-Point(-1));
        for(int j=0;j<2;j++)for(int i=0;i<28;i++)
            Part(grid,(i+j)%2==0?"11151B":"FFFFFF",new Vector3((i-13.5f)*w/14,.065f,j*.48f),new Vector3(w/14,.015f,.48f));
        for(int s=-1;s<=1;s+=2)Part(grid,"171D28",new Vector3(s*(w+3.75f),3,0),new Vector3(.55f,6,.6f));
        Part(grid,"171D28",new Vector3(0,6,0),new Vector3(2*w+8,1.4f,.7f));
        for(int j=-2;j<=2;j++)Part(grid,"ED3049",new Vector3(j*.7f,6,-.38f),new Vector3(.44f,.44f,.1f));
        MergeParts(grid);var random=new System.Random(71);
        for(int i=58;i<t.Count-58;i+=9){
            int side=random.Next(2)*2-1;
            Vector3 pos=Point(i)+Right(i)*side*(w+12+random.Next(25));
            bool clear=true;
            for(int k=0;k<t.Count;k+=4)if((Point(k)-pos).sqrMagnitude<400){clear=false;break;}
            if(!clear)continue;
            float height=random.Next(6,14);
            if(t.theme=="city"){
                height*=3;
                Part(root.transform,"42516B",pos+Vector3.up*(height/2),new Vector3(12,height,12));
            }else if(t.theme!="desert"){
                Part(root.transform,"634735",pos+Vector3.up*2,new Vector3(.7f,5,.7f));
                for(int j=-1;j<=1;j++)
                    Part(root.transform,j==0?"38653C":"27492D",pos+new Vector3(j*1.65f,height*(j==0?.69f:.51f),j*.8f),new Vector3(4,height*.56f,4.5f),PrimitiveType.Sphere);
            }
        }
        bool night=t.time=="night",dusk=t.time=="dusk";
        var sun=Group("Sun",root.transform).gameObject.AddComponent<Light>();
        sun.type=LightType.Directional;sun.intensity=night?.9f:1.55f;
        sun.color=night?new Color(.64f,.8f,1):dusk?new Color(1,.68f,.38f):new Color(1,.94f,.86f);
        sun.transform.rotation=Quaternion.Euler(dusk?18:48,-36,0);
        sun.shadows=LightShadows.Soft;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=night?new Color(.27f,.33f,.48f):new Color(.48f,.51f,.59f);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogDensity=.0027f;
        RenderSettings.fogColor=night?new Color(.045f,.08f,.16f):dusk?new Color(.93f,.57f,.37f):new Color(.65f,.8f,.94f);
        Underpasses();Horizon();Scenery();AddLighting(night,dusk);
        if(sky!=null)sky.SetVector("_SunDir",-sun.transform.forward);
        Asphalt(palette["343942"]);PitMarkings();Reflect(night);Atmosphere(sun);Fencing();Trails();RaceTrim();BuildCar();Motorsport();Place(new Drive(t),0);
    }
    int sidewall=-1;
    public void Place(Drive d,float dt){
        if(sidewall!=d.compound){
            sidewall=d.compound;
            Paint("ED3C37").color=sidewall==0?new Color(.95f,.13f,.1f):sidewall==1?Color.white:new Color(.1f,.45f,1);
        }
        if(track.time=="night"){
            float spacing=Mathf.Max(1,Mathf.RoundToInt(32/(float)track.step))*(float)track.step;
            Shader.SetGlobalFloat("_GridPhase",(float)(d.progress/spacing));
        }
        int i=d.Index;float f=(float)(d.progress/track.step-i);
        var dir=Vector3.Lerp(Point(i+1)-Point(i-1),Point(i+2)-Point(i),f);
        car.position=Vector3.Lerp(Point(i),Point(i+1),f)+Vector3.Lerp(Right(i),Right(i+1),f)*(float)d.offset+Vector3.up*.04f;
        for(int j=0;j<lights.Count;j++)
            lights[j].transform.position=Vector3.Lerp(Point(i+j*7),Point(i+j*7+1),f)+Vector3.up*8;
        palette["FF2923"].SetColor("_EmissionColor",Color.red*(d.acceleration<-6?4f:.3f));
        visualHeading=dt==0?(float)d.heading:Mathf.MoveTowards(visualHeading,(float)d.heading,dt*2.25f);
        car.rotation=Quaternion.LookRotation(dir)*Quaternion.Euler(0,visualHeading*Mathf.Rad2Deg,0);
        Trace(d,dt);
        spin=(spin+(float)d.speed*dt* Mathf.Rad2Deg/.36f)%360;
        foreach(var wheel in wheels)wheel.localRotation=Quaternion.Euler(spin,0,0);
        float angle=(float)d.wheelAngle;
        foreach(var hub in fronts)hub.localRotation=Quaternion.Euler(0,angle*Mathf.Rad2Deg,0);
        shell.localRotation=Quaternion.Slerp(shell.localRotation,Quaternion.Euler(Mathf.Clamp((float)-d.acceleration*.045f,-.7f,1.65f),0,Mathf.Clamp(angle*(float)d.speed,-2,2)),1-Mathf.Exp(-12*dt));
        shell.localPosition=Vector3.up*(float)(d.kerb*.022*Mathf.Sin((float)d.progress*2.1f));
    }
    public void Remove(){
        FreeFloor();
        if(reflection!=null){RenderSettings.customReflectionTexture=null;Object.Destroy(reflection);}
        root.SetActive(false);Object.Destroy(root);
        if(sky!=null){RenderSettings.skybox=null;Object.Destroy(sky);}
        foreach(var film in films)if(film!=null)Object.Destroy(film);
        foreach(var texture in textures)Object.Destroy(texture);
        foreach(var mesh in meshes)Object.Destroy(mesh);
        foreach(var m in palette.Values)Object.Destroy(m);
    }
}
}

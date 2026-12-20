using UnityEngine;
using UnityEngine.Rendering;
namespace Gridline {
public partial class World {
    Transform[] kits=new Transform[3];
    Cubemap reflection;

    Transform presentation;
    Transform[] champions=new Transform[3];
    public void Custom(int helmet,int suit,int body){
        Color c;
        ColorUtility.TryParseHtmlString("#"+Finishes[helmet],out c);Paint("FCDD37").color=c;
        ColorUtility.TryParseHtmlString("#"+Finishes[suit],out c);Paint("313F55").color=c;
        for(int i=0;i<3;i++)kits[i].gameObject.SetActive(i==body);
    }
    void Coachwork(){
        for(int j=0;j<3;j++){
            var k=kits[j]=Group("Aero spec "+j,car);
            for(int s=-1;s<=1;s+=2){
                Part(k,"D71938",new Vector3(s*(.56f+j*.028f),1.04f,-2.23f),new Vector3(.055f,.16f+j*.073f,.44f+j*.1f));
                for(int a=0;a<=j;a++)
                    Part(k,"121723",new Vector3(s*(.74f+a*.07f),.27f,2.26f),new Vector3(.017f,.12f,.44f)).localRotation=Quaternion.Euler(0,7*s,0);
                if(j==1)Part(k,"F6F3E7",new Vector3(s*.42f,.71f,.02f),new Vector3(.06f,.032f,1.02f));
            }
            if(j==2)Part(k,"D71938",new Vector3(0,1.16f,-2.25f),new Vector3(1.22f,.044f,.21f)).localRotation=Quaternion.Euler(-24,0,0);
            MergeParts(k);k.gameObject.SetActive(j==0);
        }
    }
    void Details(){
        const string red="D71938",carbon="121723";
        for(int s=-1;s<=1;s+=2){
            Link(new Vector3(.32f*s,.9f,.08f),new Vector3(.28f*s,1.06f,.49f),.056f,red);
            Link(new Vector3(.28f*s,1.06f,.49f),new Vector3(0,1.04f,.71f),.054f,red);
            Link(new Vector3(.18f*s,.82f,.16f),new Vector3(.105f*s,.847f,.47f),.095f,"313F55");
            Part(shell,"A0D4F1",new Vector3(.68f*s,.848f,.525f),new Vector3(.148f,.062f,.012f));
            for(int n=0;n<4;n++){
                Part(shell,carbon,new Vector3(.855f*s,.204f+.055f*n,.74f-.07f*n),new Vector3(.038f,.045f,.54f)).localRotation=Quaternion.Euler(-12,s*9,0);
                Part(shell,"EBEDF0",new Vector3(s*.839f,.494f,.309f-.091f*n),new Vector3(.013f,.14f,.039f)).localRotation=Quaternion.Euler(-32,0,0);
            }
            Part(shell,red,new Vector3(.92f*s,.288f,2.51f),new Vector3(.103f,.046f,.53f)).localRotation=Quaternion.Euler(7,0,0);
            Part(shell,carbon,new Vector3(.139f*s,.99f,-.38f),new Vector3(.036f,.078f,.5f));
        }
        for(int i=0;i<4;i++)Part(shell,"F6F3E7",new Vector3(0,.421f+i*.022f,2.27f-i*.095f),new Vector3(.219f,.011f,.042f)).localRotation=Quaternion.Euler(13,0,0);
        Part(shell,"FCDD37",new Vector3(0,1.246f,-.32f),new Vector3(.31f,.048f,.095f));
        Part(shell,carbon,new Vector3(0,1.192f,-.318f),new Vector3(.05f,.126f,.068f));
        Part(shell,"BBC0CD",new Vector3(0,.61f,-2.02f),new Vector3(.155f,.23f,.155f),PrimitiveType.Cylinder).localRotation=Quaternion.Euler(90,0,0);
        Part(shell,"090D12",new Vector3(0,.61f,-2.254f),new Vector3(.12f,.012f,.12f),PrimitiveType.Cylinder).localRotation=Quaternion.Euler(90,0,0);
        Paint("182A44").SetFloat("_Smoothness",.96f);
        Paint("182A44").SetFloat("_Metallic",.73f);
    }
    void Slick(Transform tyre,float w){
        const int n=64;
        float[] xs={-w,-w,-w+.008f,-w+.028f,0,w-.028f,w-.008f,w,w};
        float[] rs={.215f,.316f,.342f,.357f,.36f,.357f,.342f,.316f,.215f};
        var vertices=new Vector3[n*xs.Length];var uv=new Vector2[vertices.Length];
        var ids=new int[(xs.Length-1)*n*6];int at=0;
        for(int j=0;j<xs.Length;j++)for(int i=0;i<n;i++){
            float a=2*Mathf.PI*i/n;
            int k=j*n+i,b=j*n+(i+1)%n;
            vertices[k]=new Vector3(xs[j],rs[j]*Mathf.Cos(a),rs[j]*Mathf.Sin(a));
            uv[k]=new Vector2(j/8f,i/(float)n);
            if(j==0)continue;
            ids[at++]=k-n;ids[at++]=b-n;ids[at++]=k;
            ids[at++]=k;ids[at++]=b-n;ids[at++]=b;
        }
        var m=new Mesh{name="Rounded racing slick"};m.vertices=vertices;m.uv=uv;m.triangles=ids;m.RecalculateNormals();meshes.Add(m);
        var g=Group("Shoulder",tyre).gameObject;g.AddComponent<MeshFilter>().sharedMesh=m;
        g.AddComponent<MeshRenderer>().sharedMaterial=Paint("29292B");
        Paint("29292B").SetFloat("_Smoothness",.36f);
    }
    void Reflect(bool night){
        reflection=new Cubemap(64,TextureFormat.RGBA32,true);
        for(int f=0;f<6;f++){
            var p=new Color[4096];
            for(int i=0;i<p.Length;i++){
                float v=(i/64-32)/32f,u=(i%64-32)/32f;
                float h=(f==2?1:f==3?-1:-v)/Mathf.Sqrt(1+v*v+u*u);
                Color col=h<0?new Color(.14f,.15f,.17f):Color.Lerp(new Color(.95f,.96f,1),new Color(.24f,.48f,.84f),h);
                if(h>.02f&&h<.28f&&Mathf.Sin(u*21+f)>.1f)col*=.23f;
                if(night)col*=.22f;
                if(h>.29f&&h<.33f)col=Color.white;
                p[i]=col;
            }
            reflection.SetPixels(p,(CubemapFace)f);
        }
        reflection.Apply(true,true);
        RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture=reflection;
    }
    public void Celebrate(int[] ids,int suit,int helmet,int paint){
        winners=Mathf.Min(3,ids.Length);
        presentation=Group("Ceremony",root.transform);presentation.position=Point(0)+Vector3.up*48;
        Part(presentation,"0C1D32",new Vector3(0,-.12f,0),new Vector3(20,.24f,14));
        for(int k=0;k<12;k++)Part(presentation,k%2==0?"142E49":"1A3957",new Vector3(k-5.5f,2,1.6f),new Vector3(1,6,.3f));
        var spotlight=Group("Awards light",presentation).gameObject.AddComponent<Light>();
        spotlight.type=LightType.Point;spotlight.range=12;spotlight.intensity=28;
        spotlight.transform.localPosition=new Vector3(0,4,-3);
        for(int i=0;i<paper.Length;i++){
            paper[i]=Part(presentation,i%4==0?"FB3554":i%4==1?"38B6FC":i%4==2?"FFFFFF":"FFBA32",Vector3.zero,new Vector3(.056f,.105f,.014f));
            paper[i].gameObject.SetActive(false);
        }
        for(int j=0;j<winners;j++){
            float h=1.16f-j*.32f,x=j==0?0:j==1?-1.55f:1.55f;
            int id=ids[j];string color=id==0?Finishes[suit]:Finishes[(id+paint)%6];if(color=="D71938")color="E52038";
            Part(presentation,metals[j],new Vector3(x,h*.5f,0),new Vector3(1.49f,h,1.55f));
            var sign=Group("Rank",presentation);sign.localPosition=new Vector3(x,h*.5f,-.78f);sign.localScale=Vector3.one*.52f;Digits(sign,(j+1).ToString());
            var body=champions[j]=Group("Driver",presentation);body.localPosition=new Vector3(x,h,0);
            for(int s=-1;s<=1;s+=2){
                Part(body,color,new Vector3(.126f*s,.4f,0),new Vector3(.219f,.82f,.25f));
                Part(body,"151B28",new Vector3(.126f*s,.075f,-.056f),new Vector3(.235f,.15f,.4f));
            }
            Awards(j,body,color);
            Part(body,color,new Vector3(0,1.03f,0),new Vector3(.54f,.65f,.32f));
            Part(body,"F6F3E7",new Vector3(0,1.16f,-.166f),new Vector3(.52f,.073f,.01f));
            Part(body,id==0?(helmet==0?"E52038":Finishes[helmet]):color,new Vector3(0,1.57f,0),Vector3.one*.49f,PrimitiveType.Sphere);
            Part(body,"182A44",new Vector3(0,1.59f,-.154f),new Vector3(.45f,.17f,.275f),PrimitiveType.Sphere);
        }
    }
    public void Ceremony(Camera lens,float time){CelebrationMotion(lens,time);}
    public void ClearStage(){if(presentation!=null){presentation.gameObject.SetActive(false);Object.Destroy(presentation.gameObject);}presentation=null;}
}
}

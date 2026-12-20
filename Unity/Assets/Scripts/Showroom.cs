using UnityEngine;
namespace Gridline {
public partial class World {
    Transform bay,model;
    readonly Transform[] wraps=new Transform[4];
    bool displaying;
    public void FinishKit(){
        for(int i=0;i<4;i++){
            Transform group=wraps[i]=Group("Livery "+i,shell);
            if(i==0)continue;
            string trim=i==1?"F5F7FF":i==2?"FFB314":"080D18";
            for(int s=-1;s<=1;s+=2){
                for(int j=0;j<(i==3?5:1);j++){
                    Part(group,trim,new Vector3(.842f*s,.494f,.35f-j*.121f),new Vector3(.017f,.215f,i==3?.055f:.35f)).localRotation=Quaternion.Euler(-23,0,0);
                }
                Part(group,trim,new Vector3(.582f*s,.707f,.231f),new Vector3(i==2?.23f:.098f,.018f,.62f)).localRotation=Quaternion.Euler(-5,s*8,0);
                Part(group,trim,new Vector3(s*.576f,.93f,-2.194f),new Vector3(.014f,.19f,.445f)).localRotation=Quaternion.Euler(21,0,0);
                Part(group,trim,new Vector3(s*.077f,.565f,1.71f),new Vector3(.049f,.019f,1.21f)).localRotation=Quaternion.Euler(14,0,0);
                Part(group,trim,new Vector3(.661f*s,.255f,2.337f),new Vector3(.381f,.053f,.126f)).localRotation=Quaternion.Euler(15,0,0);
            }
            Part(group,trim,new Vector3(0,1.044f,-2.348f),new Vector3(1.07f,.061f,.15f)).localRotation=Quaternion.Euler(-36,0,0);
            MergeParts(group);group.gameObject.SetActive(false);
        }
    }
    public void Wrap(int index){
        for(int i=0;i<4;i++)wraps[i].gameObject.SetActive(i==index);
    }
    void BuildStudio(){
        bay=Group("Gridline workshop",root.transform);bay.position=Point(0)+Vector3.up*80;
        Part(bay,"444B57",Vector3.down*.135f,new Vector3(30,.27f,30));
        Paint("444B57").SetFloat("_Smoothness",.73f);
        Part(bay,"1C2431",Vector3.up*.022f,new Vector3(7.9f,.021f,7.9f),PrimitiveType.Cylinder);
        for(int i=0;i<4;i++){
            Transform wall=Group("Service wall",bay);wall.localRotation=Quaternion.Euler(0,i*90,0);
            Part(wall,"171F2A",new Vector3(0,3,-12),new Vector3(24,9,.4f));
            for(int j=-5;j<=5;j++){
                Part(wall,"344055",new Vector3(j*2,2,-11.74f),new Vector3(1.93f,3.87f,.14f));
                Part(wall,"FFFAE8",new Vector3(j*2,3.73f,-11.64f),new Vector3(1.76f,.04f,.055f));
                Part(wall,"A41832",new Vector3(j*2,.85f,-11.61f),new Vector3(1.94f,.25f,.06f));
            }
            Part(wall,"FFFAE8",new Vector3(0,.012f,-4.13f),new Vector3(8.21f,.013f,.065f));
            Part(wall,"FFFAE8",new Vector3(0,4.64f,-3.1f),new Vector3(6.4f,.07f,.23f));
            var light=Group("Softbox",wall).gameObject.AddComponent<Light>();
            light.type=LightType.Point;light.range=9;light.intensity=9;
            light.transform.localPosition=new Vector3(0,3.7f,-3);
        }
        model=Group("Driver",bay);
        const string suit="313F55",helmet="FCDD37",black="121723";
        for(int s=-1;s<=1;s+=2){
            Part(model,suit,new Vector3(.125f*s,.475f,0),new Vector3(.218f,.455f,.235f),PrimitiveType.Capsule).localRotation=Quaternion.Euler(0,0,s*4);
            Part(model,black,new Vector3(.154f*s,.078f,.051f),new Vector3(.221f,.162f,.37f),PrimitiveType.Sphere);
            Part(model,suit,new Vector3(.281f*s,1.174f,0),new Vector3(.182f,.255f,.198f),PrimitiveType.Capsule).localRotation=Quaternion.Euler(0,0,s*14);
            Part(model,suit,new Vector3(.317f*s,.9f,.058f),new Vector3(.147f,.167f,.169f),PrimitiveType.Capsule).localRotation=Quaternion.Euler(-24,0,-s*7);
            Part(model,black,new Vector3(.289f*s,.747f,.135f),new Vector3(.155f,.208f,.152f),PrimitiveType.Sphere);
            Part(model,"F6F3E7",new Vector3(.125f*s,1.219f,.151f),new Vector3(.056f,.31f,.02f)).localRotation=Quaternion.Euler(0,0,-s*22);
        }
        Part(model,suit,new Vector3(0,1.096f,0),new Vector3(.503f,.377f,.33f),PrimitiveType.Capsule);
        Part(model,black,new Vector3(0,.911f,0),new Vector3(.489f,.043f,.34f),PrimitiveType.Cylinder);
        Part(model,black,new Vector3(0,1.416f,0),new Vector3(.367f,.065f,.32f),PrimitiveType.Cylinder);
        Part(model,helmet,new Vector3(0,1.623f,.018f),new Vector3(.418f,.434f,.448f),PrimitiveType.Sphere);
        Part(model,"182A44",new Vector3(0,1.654f,.137f),new Vector3(.416f,.158f,.273f),PrimitiveType.Sphere);
        Part(model,"F6F3E7",new Vector3(0,1.71f,.112f),new Vector3(.42f,.039f,.287f),PrimitiveType.Sphere);
    }
    public bool Showroom(Camera lens,bool active,bool driver,float angle,int helmet,int suit){
        if(!active){
            if(displaying){bay.gameObject.SetActive(false);Place(new Drive(track),0);displaying=false;}
            return false;
        }
        if(bay==null)BuildStudio();
        displaying=true;bay.gameObject.SetActive(true);
        car.position=bay.position+Vector3.up*.046f;
        car.rotation=Quaternion.Euler(0,angle,0);
        model.localPosition=driver?new Vector3(1.22f,.046f,2.24f):new Vector3(-2.86f,.046f,1.45f);
        model.localRotation=Quaternion.Euler(0,driver?angle+54:14+Mathf.Sin(Time.time)*4,0);
        lens.fieldOfView=driver?34:39;
        lens.transform.position=bay.position+(driver?new Vector3(2.78f,1.31f,5.98f):new Vector3(4.9f,2.55f,8.55f));
        lens.transform.LookAt(driver?model.position+Vector3.up*.945f:bay.position+new Vector3(.32f,.73f,0));
        float shift=Mathf.Atan(.404f*lens.aspect*Mathf.Tan(lens.fieldOfView*.5f*Mathf.Deg2Rad))*Mathf.Rad2Deg;
        lens.transform.Rotate(0,-shift,0);
        return true;
    }
}
}

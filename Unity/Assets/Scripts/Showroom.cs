using UnityEngine;
namespace Gridline {
public partial class World {
    Transform bay,model;
    bool displaying;
    void Hangar(){
        var architecture=Group("Inspection bay",bay);
        var slab=Paint("47494B");slab.mainTexture=Pattern("343942");slab.mainTextureScale=Vector2.one*7;
        slab.SetFloat("_Smoothness",.48f);
        Deck(bay);
        for(int i=0;i<4;i++){
            var wall=Group("Wall",architecture);wall.localRotation=Quaternion.Euler(0,i*90,0);
            Part(wall,"26292D",new Vector3(0,4,-14),new Vector3(28,10,.24f));
            for(int j=-6;j<=6;j++){
                Part(wall,"1C1D20",new Vector3(j*2,1.3f,-13.79f),new Vector3(1.985f,2.6f,.14f));
                Part(wall,"393F46",new Vector3(j*2,4,-13.8f),new Vector3(1.84f,1.53f,.12f));
                for(int k=-1;k<=1;k++)Part(wall,"17191D",new Vector3(j*2+k*.48f,4,-13.717f),new Vector3(.034f,1.55f,.04f));
                Part(wall,"17191D",new Vector3(j*2,4,-13.71f),new Vector3(2,.047f,.04f));
                if(j%3==0)Part(wall,"101216",new Vector3(j*2,3,-13.54f),new Vector3(.21f,8,.32f));
            }
            Part(wall,"676763",new Vector3(0,2.64f,-13.68f),new Vector3(27,.036f,.036f));
            for(int j=-1;j<=1;j++){
                Part(wall,"101216",new Vector3(4*j,3.71f,-4.3f),new Vector3(3.33f,.098f,.19f));
                Part(wall,"FFFAE8",new Vector3(4*j,3.644f,-4.3f),new Vector3(3.27f,.056f,.166f));
                for(int s=-1;s<=1;s+=2)Part(wall,"22262A",new Vector3(4*j+s*1.32f,5.22f,-4.3f),new Vector3(.012f,3,.012f));
            }
            // Recessed pit cabinets and luminous inspection columns.
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<3;j++){
                    float x=side*(3.5f+j*1.45f);
                    Part(wall,"101216",new Vector3(x,.58f,-10.6f),new Vector3(1.425f,1.16f,.78f));
                    Part(wall,"676763",new Vector3(x,1.17f,-10.6f),new Vector3(1.44f,.042f,.81f));
                    for(int row=0;row<5;row++){
                        Part(wall,"393F46",new Vector3(x,.17f+row*.213f,-10.19f),new Vector3(1.33f,.193f,.035f));
                        Part(wall,"101216",new Vector3(x,.226f+row*.213f,-10.16f),new Vector3(1.18f,.029f,.034f));
                    }
                }
                Part(wall,"17191D",new Vector3(side*2.5f,1.75f,-10.5f),new Vector3(.2f,3.5f,.22f));
                Part(wall,"FFFAE8",new Vector3(side*2.5f,1.77f,-10.373f),new Vector3(.056f,3.21f,.033f));
            }
            var light=Group("Inspection light",wall).gameObject.AddComponent<Light>();
            light.type=LightType.Point;light.range=8;light.intensity=i==1?18:10;
            light.color=i==1?new Color(.75f,.85f,1):new Color(1,.97f,.93f);
            light.transform.localPosition=new Vector3(0,3,-2.8f);
        }
        MergeParts(architecture);
        Paint("26292D").mainTexture=Pattern("42516B");Paint("26292D").mainTextureScale=Vector2.one*3;
        Pilot();
    }
    public bool Showroom(Camera lens,bool active,bool driver,float angle,int helmet,int suit,int shot,bool photo,bool close,bool lineup=false,int level=0){
        seated.gameObject.SetActive(!active||!(lineup||driver));
        if(!active){
            if(displaying){
                Shader.SetGlobalFloat("_GridStudio",0);
                FreeFloor();bay.gameObject.SetActive(false);Place(new Drive(track),0);displaying=false;

            }
            return false;
        }
        if(bay==null){
            bay=Group("Gridline workshop",root.transform);bay.position=Point(0)+Vector3.up*80;
            Hangar();
        }
        Shader.SetGlobalFloat("_GridStudio",1);
        Shader.SetGlobalFloat("_GridWet",0);
        displaying=true;bay.gameObject.SetActive(true);
        key.intensity=1.05f;
        shell.localRotation=Quaternion.identity;shell.localPosition=Vector3.zero;
        car.position=bay.position+Vector3.up*.008f;
        car.rotation=Quaternion.Euler(0,driver?-42:angle,0);
        model.gameObject.SetActive(driver||lineup);
        model.localPosition=new Vector3(0,0,3.45f);
        model.localRotation=Quaternion.Euler(0,angle+1.4f*Mathf.Sin(Time.time*.85f),0);
        Vector3 aim=new Vector3(0,.64f,0),eye=new Vector3(4.9f,2.55f,8.55f);
        float fov=photo?29:33;
        if(lineup){
            car.rotation=Quaternion.Euler(0,-54+4*Mathf.Sin(Time.time*.33f),0);
            model.localPosition=new Vector3(1.44f,0,1.46f);
            model.localRotation=Quaternion.Euler(0,-11+1.6f*Mathf.Sin(Time.time*.9f),0);
            eye=new Vector3(0,1.57f,9.4f);aim=new Vector3(0,.73f,0);
            fov=Mathf.Max(21,2*Mathf.Atan(3.35f/(lens.aspect*6.6f))*Mathf.Rad2Deg);
        }else if(driver){
            aim=model.localPosition+Vector3.up*(close?1.55f:.92f);
            eye=aim+new Vector3(0,close?.075f:.22f,close?1.24f:4.05f);
            fov=close?29:32;
        }else if(shot==1){eye=new Vector3(0,13,.1f);fov=30;}
        else if(shot==2){eye=new Vector3(2.56f,.97f,5.46f);aim=new Vector3(.24f,.55f,1.29f);}
        else if(shot==3){eye=new Vector3(0,.55f,8.5f);aim=new Vector3(0,.61f,0);fov=photo?13:17;}
        else if(shot==4){eye=new Vector3(9.6f,1.04f,4.25f);fov=photo?19:29;}
        else if(shot==5){aim=new Vector3(.54f,.27f,2.26f);eye=new Vector3(1.31f,.72f,3.18f);fov=32;}
        if(lineup&&!photo){fov*=1.12f;aim.y=.31f;}
        lens.fieldOfView=fov;
        lens.transform.position=bay.position+eye;lens.transform.LookAt(bay.position+aim);
        if(!photo){
            float shift=Mathf.Atan((lineup?.27f:.404f)*lens.aspect*Mathf.Tan(fov*.5f*Mathf.Deg2Rad))*Mathf.Rad2Deg;
            lens.transform.Rotate(0,-shift,0);
        }
        FloorView(lens,level);
        return true;
    }
}
}

using UnityEngine;
namespace Gridline {
public partial class World {
    Transform rim;
    Transform[] digits=new Transform[7];
    static readonly int[] gearMask={0,6,91,79,102,109,125,7,127};
    Transform[] rpmLights=new Transform[9],embers=new Transform[14];
    Material rotors;
    void Motorsport(){
        var weave=new Texture2D(64,64,TextureFormat.RGBA32,true);
        for(int y=0;y<64;y++)for(int x=0;x<64;x++){
            int u=(x+y)/4,v=(64+x-y)/4;
            float c=((u+v/2)%2==0?.56f:.93f)+.05f*((x+y)%4);
            weave.SetPixel(x,y,new Color(c,c,c));
        }
        weave.Apply(true,true);textures.Add(weave);
        var carbon=Paint("121723");carbon.mainTexture=weave;carbon.mainTextureScale=new Vector2(7,5);
        carbon.SetFloat("_Smoothness",.54f);carbon.SetFloat("_Metallic",.35f);
        rotors=Paint("493F3F");rotors.EnableKeyword("_EMISSION");
        rim=Group("Carbon wheel",car);rim.localPosition=new Vector3(0,.962f,.864f);
        Part(rim,"121723",Vector3.zero,new Vector3(.269f,.118f,.036f));
        Part(rim,"07131B",new Vector3(0,0,-.021f),new Vector3(.151f,.073f,.009f));
        for(int s=-1;s<=1;s+=2){
            Part(rim,"121723",new Vector3(.15f*s,0,0),new Vector3(.056f,.082f,.056f),PrimitiveType.Capsule);
            Part(rim,"313F55",new Vector3(.16f*s,-.023f,-.022f),new Vector3(.083f,.128f,.099f),PrimitiveType.Sphere);
            Part(rim,"F6F3E7",new Vector3(.152f*s,-.06f,-.061f),new Vector3(.047f,.011f,.009f));
            Part(rim,"313F55",new Vector3(.13f*s,.006f,-.047f),new Vector3(.063f,.047f,.04f),PrimitiveType.Sphere);
            for(int i=0;i<3;i++)Part(rim,i==0?"FF2923":i==1?"FCDD37":"00BECC",new Vector3(.103f*s,.036f-i*.035f,-.022f),Vector3.one*.018f,PrimitiveType.Sphere);
        }
        MergeParts(rim);
        for(int j=0;j<7;j++){
            bool flat=j==0||j==3||j==6;
            float x=flat?0:j<3?.012f:-.012f;
            float y=j==0?.024f:j==3?-.024f:j==6?0:j==1||j==5?.012f:-.012f;
            digits[j]=Part(rim,"FFFAE8",new Vector3(x,y,-.028f),flat?new Vector3(.023f,.004f,.002f):new Vector3(.004f,.021f,.002f));
        }
        for(int i=0;i<9;i++)rpmLights[i]=Part(rim,i<4?"13F7AB":i<7?"FF2923":"65CCFF",new Vector3((i-4)*.018f,.049f,-.023f),new Vector3(.014f,.008f,.006f));
        var fire=Paint("FFAC45");fire.EnableKeyword("_EMISSION");fire.SetColor("_EmissionColor",new Color(4,1.2f,.19f));
        for(int i=0;i<embers.Length;i++){
            embers[i]=Part(car,"FFAC45",Vector3.zero,new Vector3(.008f,.008f,.16f));
            embers[i].GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            embers[i].gameObject.SetActive(false);
        }
    }
    public void AnimateRig(Drive d,bool cockpit,bool running){
        rim.gameObject.SetActive(cockpit);
        if(cockpit){
            for(int i=0;i<7;i++)digits[i].gameObject.SetActive((gearMask[d.Gear]&(1<<i))!=0);
            rim.localRotation=Quaternion.Euler(0,0,-(float)d.wheelAngle*310);
            for(int i=0;i<9;i++)rpmLights[i].gameObject.SetActive(d.Revs*9>i);
        }
        rotors.SetColor("_EmissionColor",new Color(3,.35f,.04f)*Mathf.InverseLerp(.32f,1,(float)d.brakeHeat));
        bool shower=running&&d.speed>20&&(d.impact>.1||d.kerb>.32&&d.speed>40);
        for(int i=0;i<embers.Length;i++){
            var e=embers[i];if(e.gameObject.activeSelf!=shower)e.gameObject.SetActive(shower);
            if(!shower)continue;
            float t=Mathf.Repeat(Time.time*(4+i%4)+i*.437f,1);
            float s=d.offset<0?-1:1;
            e.localPosition=new Vector3(s*(.81f+t*(i%5)*.07f),.055f+t*(1-t)*(.45f+i%6*.39f),-1.32f-3.5f*t);
            e.localRotation=Quaternion.Euler(17-34*t,-s*(i%4)*2,0);
        }
    }
}
public partial class GridlineGame {
    Camera mirrorCam;RenderTexture feed;
    void Mirror(bool active){
        if(!active){if(mirrorCam!=null)mirrorCam.enabled=false;return;}
        if(mirrorCam==null){
            feed=new RenderTexture(480,108,16);feed.Create();
            mirrorCam=new GameObject("Rear camera").AddComponent<Camera>();
            mirrorCam.targetTexture=feed;mirrorCam.fieldOfView=28;mirrorCam.aspect=480f/108;mirrorCam.farClipPlane=185;
            mirrorCam.depth=cam.depth-1;mirrorCam.nearClipPlane=.22f;mirrorCam.allowHDR=false;
        }
        mirrorCam.enabled=true;
        var t=world.car;mirrorCam.transform.SetPositionAndRotation(t.TransformPoint(0,1.19f,-2.45f),t.rotation*Quaternion.Euler(4,180,0));
    }
    void MirrorHud(){
        if(mirrorCam==null||!mirrorCam.enabled||feed==null||showLap>0)return;
        Rect r=new Rect(W/2-127,50,254,57);
        Fill(new Rect(r.x-3,r.y-3,260,63),Ink);
        GUI.DrawTextureWithTexCoords(r,feed,new Rect(1,0,-1,1));
    }
    void CloseFeed(){
        if(mirrorCam!=null)Destroy(mirrorCam.gameObject);
        if(feed!=null){feed.Release();Destroy(feed);}
    }
}
}

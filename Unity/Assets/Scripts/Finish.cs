using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace Gridline {
public partial class GridlineGame {
    bool high;int quality;
    Volume grade;
    MotionBlur blur;
    ColorAdjustments colour;
    Bloom glare;
    void Optics(){
        quality=PlayerPrefs.GetInt("quality8",1);
        grade=gameObject.AddComponent<Volume>();grade.isGlobal=true;grade.priority=10;
        var profile=grade.profile;
        profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
        glare=profile.Add<Bloom>();glare.threshold.Override(.95f);glare.scatter.Override(.54f);
        colour=profile.Add<ColorAdjustments>();colour.contrast.Override(6);colour.saturation.Override(-5);
        var border=profile.Add<Vignette>();border.intensity.Override(.21f);border.smoothness.Override(.51f);
        blur=profile.Add<MotionBlur>();blur.intensity.Override(0);blur.clamp.Override(.026f);
        ApplyQuality();
    }
    void ApplyQuality(){
        high=quality>0;PlayerPrefs.SetInt("quality8",quality);
        cam.GetUniversalAdditionalCameraData().renderPostProcessing=high;
        cam.farClipPlane=high?1150:550;
        PlayerPrefs.SetInt("cinema",high?1:0);
    }
    void Exposure(){
        if(!high)return;
        bool night=tracks[selected].time=="night";
        colour.postExposure.value=page==1||page==2||page==5||page==6?.24f:night?.62f:.14f;
        glare.intensity.value=page==1||page==2||page==5||page==6?.24f:night?.56f:.16f;
        blur.intensity.value=menu||paused||ended?0:.22f*Mathf.InverseLerp(20,88,(float)drive.speed);
    }
}
public partial class World {
    void Horizon(){
        var rand=new System.Random(342);
        float minX=0,maxX=0,minZ=0,maxZ=0;
        for(int i=0;i<track.Count;i++){
            Vector3 p=Point(i);
            minX=Mathf.Min(p.x,minX);maxX=Mathf.Max(p.x,maxX);
            minZ=Mathf.Min(p.z,minZ);maxZ=Mathf.Max(p.z,maxZ);
        }
        for(int side=0;side<4;side++){
            float length=side<2?maxZ-minZ:maxX-minX;
            for(float j=-60;j<length+100;j+=75){
                bool city=track.theme=="city";
                float h=rand.Next(35,125),w=city?rand.Next(18,38):rand.Next(130,265);
                float gap=rand.Next(155,245);
                var pos=side<2?new Vector3(side==0?minX-gap:maxX+gap,0,minZ+j):new Vector3(minX+j,0,side==2?minZ-gap:maxZ+gap);
                string color=city?"42516B":track.theme=="desert"?"A27C61":rand.Next(2)==0?"37514A":"455F53";
                Part(root.transform,color,pos,new Vector3(w,h*1.7f,w),city?PrimitiveType.Cube:PrimitiveType.Sphere);
            }
        }
    }
}
}

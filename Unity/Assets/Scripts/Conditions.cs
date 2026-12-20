using UnityEngine;
namespace Gridline {
public partial class World {
    Transform drops;
    Transform[] sparks=new Transform[30];
    Light key;
    float strength;
    Color horizon;
    public void Atmosphere(Light source){
        key=source;strength=key.intensity;horizon=RenderSettings.fogColor;
        var r=new System.Random(95);
        drops=Group("Rain",root.transform);
        for(int i=0;i<450;i++){
            var p=new Vector3((float)r.NextDouble()*32-16,(float)r.NextDouble()*23-8,(float)r.NextDouble()*35);
            Part(drops,"9CACBB",p,new Vector3(.009f,.34f,.009f)).localRotation=Quaternion.Euler(19,0,14);
        }
        MergeParts(drops);drops.gameObject.SetActive(false);
        var ember=Paint("FF993F");ember.EnableKeyword("_EMISSION");ember.SetColor("_EmissionColor",new Color(6,2,.32f));
        for(int i=0;i<sparks.Length;i++){
            sparks[i]=Part(root.transform,"FF993F",Vector3.zero,new Vector3(.014f,.014f,.18f));
            sparks[i].gameObject.SetActive(false);
        }
    }
    public void WeatherView(Camera cam,Drive d,float rain,float time){
        bool inside=Covered(d.Index);
        lamp.enabled=inside;
        if(inside){
            lamp.transform.position=car.position+Vector3.up*4.8f+car.forward*4;
            rain=0;
        }
        Shader.SetGlobalFloat("_GridWet",rain);
        var road=palette["343942"];
        road.color=Color.Lerp(new Color(.332f,.341f,.358f),new Color(.212f,.231f,.256f),rain);
        road.SetFloat("_Smoothness",.34f+.65f*rain);
        road.SetFloat("_BumpScale",1-rain*.75f);
        key.intensity=strength*(1-rain*.59f);
        RenderSettings.fogDensity=.0027f+.003f*rain;
        RenderSettings.fogColor=Color.Lerp(horizon,new Color(.36f,.41f,.48f),rain*.73f);
        if(sky!=null)sky.SetColor("_Horizon",RenderSettings.fogColor);
        if(drops.gameObject.activeSelf!=(rain>.12f))drops.gameObject.SetActive(rain>.12f);
        if(rain>.12f){
            drops.position=cam.transform.position+Vector3.down*Mathf.Repeat(time*16,6);
            drops.rotation=Quaternion.Euler(0,cam.transform.eulerAngles.y,0);
        }
        float intensity=Mathf.Max((float)d.impact,(float)d.kerb*Mathf.InverseLerp(17,50,(float)d.speed));
        for(int i=0;i<sparks.Length;i++){
            var t=sparks[i];bool visible=i<intensity*30&&d.speed>4;
            if(t.gameObject.activeSelf!=visible)t.gameObject.SetActive(visible);
            if(!visible)continue;
            float a=Mathf.Repeat(time*4+i*.483f,1);
            float s=d.contact?Mathf.Sign((float)d.offset):i%2==0?1:-1;
            Vector3 v=new Vector3(s*(.74f+a*(.32f+i%7*.1f)),.073f+a*(1-a)*(.42f+i%5*.54f),-1.5f-a*(2+i%4));
            t.position=car.TransformPoint(v);
            t.rotation=car.rotation*Quaternion.Euler((.5f-a)*42,-s*11,0);
        }
    }
    public void Fencing(){
        for(int side=-1;side<=1;side+=2){
            float wall=side*((float)track.width+3.28f);
            for(int k=0;k<3;k++)Strip("E0E3E7",wall-.044f,wall+.044f,.25f+k*.29f,.25f+k*.29f);
            var fence=Group("Catch fencing",root.transform);
            for(int i=0;i<track.Count;i+=3){
                if(i<56||i>track.Count-56)continue;
                var a=Point(i)+Right(i)*wall;
                var b=Point(i+3)+Right(i+3)*wall;
                Part(fence,"525B62",a+Vector3.up*1.78f,new Vector3(.078f,3.5f,.078f));
                for(int j=0;j<3;j++)
                    Part(fence,"69747B",(a+b)/2+Vector3.up*(1.6f+j*.91f),new Vector3(.026f,.026f,(b-a).magnitude)).rotation=Quaternion.LookRotation(b-a);
            }
            MergeParts(fence);
        }
    }
}
}

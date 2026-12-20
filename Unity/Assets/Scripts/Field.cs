using UnityEngine;
using System.Collections.Generic;
namespace Gridline {
public partial class World {
    public static readonly string[] Finishes={"D71938","178BFF","FF971C","21CA94","854FEA","F1F4F8"};
    readonly List<Transform> rivals=new List<Transform>();
    readonly List<Transform[]> tyres=new List<Transform[]>();
    Transform guide;
    public void Livery(int index){
        Color c;ColorUtility.TryParseHtmlString("#"+Finishes[index],out c);
        palette["D71938"].color=c;
    }
    public Transform Leader {get{return rivals.Count>0?rivals[rivals.Count-1]:car;}}
    public void RaceTrim(){
        // Give the pit fascia its own paint before changing car colours.
        guide=Group("Brake markers",root.transform);
        var boards=Group("Grid boxes",root.transform);
        for(int j=0;j<6;j++){
            int k=Mathf.RoundToInt(8*j/(float)track.step);
            var box=Group("Box",boards);
            box.position=Point(k)+Right(k)*(j%2==1?-2:2)+Vector3.up*.039f;
            box.rotation=Quaternion.LookRotation(Point(k+1)-Point(k-1));
            Part(box,"FFFFFF",new Vector3(0,0,2.95f),new Vector3(2.6f,.012f,.11f));
            for(int s=-1;s<=1;s+=2)Part(box,"FFFFFF",new Vector3(s*1.25f,0,2.4f),new Vector3(.1f,.012f,1.1f));
        }
        MergeParts(boards);
        for(int i=0;i<track.Count;i+=3){
            float peak=0;
            for(int j=0;j<=40;j+=2)peak=Mathf.Max(peak,Mathf.Abs((float)track.bend[track.Wrap(i+j)])*(1-j*.014f));
            var arrow=Group("Chevron",guide);
            arrow.position=Point(i)+Vector3.up*.056f;
            arrow.rotation=Quaternion.LookRotation(Point(i+1)-Point(i-1));
            for(int s=-1;s<=1;s+=2)
                Part(arrow,peak>.013f?"FF373A":peak>.006f?"FFBC32":"36CFA7",new Vector3(s*.24f,0,0),new Vector3(.18f,.012f,1.15f)).localRotation=Quaternion.Euler(0,-s*26,0);
        }
        MergeParts(guide);guide.gameObject.SetActive(false);
    }
    public void ShowLine(bool shown){guide.gameObject.SetActive(shown);}
    public void Field(Grid g,int paint,Club club=null){
        foreach(var old in rivals){old.gameObject.SetActive(false);Object.Destroy(old.gameObject);}
        rivals.Clear();tyres.Clear();
        for(int i=1;i<g.cars.Length;i++){
            int style=club==null?i%4:club.Drivers[club.Slot(i)].Paint/6;
            Transform rival=Object.Instantiate(car,root.transform);
            rivals.Add(rival);
            foreach(var part in rival.GetComponentsInChildren<Transform>(true))
                if(part.name.StartsWith("Livery "))part.gameObject.SetActive(part.name=="Livery "+style);
            var rims=new List<Transform>();
            foreach(var t in rival.GetComponentsInChildren<Transform>())if(t.name=="Slick")rims.Add(t);
            tyres.Add(rims.ToArray());
            foreach(var r in rival.GetComponentsInChildren<MeshRenderer>()){
                if(r.sharedMaterial==palette["D71938"]){
                    string hex=Finishes[club!=null?club.Drivers[club.Slot(i)].Paint%6:g.cars.Length==2?1-paint:(paint+i)%6];
                    var body=Paint(hex=="D71938"?"E52038":hex);
                    body.SetFloat("_Smoothness",.79f);body.SetFloat("_Metallic",.28f);
                    r.sharedMaterial=body;
                }
                if(r.sharedMaterial==palette["FF2923"])r.sharedMaterial=Paint("D12322");
            }
        }
        Rivals(g,0);
    }
    public void Rivals(Grid g,float dt){
        for(int j=0;j<rivals.Count;j++){
            var t=rivals[j];var d=g.cars[j+1];int i=d.Index;
            float f=(float)(d.progress/track.step-i);
            Vector3 p=Vector3.Lerp(Point(i),Point(i+1),f)+Vector3.Lerp(Right(i),Right(i+1),f)*(float)d.offset+Vector3.up*.04f;
            bool show=g.times[j+1]==0&&(p-car.position).sqrMagnitude<160000;
            if(t.gameObject.activeSelf!=show)t.gameObject.SetActive(show);
            if(!show)continue;
            t.position=p;
            t.rotation=Quaternion.LookRotation(Vector3.Lerp(Point(i+1)-Point(i-1),Point(i+2)-Point(i),f))*Quaternion.Euler(0,(float)d.heading*Mathf.Rad2Deg,0);
            foreach(var tyre in tyres[j])tyre.Rotate(Vector3.right,(float)d.speed*dt*Mathf.Rad2Deg/.36f);
        }
    }
}
}

using UnityEngine;
namespace Gridline {
public partial class World {
    readonly int[] bore={-1,-1};
    const int Span=42;
    Light lamp;
    public bool Covered(int i){
        foreach(int k in bore)if(k>=0&&i>=k&&i<=k+Span)return true;
        return false;
    }
    void Underpasses(){
        float width=(float)track.width+3.6f;
        lamp=Group("Tunnel illumination",root.transform).gameObject.AddComponent<Light>();
        lamp.type=LightType.Point;lamp.range=21;lamp.intensity=74;lamp.enabled=false;
        var strip=Paint("C6F2FE");strip.EnableKeyword("_EMISSION");
        strip.SetColor("_EmissionColor",new Color(1.25f,2.3f,3.1f));
        for(int section=0;section<2;section++){
            float best=float.MaxValue;
            for(int k=96+section*track.Count/2;k<(section+1)*track.Count/2-98;k+=4){
                float score=0;
                for(int j=k;j<k+Span;j++){
                    score+=Mathf.Abs((float)track.bend[j]);
                    if(Mathf.Abs(Point(j).y)>.05f)score+=4;
                }
                if(score>=best||score>1.02f)continue;
                bool safe=true;
                for(int j=k;j<=k+Span&&safe;j+=6)
                    for(int m=0;m<track.Count;m+=4)
                        if(Mathf.Abs(j-m)>18&&(Point(j)-Point(m)).sqrMagnitude<32*32){safe=false;break;}
                if(safe){best=score;bore[section]=k;}
            }
            int first=bore[section];if(first<0)continue;
            Transform tunnel=Group("Underpass",root.transform);
            for(int j=0;j<Span;j+=2){
                Vector3 a=Point(first+j),b=Point(first+j+2);
                Transform seg=Group("Segment",tunnel);
                seg.position=(a+b)*.5f;seg.rotation=Quaternion.LookRotation(b-a);
                float len=Vector3.Distance(a,b)+.45f;
                Part(seg,"252D38",new Vector3(0,6.96f,0),new Vector3(width*2+2,.5f,len));
                for(int side=-1;side<=1;side+=2){
                    Part(seg,j%4==0?"455468":"384659",new Vector3(side*width,3.45f,0),new Vector3(.49f,7,len));
                    Part(seg,"172436",new Vector3(side*(width-.85f),6.29f,0),new Vector3(2,.45f,len)).localRotation=Quaternion.Euler(0,0,-side*37);
                    Part(seg,"FFB314",new Vector3(side*(width-.325f),1.35f,0),new Vector3(.12f,.26f,len));
                    Part(seg,"C6F2FE",new Vector3(side*(width*.58f),6.61f,0),new Vector3(.24f,.083f,len-.82f));
                    if(j%6==0)Part(seg,"C6F2FE",new Vector3(side*(width-.34f),3.1f,0),new Vector3(.09f,2.3f,.11f));
                }
                if(j==0||j==Span-2)Part(seg,"C6F2FE",new Vector3(0,6.44f,0),new Vector3(width*2,.105f,.22f));
            }
            MergeParts(tunnel);
        }
    }
}
}

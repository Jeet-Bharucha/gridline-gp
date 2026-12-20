using System;
namespace Gridline {
[Serializable]
public class Career {
    public string driver="RIVER";
    public int skin;
    public int credits=1200,prints=2,owned=1,chassis,helmet,suit,round,titles,season=1,starts;
    public int[] motor=new int[3],aero=new int[3],points=new int[6];
    public static readonly int[] Calendar={0,6,9,2,4,5,7,8,1,3};
    public static readonly string[] Cars={"APEX 01","VECTOR 02","NOVA 03"};
    public int Rank {get{int n=1;for(int i=1;i<6;i++)if(points[i]>points[0])n++;return n;}}
    public string Select(int i){
        if(i<0||i>2)return "Invalid chassis";
        if((owned&(1<<i))==0){
            if(credits<1200*i||prints<3*i)return "Earn more credits or blueprints by finishing races";
            credits-=1200*i;prints-=3*i;owned|=1<<i;
        }
        chassis=i;return "Selected "+Cars[i];
    }
    public string Upgrade(bool engine){
        var a=engine?motor:aero;int level=a[chassis],cost=(level+1)*300;
        if(level>=3)return "Maximum level reached";
        if(credits<cost||prints<1)return "Requires "+cost+" credits and one blueprint";
        credits-=cost;prints--;a[chassis]++;return "Upgrade installed";
    }
    public void Tune(Drive d){
        d.power=1+motor[chassis]*.025+(chassis==1?.044:chassis==2?.025:0);
        d.downforce=1+aero[chassis]*.018+(chassis==2?.052:chassis==1?.01:0);
    }
    public static int Cash(int place){return place==1?1500:place==2?1000:place==3?650:Math.Max(200,350+(6-place)*90);}
    public static int Parts(int place){return place==1?5:place==2?3:place==3?2:1;}
    public string Award(int place){
        starts++;credits+=Cash(place);prints+=Parts(place);
        return "+"+Cash(place)+" CR    +"+Parts(place)+" BP";
    }
    public string Reward(int[] order,bool championship){
        int rank=Array.IndexOf(order,0);
        string text=Award(rank+1);
        if(championship){
            int[] awards={25,18,15,12,10,8};
            for(int i=0;i<6;i++)points[order[i]]+=awards[i];
            round++;text+="    +"+awards[rank]+" PTS";
            if(round==Calendar.Length){
                if(Rank==1){titles++;credits+=1500;text+="   TITLE +1500 CR";}
                else text+="   SEASON P"+Rank;
            }
        }
        return text;
    }
    public void NextSeason(){
        if(round!=Calendar.Length)return;
        round=0;season++;Array.Clear(points,0,points.Length);
    }
}
}

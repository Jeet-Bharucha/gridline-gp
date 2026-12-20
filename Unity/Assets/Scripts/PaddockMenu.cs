using UnityEngine;
using System;
namespace Gridline {
public partial class GridlineGame {
    Career profile;
    const string SaveKey="gridline.career.v5";
    int page,weather,compound;
    bool seasonRace;
    string notice="",prize="";
    static readonly string[] rubber={"SOFT","HARD","WET"};
    static readonly string[] skies={"CLEAR","RAIN","DYNAMIC"};
    static readonly string[] names={"YOU","KAI","MILA","ARI","EVAN","NICO"};
    void Restore(){
        try{profile=PlayerPrefs.HasKey(SaveKey)?JsonUtility.FromJson<Career>(PlayerPrefs.GetString(SaveKey)):new Career();}catch{profile=null;}
        if(profile==null||profile.points==null||profile.points.Length!=6||profile.motor==null||profile.motor.Length!=3||profile.aero==null||profile.aero.Length!=3||profile.driver==null||profile.chassis<0||profile.chassis>2||profile.round<0||profile.round>10)profile=new Career();
        LoadPilot();
        profile.skin=Mathf.Clamp(profile.skin,0,5);
        int saved=PlayerPrefs.GetInt("gp81.design",-1);
        if(saved>=0&&saved<Design.Count)design=Design.Decode(saved);
        else design=new Design{trim=profile.skin==2?9:profile.skin==3?6:5,number=7};
        paint=Mathf.Clamp(PlayerPrefs.GetInt("gp5.paint",1),0,11);names[0]=profile.driver;
    }
    void SaveCareer(){
        if(string.IsNullOrWhiteSpace(profile.driver))profile.driver="RIVER";
        SavePilot();
        names[0]=profile.driver.ToUpperInvariant();
        PlayerPrefs.SetInt("gp81.design",CurrentDesign.Code);PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(profile));PlayerPrefs.SetInt("gp5.paint",paint);PlayerPrefs.Save();
    }
    void ApplyCar(){FitPilot();world.Dress(world.car,0,CurrentDesign);world.Custom(profile.helmet,profile.suit,profile.chassis);}
    void Garage(){
        if(page==1||page==2||page==5){Workshop();return;}
        float left=(W-924)/2,top=(H-452)/2;
        Fill(new Rect(left,top,924,452),Ink);
        Label(new Rect(left+24,top+12,680,45),"GRIDLINE    /    "+profile.credits+" CR     "+profile.prints+" BP",24,Color.white);
        if(Button(new Rect(left+764,top+12,140,44),"DONE",true)){SaveCareer();ApplyCar();page=0;return;}
        string[] tabs={"GARAGE","DRIVER","CAREER","STRATEGY"};
        for(int i=0;i<4;i++)if(Button(new Rect(left+24+i*221,top+69,214,46),tabs[i],page==i+1)){page=i+1;notice="";}
        float x=left+24,y=top+132;
        if(page==3){
            int[] ids={0,1,2,3,4,5};Array.Sort(ids,(a,b)=>profile.points[b].CompareTo(profile.points[a]));
            for(int i=0;i<6;i++){
                int k=ids[i];
                Label(new Rect(x,y+i*37,392,36),(i+1)+"    "+names[k]+"     "+profile.points[k]+" PTS",20,k==0?Accent:Color.white);
            }
            Label(new Rect(x+400,y,460,49),"SEASON "+profile.season+"    /    "+profile.titles+" TITLES",23,Color.white);
            bool done=profile.round>=10;
            Label(new Rect(x+400,y+55,470,44),done?"FINAL RANK   P"+profile.Rank:"ROUND "+(profile.round+1)+"    "+tracks[Career.Calendar[profile.round]].name,19,Soft);
            Label(new Rect(x+400,y+103,460,38),"3 LAPS    /    SPORT    /    CHANGING SKY",16,Soft);
            if(Button(new Rect(x+400,y+160,466,60),done?"NEW SEASON":"RACE ROUND",true)){
                if(done){profile.NextSeason();SaveCareer();return;}
                SaveCareer();page=0;mode=1;laps=3;pace=1;weather=2;
                Load(Career.Calendar[profile.round]);seasonRace=true;Begin(false);
            }
        }else{
            Label(new Rect(x,y,700,35),"GRAND PRIX WEATHER",17,Soft);
            for(int i=0;i<3;i++){
                if(Button(new Rect(x+294*i,y+42,282,52),skies[i],weather==i))weather=i;
                if(Button(new Rect(x+294*i,y+151,282,52),rubber[i],compound==i))compound=i;
            }
            Label(new Rect(x,y+107,820,37),"STARTING TYRES    /    Soft for pace, hard for endurance, wet for rain",17,Soft);
            Label(new Rect(x,y+215,850,32),"Book before 320 m to the line. Guided stop on the left after the line. No final-lap entry.",17,Soft);
        }
        Label(new Rect(x,top+391,890,43),notice!=""?notice:"Race to earn credits and blueprints. Garage upgrades apply to GP and career.",17,Soft);
    }
    void SetupStrategy(){
        prize="";
        if(mode!=1)return;
        profile.Tune(drive);grid.weather=weather;
        for(int i=0;i<grid.cars.Length;i++){
            Drive d=grid.cars[i];d.strategy=true;d.compound=i==0?compound:weather==1?2:i%2;d.nextTyre=d.compound;
        }
    }
    void PitHud(){
        if(mode!=1)return;
        float x=W-226;
        Fill(new Rect(x,77,210,78),Ink);
        Label(new Rect(x+10,78,200,25),rubber[drive.compound]+"   "+Mathf.RoundToInt(100*(float)(1-drive.wear))+"% LEFT",15,Color.white);
        Label(new Rect(x+10,103,200,23),"DAMAGE   "+(int)(drive.damage*100)+"%",15,Soft);
        Label(new Rect(x+10,126,200,23),"RAIN   "+(int)(grid.rain*100)+"%",15,Soft);
        if(drive.service>0){
            Fill(new Rect(W/2-153,145,306,56),Ink);
            Label(new Rect(W/2-153,145,306,56),"SERVICE   "+drive.service.ToString("F1")+" s",23,Color.white,TextAnchor.MiddleCenter);
        }else{
            if(drive.InLane||!drive.CanBook(laps)&&!drive.pit){
                Fill(new Rect(x,162,210,44),Ink);
                Label(new Rect(x,162,210,44),drive.InLane?(drive.pit?"PIT IN   /   80 km/h":"PIT EXIT"):drive.laps+1>=laps?"FINAL LAP":"ENTRY CLOSED",16,Soft,TextAnchor.MiddleCenter);
                return;
            }
            if(Button(new Rect(x,162,99,44),drive.pit?"CANCEL":"PIT",drive.pit))drive.pit=!drive.pit;
            if(drive.pit){
                Fill(new Rect(x,210,210,29),Ink);
                Label(new Rect(x+8,210,202,29),"ENTRY   "+Math.Max(0,(int)(drive.road.length-drive.progress-Drive.Entry))+" m",16,Mint);
            }
            if(Button(new Rect(x+104,162,106,44),rubber[drive.nextTyre]))drive.nextTyre=(drive.nextTyre+1)%3;
        }
    }
}
}

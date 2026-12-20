using UnityEngine;
namespace Gridline {
public partial class GridlineGame {
    float spinView=-34;
    static readonly string[] finishes={"FACTORY","POLAR STRIPE","GOLD RUSH","CARBON SLASH"};
    void Workshop(){
        float x=18,y=(H-460)/2;
        Fill(new Rect(x,y,380,460),Ink);Fill(new Rect(x,y,5,460),Accent);
        x+=17;
        Label(new Rect(x,y+7,348,34),profile.credits+" CR     /     "+profile.prints+" BP",19,Soft);
        if(Button(new Rect(x,y+48,168,41),"GARAGE",page==1))page=1;
        if(Button(new Rect(x+178,y+48,168,41),"DRIVER",page==2))page=2;
        if(page==1){
            for(int i=0;i<3;i++){
                bool selectedCar=profile.chassis==i;
                string tagText=selectedCar?"ACTIVE":(profile.owned&(1<<i))!=0?"USE":(1200*i)+" CR + "+(3*i)+" BP";
                if(Button(new Rect(x,y+100+i*43,346,38),Career.Cars[i]+"    /    "+tagText,selectedCar)){
                    notice=profile.Select(i);SaveCareer();ApplyCar();
                }
            }
            for(int i=0;i<2;i++){
                int lv=(i==0?profile.motor:profile.aero)[profile.chassis];
                if(Button(new Rect(x,y+235+i*42,346,37),(i==0?"ENGINE":"AERO")+" "+lv+"/3    "+(lv==3?"MAX":300*(lv+1)+" CR + 1 BP"))){
                    notice=profile.Upgrade(i==0);SaveCareer();
                }
            }
            if(Button(new Rect(x,y+324,346,44),"SKIN   /   "+finishes[profile.skin])){
                profile.skin=(profile.skin+1)%4;ApplyCar();SaveCareer();
            }
        }else{
            Label(new Rect(x,y+98,346,31),"DRIVER NAME",16,Soft);
            profile.driver=GUI.TextField(new Rect(x,y+134,346,48),profile.driver,10,new GUIStyle(GUI.skin.textField){fontSize=21});
            if(Button(new Rect(x,y+196,346,57),"HELMET   /   "+shades[profile.helmet])){profile.helmet=(profile.helmet+1)%6;ApplyCar();}
            if(Button(new Rect(x,y+265,346,57),"SUIT   /   "+shades[profile.suit])){profile.suit=(profile.suit+1)%6;ApplyCar();}
            Label(new Rect(x,y+328,345,40),"Body paint",16,Soft);
        }
        for(int i=0;i<6;i++){
            Color c;ColorUtility.TryParseHtmlString("#"+World.Finishes[i],out c);
            Rect r=new Rect(x+i*58,y+379,53,36);
            if(i==paint)Fill(new Rect(r.x-2,r.y-2,57,40),Color.white);
            Fill(r,c);if(GUI.Button(r,GUIContent.none,GUIStyle.none)){paint=i;ApplyCar();}
        }
        Label(new Rect(x,y+418,353,40),notice==""?shades[paint]+"    /    "+finishes[profile.skin]:notice,14,Soft);
        if(Button(new Rect(416,14,145,44),"CAREER")){SaveCareer();page=3;notice="";}
        if(Button(new Rect(570,14,160,44),"STRATEGY")){SaveCareer();page=4;notice="";}
        if(Button(new Rect(W-175,14,159,44),"DONE",true)){SaveCareer();ApplyCar();page=0;}
        if(GUI.RepeatButton(new Rect(W-338,H-66,155,48),"ROTATE LEFT"))spinView-=Time.deltaTime*47;
        if(GUI.RepeatButton(new Rect(W-174,H-66,158,48),"ROTATE RIGHT"))spinView+=Time.deltaTime*47;
        Label(new Rect(414,H-68,W-758,50),page==1?Career.Cars[profile.chassis]:profile.driver,20,Color.white);
    }
}
}

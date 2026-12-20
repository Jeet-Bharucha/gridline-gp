using UnityEngine;
namespace Gridline {
public partial class GridlineGame {
    float spinView=0;
    int garageShot=3;
    bool photo,closePilot,visor;
    int face,tone,hair,dye,piping;
    static readonly string[] composites={"PARTS","TRIM","BODY","FULL"};
    static readonly string[] haircuts={"CROP","SWEEP","CURL"};
    void LoadPilot(){
        int Pick(string k,int max,int start=0)=>Mathf.Clamp(PlayerPrefs.GetInt("pilot82."+k,start),0,max);
        face=Pick("face",2);tone=Pick("tone",5,2);hair=Pick("cut",2,1);dye=Pick("dye",5);piping=Pick("stripe",11,5);
        visor=Pick("visor",1)==1;
    }
    void SavePilot(){
        PlayerPrefs.SetInt("pilot82.face",face);PlayerPrefs.SetInt("pilot82.tone",tone);
        PlayerPrefs.SetInt("pilot82.cut",hair);PlayerPrefs.SetInt("pilot82.dye",dye);
        PlayerPrefs.SetInt("pilot82.stripe",piping);PlayerPrefs.SetInt("pilot82.visor",visor?1:0);
    }
    void FitPilot(){world.Identity(face,tone,hair,dye,piping,visor);}
    void DriverPanel(float x,float y){
        profile.driver=GUI.TextField(new Rect(x,y,346,43),profile.driver,10,new GUIStyle(GUI.skin.textField){fontSize=21});
        bool Pick(int i,string label)=>Button(new Rect(x+i%2*177,y+51+i/2*56,169,49),label);
        if(Pick(0,"FACE   "+(face+1))){face=(face+1)%3;visor=false;closePilot=true;}
        if(Pick(1,"SKIN   "+(tone+1))){tone=(tone+1)%6;visor=false;}
        if(Pick(2,haircuts[hair])){hair=(hair+1)%3;visor=false;closePilot=true;}
        if(Pick(3,"HAIR TONE  "+(dye+1))){dye=(dye+1)%6;visor=false;}
        if(Pick(4,"SUIT   "+shades[CurrentDesign.StudioTeam==0&&profile.suit==1?6:profile.suit])){profile.suit=(profile.suit+1)%6;closePilot=false;ApplyCar();}
        if(Pick(5,"TRIM   "+shades[piping])){piping=(piping+1)%12;closePilot=false;}
        if(Pick(6,visor?"HELMET ON":"HELMET OFF"))visor=!visor;
        if(Pick(7,"LID   "+shades[CurrentDesign.StudioTeam==0&&profile.helmet==1?7:profile.helmet])){profile.helmet=(profile.helmet+1)%6;visor=true;ApplyCar();}
        if(Pick(8,closePilot?"FULL BODY":"PORTRAIT"))closePilot=!closePilot;
        if(Pick(9,"FACE FRONT"))spinView=0;
    }
    Design design;
    Design CurrentDesign {
        get{
            var d=design;d.body=paint;d.pattern=profile.skin;
            d.suit=profile.suit;d.helmet=profile.helmet;d.kit=profile.chassis;
            return d;
        }
    }
    static readonly string[] finishes={"FACTORY","TWIN STRIPE","APEX","SLASH","RIPPLE","CHECKER"};
    static readonly string[] gloss={"GLOSS","SATIN","METALLIC"};
    static readonly string[] wheelFinishes={"ONYX","GOLD","SILVER","TRIM"};
    static readonly string[] lenses={"FULL CAR","OVERHEAD","NOSE","FRONT","SIDE","DETAIL"};
    bool trimMode;
    void LiveryPanel(float x,float y){
        if(Button(new Rect(x,y,168,40),"BODY",!trimMode))trimMode=false;
        if(Button(new Rect(x+178,y,168,40),"TRIM",trimMode))trimMode=true;
        for(int i=0;i<12;i++){
            ColorUtility.TryParseHtmlString("#"+World.Finishes[i],out var c);
            Rect r=new Rect(x+(i%6)*58,y+48+i/6*42,53,36);
            if(i==(trimMode?design.trim:paint))Fill(new Rect(r.x-2,r.y-2,57,40),Color.white);
            Fill(r,c);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)){
                if(trimMode){design.trim=i;if(design.carbon==1||design.carbon==3)design.carbon=design.carbon==3?2:0;}
                else {paint=i;if(design.carbon>=2)design.carbon=design.carbon==3?1:0;}
                ApplyCar();
            }
        }
        if(Button(new Rect(x,y+135,346,41),"WRAP   /   "+finishes[profile.skin])){
            profile.skin=(profile.skin+1)%6;ApplyCar();
        }
        if(Button(new Rect(x,y+183,163,41),gloss[design.finish])){design.finish=(design.finish+1)%3;ApplyCar();}
        if(Button(new Rect(x+169,y+183,177,41),"RIM  "+wheelFinishes[design.rims])){design.rims=(design.rims+1)%4;ApplyCar();}
        Label(new Rect(x,y+230,346,30),"RACE NUMBER",16,Soft);
        for(int j=0;j<2;j++){
            int digit=j==0?design.number/10:design.number%10;
            if(Button(new Rect(x+88*j,y+263,81,45),digit+"  +")){
                design.number+= (digit==9?-9:1)*(j==0?10:1);ApplyCar();
            }
        }
        if(Button(new Rect(x+176,y+263,170,45),"RESET LOOK")){
            design=new Design{trim=5,number=7};paint=1;profile.skin=0;ApplyCar();
        }
        if(Button(new Rect(x,y+314,346,39),"CARBON  /  "+composites[design.carbon])){
            design.CycleCarbon();garageShot=2;spinView=0;ApplyCar();
        }
    }
    float receiptUntil;
    string receipt;
    bool saveError;
    void ConfirmChange(string message,bool purchase){
        saveError=false;
        try{
            SaveCareer();
            if(PlayerPrefs.GetInt("gp81.design",-1)!=CurrentDesign.Code)
                throw new System.InvalidOperationException("Livery readback failed");
            receipt=message;
            if(sound){till.pitch=purchase?1f:1.19f;till.PlayOneShot(coin,purchase?.85f:.46f);}
        }catch(System.Exception error){
            Debug.LogException(error);saveError=true;receipt="SAVE FAILED    /    Check storage and retry";
        }
        receiptUntil=Time.unscaledTime+(saveError?6:2);
    }
    void Workshop(){
        if(photo){
            if(GUI.Button(new Rect(0,0,W,H),GUIContent.none,GUIStyle.none))photo=false;
            return;
        }
        int oldCode=CurrentDesign.Code,oldCredits=profile.credits;
        int oldPilot=face+3*(tone+6*(hair+3*(dye+6*(piping+(visor?12:0)))));
        float x=18,y=(H-460)/2;
        Fill(new Rect(x,y,380,460),Ink);Fill(new Rect(x,y,5,460),Accent);
        x+=17;
        Label(new Rect(x,y+7,348,34),profile.credits+" CR     /     "+profile.prints+" BP",19,Soft);
        if(Button(new Rect(x,y+48,110,41),"CARS",page==1)){page=1;notice="";}
        if(Button(new Rect(x+118,y+48,110,41),"LIVERY",page==5)){page=5;notice="";}
        if(Button(new Rect(x+236,y+48,110,41),"DRIVER",page==2)){page=2;spinView=0;notice="";}
        if(page==5)LiveryPanel(x,y+100);
        else if(page==1){
            for(int i=0;i<3;i++){
                bool selectedCar=profile.chassis==i;
                string tagText=selectedCar?"ACTIVE":(profile.owned&(1<<i))!=0?"USE":(1200*i)+" CR + "+(3*i)+" BP";
                if(Button(new Rect(x,y+100+i*43,346,38),Career.Cars[i]+"    /    "+tagText,selectedCar)){
                    notice=profile.Select(i);ApplyCar();
                }
            }
            for(int i=0;i<2;i++){
                int lv=(i==0?profile.motor:profile.aero)[profile.chassis];
                if(Button(new Rect(x,y+235+i*42,346,37),(i==0?"ENGINE":"AERO")+" "+lv+"/3    "+(lv==3?"MAX":300*(lv+1)+" CR + 1 BP"))){
                    notice=profile.Upgrade(i==0);
                }
            }
            if(Button(new Rect(x,y+324,346,44),"SKIN   /   "+finishes[profile.skin])){
                page=5;notice="";
            }
        }else DriverPanel(x,y+100);
        if(page==1)for(int i=0;i<6;i++){
            Color c;ColorUtility.TryParseHtmlString("#"+World.Finishes[i],out c);
            Rect r=new Rect(x+i*58,y+379,53,36);
            if(i==paint)Fill(new Rect(r.x-2,r.y-2,57,40),Color.white);
            Fill(r,c);if(GUI.Button(r,GUIContent.none,GUIStyle.none)){paint=i;if(design.carbon>=2)design.carbon=0;ApplyCar();}
        }
        int paid=oldCredits-profile.credits;
        if(paid>0)ConfirmChange("INSTALLED    /    -"+paid+" CR    /    SAVED",true);
        else if(oldCode!=CurrentDesign.Code||oldPilot!=face+3*(tone+6*(hair+3*(dye+6*(piping+(visor?12:0))))))
            ConfirmChange(page==5?"SAVED    /    CARBON   "+composites[design.carbon]:"SAVED    /    "+(page==2?"DRIVER":"CAR"),false);
        if(receiptUntil>Time.unscaledTime){
            Fill(new Rect(416,67,W-432,37),Ink);
            Label(new Rect(416,67,W-432,37),receipt,18,saveError?new Color(1,.37f,.32f):Mint,TextAnchor.MiddleCenter);
        }
        if(page==1)Label(new Rect(x,y+418,353,40),notice==""?shades[paint]+"    /    "+finishes[profile.skin]:notice,14,Soft);
        if(Button(new Rect(416,14,145,44),"CAREER")){SaveCareer();page=3;notice="";}
        if(Button(new Rect(570,14,160,44),"STRATEGY")){SaveCareer();page=4;notice="";}
        if(Button(new Rect(736,14,W-918,44),"PHOTO"))photo=true;
        if(Button(new Rect(W-175,14,159,44),"DONE",true)){SaveCareer();ApplyCar();page=0;}
        if(page!=2&&Button(new Rect(416,H-66,220,48),"VIEW  /  "+lenses[garageShot])){
            garageShot=(garageShot+1)%lenses.Length;spinView=garageShot==0?-34:garageShot==2?24:0;
        }
        if(GUI.RepeatButton(new Rect(W-338,H-66,155,48),"ROTATE LEFT"))spinView-=Time.deltaTime*47;
        if(GUI.RepeatButton(new Rect(W-174,H-66,158,48),"ROTATE RIGHT"))spinView+=Time.deltaTime*47;
        if(page==2)Label(new Rect(414,H-68,W-758,50),page==1?Career.Cars[profile.chassis]:profile.driver,20,Color.white);
    }
}
}

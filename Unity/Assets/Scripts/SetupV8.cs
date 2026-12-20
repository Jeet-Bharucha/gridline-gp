using UnityEngine;
namespace Gridline {
public partial class GridlineGame {
    static readonly Color Mint=new Color(.28f,.97f,.8f);
    int steeringMode,difficulty=1,wingSetting,response=1,balance=1,frontSet=1,rearSet=1;
    bool manual,analog,haptics,reference,telemetry=true;
    float tiltZero,currentWheel,vibrateAfter;
    int[] settings;
    void LoadTuning(){
        settings=new[]{0,1,1,1,1,1,1,0,0,0,1};
        for(int i=0;i<settings.Length;i++)settings[i]=Mathf.Clamp(PlayerPrefs.GetInt("setup8."+i,settings[i]),0,i>=7?1:2);
        steeringMode=TouchUI?settings[0]:0;difficulty=settings[1];wingSetting=settings[2]-1;response=settings[3];balance=settings[4];frontSet=settings[5];rearSet=settings[6];
        manual=settings[7]>0;analog=settings[8]>0;haptics=settings[9]>0;telemetry=settings[10]>0;
    }
    void SaveTuning(){
        settings=new[]{steeringMode,difficulty,wingSetting+1,response,balance,frontSet,rearSet,manual?1:0,analog?1:0,haptics?1:0,telemetry?1:0};
        for(int i=0;i<settings.Length;i++)PlayerPrefs.SetInt("setup8."+i,settings[i]);
        PlayerPrefs.Save();ResetRun();
    }
    void ConfigureDrive(){
        drive.player=true;drive.manual=manual;drive.difficulty=difficulty;
        drive.sensitivity=.76+.24*response;drive.wing=wingSetting;drive.bias=.52+.04*balance;
        drive.frontPsi=21+frontSet;drive.rearPsi=19+rearSet;
        currentWheel=0;
        if(TouchUI&&steeringMode==2)tiltZero=Input.acceleration.x;
    }
    void HelpPanel(){
        if(reference){ReferencePanel();return;}
        float x=W/2-434,y=H/2-225;
        Fill(new Rect(x,y,868,450),Ink);Fill(new Rect(x,y,868,4),Mint);
        Label(new Rect(x+22,y+11,410,44),"DRIVER SETUP   /   08",27,Color.white);
        Label(new Rect(x+470,y+12,370,42),"TAP TO CYCLE    /    LOCAL PROFILE",15,Soft,TextAnchor.MiddleRight);
        string[] options={
            "HANDLING    "+new[]{"ARCADE","SPORT","SIM"}[difficulty],
            "RESPONSE    "+new[]{"SMOOTH","QUICK","SHARP"}[response],
            "GEARS    "+(manual?"MANUAL":"AUTO"),
            "WING    "+new[]{"LOW","BALANCED","HIGH"}[wingSetting+1],
            "FRONT BIAS    "+(52+4*balance)+"%",
            "TYRE DATA    "+(telemetry?"ON":"OFF"),
            "FRONT    "+(21+frontSet)+" PSI","REAR    "+(19+rearSet)+" PSI",
            TouchUI?"STEER    "+new[]{"BUTTONS","SLIDE","TILT"}[steeringMode]:"KEYS    A / D   OR   ARROWS",
            TouchUI?"PEDALS    "+(analog?"ANALOG":"BUTTONS"):"GEARS    Q / E",
            TouchUI?"VIBRATION    "+(haptics?"ON":"OFF"):"PEDALS    W / S",
            "HOW TO PLAY"
        };
        for(int i=0;i<12;i++){
            Rect r=new Rect(x+22+i%3*277,y+63+i/3*60,269,51);
            if(!TouchUI&&i>=8&&i<11){Label(r,options[i],16,Soft,TextAnchor.MiddleCenter);continue;}
            if(!Button(r,options[i]))continue;
            switch(i){
                case 0:difficulty=(difficulty+1)%3;break;
                case 1:response=(response+1)%3;break;
                case 2:manual=!manual;break;
                case 3:wingSetting=wingSetting==1?-1:wingSetting+1;break;
                case 4:balance=(balance+1)%3;break;
                case 5:telemetry=!telemetry;break;
                case 6:frontSet=(frontSet+1)%3;break;
                case 7:rearSet=(rearSet+1)%3;break;
                case 8:steeringMode=(steeringMode+1)%3;break;
                case 9:analog=!analog;break;
                case 10:haptics=!haptics;break;
                case 11:reference=true;break;
            }
        }
        Label(new Rect(x+24,y+304,822,32),new[]{"Arcade softens tyre effects and prevents lockups and wheelspin.","Sport gives moderate tyre effects and traction loss.","Sim gives full tyre effects. Ease off the brake as you turn."}[difficulty],17,Mint);
        Label(new Rect(x+24,y+336,822,30),TouchUI?"Tilt centers at race start. Slide from the middle. Analog pedals add pressure toward the top.":"W / S pedals    A / D steer    Space boost    C camera    B pit    P pause    Q / E shift",16,Soft);
        if(Button(new Rect(x+22,y+378,824,53),"SAVE AND RETURN",true)){SaveTuning();help=false;}
    }
    Rect Strip { get{return new Rect(16,H-121,242,103);} }
    float Pedal(int n){
        if(!TouchUI||!analog)return 1;
        Rect r=Pad(n);
        for(int i=0;i<Input.touchCount;i++){
            var t=Input.GetTouch(i);Vector2 p=ToUI(t.position);
            if(t.phase!=TouchPhase.Canceled&&t.phase!=TouchPhase.Ended&&r.Contains(p))return Mathf.Clamp((r.yMax-p.y)/r.height*1.24f,.1f,1);
        }
        return 1;
    }
    float Steering(bool left,bool right,float dt){
        float target=(right?1:0)-(left?1:0);
        if(TouchUI&&steeringMode!=0){
            target=0;
            if(steeringMode==2)target=(Input.acceleration.x-tiltZero)*2.35f;
            else for(int i=0;i<Input.touchCount;i++){
                var t=Input.GetTouch(i);var p=ToUI(t.position);
                if(t.phase!=TouchPhase.Ended&&t.phase!=TouchPhase.Canceled&&Strip.Contains(p)){target=(p.x-Strip.center.x)/98;break;}
            }
            target=Mathf.Sign(target)*Mathf.InverseLerp(.067f,1,Mathf.Abs(target));
        }
        currentWheel=target;return target;
    }
    void Feedback(){
        if(!TouchUI||!haptics||Time.time<vibrateAfter)return;
        if(drive.impact>.32||drive.kerb>.42&&drive.speed>20){
             
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
            vibrateAfter=Time.time+1.2f;
        }
    }
    void Instruments(){
        if(TouchUI&&steeringMode!=0){
            Rect r=Strip;Fill(r,Ink);
            Label(new Rect(r.x,r.y+5,r.width,40),steeringMode==1?"SLIDE TO STEER":"TILT TO STEER",17,Soft,TextAnchor.MiddleCenter);
            Fill(new Rect(r.x+18,r.y+65,206,5),Slate);
            Fill(new Rect(r.center.x-8+currentWheel*98,r.y+51,16,33),Mint);
        }
        if(TouchUI&&manual){
            if(Button(new Rect(16,H-181,110,50),"G -"))drive.Shift(-1);
            if(Button(new Rect(140,H-181,118,50),"G +"))drive.Shift(1);
        }
        float x=TouchUI?W/2-161:W-306;
        if(telemetry){
            float y=H-(TouchUI?91:139);
            Fill(new Rect(x,y,TouchUI?322:288,28),Ink);
            for(int j=0;j<4;j++){
                float t=(float)drive.temp[j];
                Label(new Rect(x+6+j*70,y,70,27),new[]{"FL ","FR ","RL ","RR "}[j]+Mathf.RoundToInt(t),14,t<65?Soft:t>108?Accent:Mint);
            }
        }
        string warning=drive.locking>.1?"LOCKUP":drive.spinLoss>.21?"WHEELSPIN":drive.wake?"SLIPSTREAM":"";
        if(warning!=""){Fill(new Rect(W/2-77,12,154,32),Ink);Label(new Rect(W/2-77,12,154,32),warning,16,Mint,TextAnchor.MiddleCenter);}
    }
}
}

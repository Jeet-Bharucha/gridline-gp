using UnityEngine;
namespace Gridline {
public partial class GridlineGame {
    bool help;
    bool TouchUI {get{return Application.isMobilePlatform;}}
    static readonly string[] controls={"LEFT","RIGHT","BRAKE","GAS"};
    void ReferencePanel(){
        float x=(W-730)/2,y=(H-425)/2;
        Fill(new Rect(x,y,730,425),Ink);Fill(new Rect(x,y,8,425),Accent);
        Label(new Rect(x+32,y+15,665,48),TouchUI?"TOUCH CONTROLS":"KEYBOARD CONTROLS",30,Color.white);
        string[] keys=TouchUI?new[]{steeringMode==0?"LEFT / RIGHT":steeringMode==1?"SLIDE":"TILT","GAS / BRAKE","HOLD ERS BOOST","PIT","CAM","PAUSE"}:new[]{"A / D   or   arrows","W / S   or   up / down","HOLD SPACE","B","C","P / ESC    /    R"};
        string[] action={"Steer left and right","Accelerate and brake","ERS boost above 54 km/h","Request pit service in Grand Prix","Change camera","Pause / restart in solo races"};
        for(int i=0;i<6;i++){
            Label(new Rect(x+32,y+71+i*37,231,36),keys[i],18,Soft);
            Label(new Rect(x+280,y+71+i*37,431,36),action[i],19,Color.white);
        }
        Label(new Rect(x+32,y+294,671,50),TouchUI?"Manual gears: tap - / +. With analog pedals, slide up to add pressure.":"Q / E shift down / up. Hold Space with gas for boost. Esc leaves multiplayer.",16,Soft);
        if(Button(new Rect(x+32,y+352,665,54),"BACK TO SETUP",true))reference=false;
    }
    void SpeedPanel(string surface){
        float x=TouchUI?W/2-161:W-306,y=H-60;
        Fill(new Rect(x,y,TouchUI?322:288,49),Ink);
        float width=TouchUI?322:288;
        Fill(new Rect(x,y-4,width,3),Slate);
        Fill(new Rect(x,y-4,width*(float)drive.throttleInput,3),Mint);
        Fill(new Rect(x,y-4,width*(float)drive.brakeInput,3),Accent);
        Label(new Rect(x+11,y,162,46),Mathf.RoundToInt((float)drive.speed*3.6f)+" km/h",23,Color.white);
        Label(new Rect(x+142,y,140,46),(manual?"M":"G")+drive.Gear+"  "+(surface=="TRACK"?((int)drive.RPM)+" RPM":surface),16,drive.contact?Accent:Soft);
        for(int j=0;j<18;j++){
            float seg=(TouchUI?322:288)/18f;
            Fill(new Rect(x+j*seg,y+43,seg-2,5),drive.Revs*18>j?(j<10?Mint:j<15?Accent:Color.cyan):Slate);
        }
    }
    void Tower(){
        if(mode==0)return;
        int[] order=grid.Order();
        float x=153;
        int first=Mathf.Clamp(System.Array.IndexOf(order,0)-3,0,Mathf.Max(0,order.Length-8));
        for(int i=first;i<Mathf.Min(first+8,order.Length);i++){
            float y=96+(i-first)*25;
            int k=order[i];
            Fill(new Rect(x,y,149,24),k==0?Accent:Ink);
            Fill(new Rect(x,y,29,25),k==0?Accent:Color.Lerp(Slate,Mint,.24f));
            Label(new Rect(x+7,y,25,25),(i+1).ToString(),15,Color.white);
            Label(new Rect(x+36,y,111,25),club!=null?club.Drivers[club.Slot(k)].Tag+"  "+club.Drivers[club.Slot(k)].Name:mode==2&&k==1?"FRIEND":names[k],club!=null?11:14,Color.white);
        }
    }
}
}

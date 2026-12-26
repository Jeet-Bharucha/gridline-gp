using UnityEngine;
using System;

namespace Gridline {
public partial class GridlineGame : MonoBehaviour {
    Circuit[] tracks;
    World world;
    Drive drive;
    Camera cam;
    int selected,view,previous;
    bool paused,menu=true,assist,braking,traction,sound=true;
    float countdown,showLap;
    double record;
    Rect safe;
    float scale;
    static readonly Color Ink=new Color(.032f,.043f,.075f,.94f);
    static readonly Color Accent=new Color(.91f,.09f,.19f);
    static readonly Color Soft=new Color(.72f,.79f,.89f);
    static readonly Color Slate=new Color(.11f,.15f,.21f,.95f);
    string RecordKey {get{return "trial8."+balance+"."+frontSet+"."+rearSet+"."+difficulty+"."+manual+"."+wingSetting+"."+tracks[selected].id+"."+assist+"."+braking+"."+traction;}}
    void Start(){
        Application.targetFrameRate=60;
        Input.multiTouchEnabled=true;
        Screen.sleepTimeout=SleepTimeout.NeverSleep;
        tracks=Circuit.Read(Resources.Load<TextAsset>("Circuits").text);
        cam=gameObject.AddComponent<Camera>();cam.clearFlags=CameraClearFlags.Skybox;
        cam.nearClipPlane=.08f;cam.farClipPlane=1200;
        if(FindAnyObjectByType<AudioListener>()==null)gameObject.AddComponent<AudioListener>();
        LoadTuning();Restore();teamTag=PlayerPrefs.GetString("gp6.club","GP");help=!TouchUI;Optics();AudioStart();LoadMusic();
        Load(Mathf.Max(0,Array.FindIndex(tracks,t=>t.id=="sgp")));
    }
    void Load(int id){
        if(world!=null)world.Remove();
        selected=(id+tracks.Length)%tracks.Length;world=new World(tracks[selected]);
        cam.backgroundColor=RenderSettings.fogColor;BakeMap(tracks[selected]);
        ResetRun();menu=true;ApplyCar();
    }
    Texture2D map;
    Vector2[] route;
    void BakeMap(Circuit t){
        if(map!=null)Destroy(map);
        map=MapArt(t,out route,true);
    }
    readonly Texture2D[] maps=new Texture2D[10];
    Texture2D MapArt(Circuit t,out Vector2[] route,bool sectors){
        const int n=320;
        route=new Vector2[t.Count];
        var lo=Vector2.positiveInfinity;var hi=Vector2.negativeInfinity;
        for(int i=0;i<t.Count;i++){
            route[i]=new Vector2((float)t.x[i],(float)t.z[i]);
            lo=Vector2.Min(lo,route[i]);hi=Vector2.Max(hi,route[i]);
        }
        var pixels=new Color32[n*n];
        float ratio=(n-32)/Mathf.Max(hi.x-lo.x,hi.y-lo.y);
        for(int i=0;i<t.Count;i++){
            route[i]=(route[i]-(hi+lo)*.5f)*ratio+Vector2.one*(n/2);
            int k=Mathf.RoundToInt(route[i].x)+n*Mathf.RoundToInt(route[i].y);
            for(int x=-4;x<=4;x++)for(int y=-4;y<=4;y++)
                if(x*x+y*y<=16)pixels[k+x+y*n]=!sectors?new Color32(223,231,243,255):
                    i*3<t.Count?new Color32(66,235,195,255):i*3<2*t.Count?new Color32(255,190,53,255):new Color32(120,164,255,255);
        }
        if(sectors){
            int k=Mathf.RoundToInt(route[0].x)+n*Mathf.RoundToInt(route[0].y);
            for(int x=-10;x<=10;x++)for(int y=-10;y<=10;y++)
                pixels[k+x+y*n]=Mathf.Max(Mathf.Abs(x),Mathf.Abs(y))>7?Color.white:Accent;
        }
        var map=new Texture2D(n,n,TextureFormat.RGBA32,true);
        map.SetPixels32(pixels);map.Apply(true,true);return map;
    }
    void DrawMap(float x,float y,float size){
        Fill(new Rect(x,y,size,size),new Color(.02f,.035f,.065f,.78f));
        GUI.DrawTexture(new Rect(x,y,size,size),map);
        if(!menu&&grid!=null)for(int i=1;i<grid.cars.Length;i++){
            Vector2 dot=route[grid.cars[i].Index]*(size/map.width);
            Fill(new Rect(x+dot.x-3,y+size-dot.y-3,6,6),new Color(1,.69f,.09f));
        }
        Vector2 pt=route[drive.Index]*(size/map.width);
        Fill(new Rect(x+pt.x-6,y+size-pt.y-6,12,12),Color.white);
        Fill(new Rect(x+pt.x-4,y+size-pt.y-4,8,8),Accent);
    }
    void ResetRun(){
        ClearResult();
        drive=new Drive(tracks[selected]);drive.Assisted=assist;drive.BrakeAssist=braking;drive.Traction=traction;ConfigureDrive();
        previous=0;paused=false;countdown=3;showLap=0;
        record=PlayerPrefs.GetFloat(RecordKey,0);
        world.Place(drive,0);
    }
    void OnApplicationPause(bool lost){if(lost&&!menu){if(Connected&&!awarded)Back("Connection interrupted.");else if(!ended)paused=true;}}
    void Layout(){
        Rect a=Screen.safeArea;
        scale=Mathf.Min(a.width/1000f,a.height/480f);
        safe=new Rect(a.x,Screen.height-a.yMax,a.width,a.height);
    }
    float W {get{return safe.width/scale;}}
    float H {get{return safe.height/scale;}}
    Rect Pad(int i){return new Rect(i<2?16+126*i:W-262+126*(i-2),H-121,116,103);}
    bool Held(int index){
        if(!TouchUI)return false;
        Rect r=index==4?Energy:Pad(index);
        for(int i=0;i<Input.touchCount;i++){
            Touch t=Input.GetTouch(i);
            if(t.phase!=TouchPhase.Ended && t.phase!=TouchPhase.Canceled && r.Contains(ToUI(t.position)))return true;
        }
        return Input.touchCount==0 && Input.GetMouseButton(0) && r.Contains(ToUI(Input.mousePosition));
    }
    Vector2 ToUI(Vector2 p){return new Vector2(p.x-safe.x,Screen.height-p.y-safe.y)/scale;}
    void Update(){
        Layout();
        if(help&&Input.GetKeyDown(KeyCode.Return)){SaveTuning();help=reference=false;}
        if(menu)return;
        if(club!=null&&!ClubUpdate())return;
        if(link!=null&&!Network())return;
        if(ended){ResolveFinish();return;}
        if(Input.GetKeyDown(KeyCode.Escape)||(!Connected&&Input.GetKeyDown(KeyCode.P))){
            if(Connected){Back();return;}
            paused=!paused;
        }
        if(paused)return;
        if(mode==1&&Input.GetKeyDown(KeyCode.T))drive.Traction=!drive.Traction;
        if(mode==1&&Input.GetKeyDown(KeyCode.F))drive.ToggleWing();
        if(Input.GetKeyDown(KeyCode.C))view=(view+1)%4;
        if(mode==1&&(drive.pit&&!drive.InLane||drive.CanBook(laps))&&Input.GetKeyDown(KeyCode.B))drive.pit=!drive.pit;
        if(!Connected&&Input.GetKeyDown(KeyCode.R)){Begin(false);return;}
        float dt=Mathf.Min(Time.deltaTime,.066f);
        if(!Connected)countdown-=dt;showLap-=dt;
        if(countdown>0||dt<=0)return;
        bool l=Held(0)||Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow);
        bool r=Held(1)||Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow);
        bool b=Held(2)||Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow);
        bool a=Held(3)||Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow);
        int steps=Mathf.Max(1,Mathf.CeilToInt(dt*100));
        bool boost=mode!=0&&(Held(4)||Input.GetKey(KeyCode.Space));
        float steering=Steering(l,r,dt);
        if(Input.GetKeyDown(KeyCode.E))drive.Shift(1);
        if(Input.GetKeyDown(KeyCode.Q))drive.Shift(-1);
        for(int i=0;i<steps&&grid.times[0]==0;i++)grid.Tick(dt/steps,steering,a&&!b?Pedal(3):0,b?Pedal(2):0,boost,mode==2);
        Feedback();
        world.Rivals(grid,dt);ended=grid.times[0]>0;if(ended&&mode==1)ResolveFinish();
        if(ended&&mode==2){
            grid.times[0]=Math.Max(.001,Time.realtimeSinceStartupAsDouble-(club!=null?club.Start:link.Start));
            if(club!=null)ClubUpdate();else Network();
        }
        if(menu)return;
        if(drive.laps>previous){
            showLap=4;previous=drive.laps;
            if(mode==0&&(record==0||drive.lastLap<record)){
                record=drive.lastLap;PlayerPrefs.SetFloat(RecordKey,(float)record);PlayerPrefs.Save();
            }
        }
        world.Place(drive,dt);
    }
    void LateUpdate(){
        Exposure();AudioMix();
        bool racing=!menu&&!waiting&&!ended&&!paused&&countdown<=1.1f&&drive.service<=0;
        world.AnimateRig(drive,racing&&view==1,racing);
        Mirror(racing&&high&&quality==2&&countdown<-.6f&&view!=3);
        Transform t=world.car;
        if(page==2)FitPilot();
        if(world.Showroom(cam,page==6||page==1||page==2||page==5,page==2,spinView,profile.helmet,profile.suit,garageShot,page==6?wideTeam:photo,closePilot,page==6,page==6&&!liveTeam?0:quality))return;
        world.WeatherView(cam,drive,menu||waiting||ended?0:(float)grid.rain,Time.time);
        if(awarded){world.Ceremony(cam,SinceFlag);return;}
        if(!menu&&!waiting&&!ended&&countdown>1.1f){
            float phase=Mathf.Clamp01((4-countdown)/2.9f);
            if(phase<.48f&&mode==1){
                var lead=world.Leader;
                cam.fieldOfView=36;
                cam.transform.position=lead.TransformPoint(new Vector3(3.6f-phase*2,1.46f,6.7f));
                cam.transform.LookAt(lead.position+Vector3.up*.59f);
                return;
            }
            cam.fieldOfView=36;
            cam.transform.position=t.TransformPoint(new Vector3(-4.1f+phase*1.65f,1.58f+phase*.4f,7.4f-phase*2.3f));
            cam.transform.LookAt(t.position+Vector3.up*.53f);return;
        }
        if(!menu&&drive.service>0){
            cam.fieldOfView=45;cam.transform.position=t.TransformPoint(new Vector3(4.8f,2.7f,4.1f));cam.transform.LookAt(t.position+Vector3.up*.48f);return;
        }
        if(!menu&&view==3){
            cam.fieldOfView=41;cam.transform.position=t.TransformPoint(new Vector3(-3.12f,1.48f,6.32f));cam.transform.LookAt(t.position+Vector3.up*.59f);return;
        }
        if(menu){
            float angle=.91f+.19f*Mathf.Sin(Time.time*.19f);
            cam.fieldOfView=38;
            cam.transform.position=t.TransformPoint(new Vector3(Mathf.Sin(angle)*9.7f,1.31f,Mathf.Cos(angle)*9.7f));
            cam.transform.LookAt(t.position+Vector3.up*.54f);
            cam.transform.Rotate(0,-12,0);
        }else{
            Vector3 p=view==0?new Vector3(0,2.03f,-6.68f):view==1?new Vector3(0,1.17f,.48f):new Vector3(0,4.2f,-11);
            cam.fieldOfView=(view==0?49:62)+(float)drive.speed*.083f;
            float vibration=(float)(drive.impact*.028+drive.kerb*.009)*Mathf.Clamp01((float)drive.speed/15);
            if(view==1){
                p.x-=Mathf.Clamp((float)drive.wheelAngle*.16f,-.038f,.038f);
                p.z-=Mathf.Clamp((float)drive.acceleration*.0013f,-.033f,.018f);
            }
            p.y+=vibration*Mathf.Sin(Time.time*89);
            cam.transform.position=t.TransformPoint(p);
            cam.transform.LookAt(t.TransformPoint(new Vector3(view==0?(float)drive.wheelAngle*2:0,view==0?.36f:.84f,view==1?6:7)));
        }
    }
    void Fill(Rect r,Color c){
        GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void Label(Rect r,string text,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft){
        var style=new GUIStyle(GUI.skin.label){fontSize=size,fontStyle=FontStyle.Bold,alignment=align};
        style.normal.textColor=color;GUI.Label(r,text,style);
    }
    bool Button(Rect r,string text,bool main=false){
        Fill(r,main?Accent:Slate);Label(r,text,r.width==114?16:19,Color.white,TextAnchor.MiddleCenter);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    string TimeText(double s){
        if(s<=0)return "--:--.---";
        long ms=(long)Math.Round(s*1000);
        return (ms/60000).ToString("00")+":"+(ms/1000%60).ToString("00")+"."+(ms%1000).ToString("000");
    }
    void OnGUI(){
        if(world==null)return;
        Layout();if(scale<=0)return;
        var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3(safe.x,safe.y,0),Quaternion.identity,Vector3.one*scale);
        if(awarded){if(showStage)ShowResult();else Results();}
        else if(choosing)CircuitPicker();
        else if(help)HelpPanel();
        else if(clubSetup||club!=null&&(waiting||ended))ClubPanel();
        else if(page==6)TeamStudio();
        else if(page>0)Garage();
        else if(waiting||ended)Overlay();
        else if(menu){
            DrawMap(W-166,14,150);
            if(Button(new Rect(440,64,182,42),"DRIVER SETUP"))help=true;
            if(Button(new Rect(636,64,182,42),"CLAN RACE",true)){if(laps==2)laps=3;clubSetup=true;roomNote="";}
            if(Button(new Rect(636,14,182,42),"GARAGE",true)){page=1;notice="";}
            if(Button(new Rect(440,14,182,42),quality==0?"FX   /   LITE":quality==1?"FX   /   SPORT":"FX   /   ULTRA")){quality=(quality+1)%3;ApplyQuality();}
            if(Button(new Rect(440,114,378,44),"NIGHT SPRINT     /     2 LAPS     /     8 CARS")){
                int circuit=Array.FindIndex(tracks,t=>t.id=="sgp");
                if(circuit>=0){
                    seasonRace=false;mode=1;laps=2;view=0;
                    if(selected!=circuit)Load(circuit);
                    Begin(false);GUI.matrix=old;return;
                }
            }
            float top=(H-442)/2;
            Fill(new Rect(14,top,410,442),Ink);
            Fill(new Rect(14,top,6,442),Accent);
            Label(new Rect(40,top+13,234,64),"GRIDLINE GP",31,Color.white);
            if(Button(new Rect(273,top+22,121,45),"TEAMS",true))OpenTeams();
            Label(new Rect(42,top+75,345,30), "V11.0    /    "+modes[mode]+"    /    "+(selected+1).ToString("00")+"    OF    10",16,Soft);
            Label(new Rect(40,top+110,378,44),tracks[selected].name,25,Color.white);
            Label(new Rect(42,top+145,360,26),(tracks[selected].length/1000).ToString("F3")+" km     "+tracks[selected].time.ToUpperInvariant(),18,Soft);
            if(Button(new Rect(40,top+193,354,46),"CHANGE CIRCUIT")){preview=selected;choosing=true;}
            if(Button(new Rect(40,top+249,114,46),assist?"STEER ON":"STEER OFF",assist)){assist=!assist;ResetRun();}
            if(Button(new Rect(160,top+249,114,46),braking?"BRAKE ON":"BRAKE OFF",braking)){braking=!braking;ResetRun();}
            if(Button(new Rect(280,top+249,114,46),traction?"TC ON":"TC OFF",traction)){traction=!traction;ResetRun();}
            Label(new Rect(40,top+171,350,22),"DRIVER ASSISTS",13,Soft);
            Options();
            if(mode!=0){if(Button(new Rect(40,top+301,354,42),laps+" LAP(S)    /    CHANGE"))laps=laps==1&&mode==1?2:laps<=2?3:laps==3?5:1;}
            else Label(new Rect(40,top+300,360,44),"PERSONAL BEST    "+TimeText(record),17,Soft);
            if(Button(new Rect(40,top+351,354,63),mode==2?"HOST DUEL":"START SESSION",true))Begin(mode==2);
        }else{
            Fill(new Rect(16,14,312,77),Ink);
            Label(new Rect(31,20,289,32),"LAP "+(drive.laps+1)+(mode==0?"":"/"+laps)+"    "+TimeText(drive.clock),23,Color.white);
            Label(new Rect(31,52,289,28),mode==0?"BEST    "+TimeText(record):"TOTAL    "+TimeText(grid.elapsed),17,Soft);
            if(Button(new Rect(W-338,15,101,48),sound?"MUTE":"SOUND"))sound=!sound;
            if(Button(new Rect(W-227,15,98,48),"CAM"))view=(view+1)%4;
            if(Button(new Rect(W-120,15,104,48),mode==2?"LEAVE":paused?"RESUME":"PAUSE")){if(mode==2){Back();GUI.matrix=old;return;}paused=!paused;}
            if(paused){
                Fill(new Rect(W/2-169,H/2-118,338,236),Ink);
                if(Button(new Rect(W/2-149,H/2-98,298,58),"RESUME",true))paused=false;
                if(Button(new Rect(W/2-149,H/2-29,298,58),"RESTART"))Begin(false);
                if(Button(new Rect(W/2-149,H/2+40,298,58),"CIRCUITS"))Back();
            }else{
                MirrorHud();DrawMap(16,98,124);RaceHud();PitHud();Tower();
                if(countdown>0){
                    Fill(new Rect(W/2-137,76,274,55),Ink);
                    for(int lamp=0;lamp<5;lamp++)Fill(new Rect(W/2-122+lamp*51,86,39,35),4-countdown>=lamp*.8f?Accent:Slate);
                }else if(countdown>-.6f||showLap>0){
                    string msg=showLap>0?(drive.lastLap==drive.best?"BEST   ":"LAP   ")+TimeText(drive.lastLap):"GO";
                    Fill(new Rect(W/2-138,76,276,66),Ink);
                    Label(new Rect(W/2-138,76,276,66),msg,24,Color.white,TextAnchor.MiddleCenter);
                }
                if(countdown<-.6f){
                    int n=drive.sectors;
                    for(int j=0;j<3;j++)Fill(new Rect(23+j*101,84,96,4),j<n?Mint:j==n?Color.white:Slate);
                    if(drive.splitAge<4&&n>0&&showLap<=0){
                        Fill(new Rect(W/2-135,78,270,46),Ink);
                        Label(new Rect(W/2-135,78,270,46),"S"+n+"   "+drive.splits[n-1].ToString("F3")+"    "+drive.splitDelta.ToString("+0.000;-0.000;BEST"),19,drive.splitDelta<=0?Mint:Color.white,TextAnchor.MiddleCenter);
                    }
                    if(showLap>0&&drive.laps>1)Label(new Rect(W/2-138,119,276,22),drive.lapDelta.ToString("+0.000;-0.000;EQUAL")+"   vs prior best",13,drive.lapDelta<=0?Mint:Soft,TextAnchor.MiddleCenter);
                }
                Instruments(); if(TouchUI)for(int i=steeringMode==0?0:2;i<4;i++){
                    Rect p=Pad(i);Fill(p,Held(i)?Accent:new Color(.025f,.048f,.084f,.72f));Fill(new Rect(p.x,p.yMax-5,p.width*(Held(i)&&i>=2?Pedal(i):1),5),i==3?Mint:i==2?Accent:Soft);
                    Label(p,controls[i],21,Color.white,TextAnchor.MiddleCenter);
                }
                string surface=drive.contact?"WALL":drive.runoff>.02?"RUNOFF":drive.kerb>.02?"KERB":"TRACK";
                SpeedPanel(surface);
            }
        }
        GUI.matrix=old;
    }
}
}

using UnityEngine;
using System;
using System.Net;
using System.Net.Sockets;
namespace Gridline {
public partial class GridlineGame {
    Grid grid;
    Duel link;
    int mode=1,laps=3,pace=1,paint;
    string invite="",relay="127.0.0.1";
    bool online;
    bool line,ended,waiting,host;
    string address="192.168.1.",status="",local="";
    double remote;
    static readonly string[] modes={"TIME TRIAL","GRAND PRIX","FRIEND DUEL"};
    static readonly string[] levels={"ROOKIE","SPORT","PRO"};
    static readonly string[] shades={"ROSSO","COBALT","PAPAYA","JADE","VIOLET","PEARL","ONYX","CYAN","PINK","GOLD","SILVER","LIME"};
    void Disconnect(){
        CloseClub();
        if(link!=null)link.Dispose();
        link=null;waiting=false;
    }
    void OnDestroy(){ReleasePosters();foreach(var art in maps)if(art!=null)Destroy(art);if(map!=null)Destroy(map);if(coin!=null)Destroy(coin);CloseFeed();Disconnect();}
    void Back(string message=""){
        seasonRace=false;world.ClearStage();Disconnect();menu=true;ended=false;paused=false;status=message;
        grid=null;world.Field(new Grid(drive,0,1,0),paint);
        world.ShowLine(false);ApplyCar();ResetRun();
    }
    void Begin(bool server){
        SaveCareer();world.ClearStage();Disconnect();ResetRun();host=server;ended=false;status="";remote=0;
        if(mode==2){
            try{
                local="";
                if(server&&!online){
                    foreach(var ip in Dns.GetHostAddresses(Dns.GetHostName()))
                        if(Duel.Local(ip)&&!IPAddress.IsLoopback(ip)){local=ip.ToString();break;}
                    if(local=="")local="Check Wi-Fi settings for IPv4";
                }
                link=online?new Duel(relay,invite,server,selected,laps,Time.realtimeSinceStartupAsDouble):new Duel(server?null:address,selected,laps,Time.realtimeSinceStartupAsDouble);
                waiting=true;
            }catch(Exception){Back(online?"Enter relay IPv4 and 8-digit invite.":"Check local IPv4 and UDP port 41786.");return;}
        }
        int color=paint;
        ApplyCar();
        grid=new Grid(drive,mode==1?(seasonRace?5:7):mode==2?1:0,mode==0?int.MaxValue:laps,pace);
        if(mode==2){drive.offset=host?2:-2;grid.cars[1].offset=-drive.offset;grid.cars[1].progress=0;}
        SetupStrategy();world.Place(drive,0);world.Field(grid,color);world.ShowLine(line);
        menu=false;lastGear=0;lastLight=-1;countdown=4;
    }
    bool Network(){
        double now=Time.realtimeSinceStartupAsDouble;
        try{link.Poll(now,drive,grid.times[0]);}
        catch(SocketException){if(awarded){Disconnect();return false;}Back("Connection failed. Check local network access.");return false;}
        if(link.Lost){
            if(ended){Disconnect();return false;}
            Back("Peer timed out. Check network and room.");return false;
        }
        waiting=!link.Ready;
        if(waiting)return false;
        countdown=(float)(link.Start-now);
        var d=grid.cars[1];
        float f=1-Mathf.Exp(-Time.unscaledDeltaTime*19);
        remote+=(link.Distance-remote)*f;
        d.laps=(int)(remote/d.road.length);d.progress=remote-d.laps*d.road.length;
        d.offset+=(link.Offset-d.offset)*f;d.heading+=(link.Heading-d.heading)*f;
        d.speed=link.Speed;grid.times[1]=link.Finish;
        return true;
    }
    void Options(){
        float a=H-129;
        Fill(new Rect(440,a-10,W-455,128),Ink);
        float cell=(W-493)/3;
        for(int i=0;i<3;i++)if(Button(new Rect(449+i*(cell+8),a,cell,44),modes[i],mode==i)){mode=i;if(mode==2&&laps==2)laps=3;status="";}
        if(mode==2){
            if(Button(new Rect(449,a-99,cell,43),online?"ONLINE":"LOCAL WI-FI",online))online=!online;
            if(online){
                Label(new Rect(457+cell,a-99,cell,43),"8-DIGIT INVITE",15,Soft);
                invite=GUI.TextField(new Rect(465+cell*2,a-99,cell,43),invite,8,new GUIStyle(GUI.skin.textField){fontSize=18});
                relay=GUI.TextField(new Rect(449,a+53,cell,46),relay,15,new GUIStyle(GUI.skin.textField){fontSize=16,alignment=TextAnchor.MiddleCenter});
            }else address=GUI.TextField(new Rect(449,a+53,cell,46),address,15,new GUIStyle(GUI.skin.textField){fontSize=16,alignment=TextAnchor.MiddleCenter});
            if(Button(new Rect(457+cell,a+53,cell,46),online?"JOIN ROOM":"JOIN IP"))Begin(false);
        }else{
            if(Button(new Rect(449,a+53,cell,46),shades[paint])){paint=(paint+1)%12;ApplyCar();SaveCareer();}
            if(Button(new Rect(457+cell,a+53,cell,46),mode==1?"AI  "+levels[pace]:"CAM  "+(view+1))){
                if(mode==1)pace=(pace+1)%3;else view=(view+1)%4;
            }
        }
        if(Button(new Rect(465+cell*2,a+53,cell,46),line?"LINE ON":"LINE OFF",line))line=!line;
        string msg=status!=""?status:mode==2?(online?"Enter relay IPv4 below. Match track, laps and invite.":"Match track and laps. Host or enter the host IP to join."):mode==1?Career.Cars[profile.chassis]+"   /   "+skies[weather]+"   /   "+rubber[compound]+"   /   PADDOCK FOR OPTIONS":"";
        if(msg!=""){
            Fill(new Rect(440,a-46,W-455,36),Ink);
            Label(new Rect(450,a-46,W-476,36),msg,15,Soft);
        }
    }
    void Overlay(){
        float x=W/2-237,y=H/2-113;
        Fill(new Rect(x,y,474,226),Ink);Fill(new Rect(x,y,474,5),Accent);
        string title=waiting?(host?"HOSTING DUEL":"CONNECTING"):mode==2&&grid.times[1]==0?"FINISHED":"P"+grid.Position+"  /  "+grid.cars.Length;
        Label(new Rect(x+16,y+15,442,58),title,35,Color.white,TextAnchor.MiddleCenter);
        string detail=waiting?(online?"Relay    "+relay:host?"Host IP   "+local:"Joining   "+address):tracks[selected].name+"    /    "+TimeText(grid.times[0]);
        Label(new Rect(x+10,y+72,454,34),detail,20,Soft,TextAnchor.MiddleCenter);
        string note=waiting?(link.Mismatch?"Choose the same track and lap count.":tracks[selected].name+"   /   "+laps+" LAP(S)"):mode==2?(grid.times[1]>0?"Rival   "+TimeText(grid.times[1]):link==null?"Peer disconnected. Result unavailable.":"Stay connected for the other driver."):"Fastest lap   "+TimeText(drive.best);
        Label(new Rect(x+10,y+109,454,32),note,17,Soft,TextAnchor.MiddleCenter);
        if(Button(new Rect(x+80,y+154,314,52),waiting?"CANCEL":"RETURN TO PADDOCK",true))Back();
    }
    Rect Energy {get{return new Rect(W-185,H-181,165,49);}}
    void RaceHud(){
        if(mode==0)return;
        if(mode==1){
            float x=W/2-149,y=H-(TouchUI?143:119);
            bool ready=drive.DrsReady;
            if(Button(new Rect(x,y,156,46),drive.drs?"DRS OPEN":ready?(TouchUI?"DRS READY":"F   DRS READY"):"DRS LOCK",drive.drs||ready))drive.ToggleWing();
            if(Button(new Rect(x+162,y,136,46),(TouchUI?"":"T   ")+(drive.Traction?"TC ON":"TC OFF"),drive.Traction))drive.Traction=!drive.Traction;
        }
        Fill(new Rect(16,228,125,50),Ink);
        Label(new Rect(16,228,125,50),"P"+grid.Position+" / "+grid.cars.Length,23,Color.white,TextAnchor.MiddleCenter);
        Rect r=TouchUI?Energy:new Rect(W-226,H-107,208,40);Fill(r,grid.deploy?Accent:Ink);
        Label(r,TouchUI?"HOLD ERS BOOST":grid.tow?"TOW + SPACE BOOST":"SPACE   /   ERS BOOST",17,Color.white,TextAnchor.MiddleCenter);
        Fill(new Rect(r.x,r.yMax-5,r.width*(float)grid.charge,5),new Color(.25f,.96f,.76f));
    }
}
}

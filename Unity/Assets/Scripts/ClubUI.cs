using UnityEngine;
using System;
using System.Net;
using System.Net.Sockets;
namespace Gridline {
public partial class GridlineGame {
    Club club;
    Club.Server room;
    bool clubSetup,clubSaved;
    float copiedUntil;
    string teamTag="GP",pin="",clubIP="127.0.0.1",roomNote="";
    bool Connected {get{return club!=null||link!=null;}}
    void CloseClub(){
        if(club!=null)club.Dispose();club=null;
        if(room!=null)room.Dispose();room=null;
    }
    void JoinClub(bool make){
        try{
            SaveCareer();ResetRun();teamTag=Club.Clean(teamTag,4);pin=Club.Clean(pin,8);
            if(make){
                if(pin.Length!=8)pin=UnityEngine.Random.Range(10000000,99999999).ToString();
                room=new Club.Server(pin);
                local="Check Wi-Fi IPv4";
                foreach(var ip in Dns.GetHostAddresses(Dns.GetHostName()))
                    if(Duel.Local(ip)&&!IPAddress.IsLoopback(ip)){local=ip.ToString();break;}
            }
            club=new Club(make?"127.0.0.1":clubIP,pin,selected,laps,profile.driver,teamTag,CurrentDesign.Code,Time.realtimeSinceStartupAsDouble);
            PlayerPrefs.SetString("gp6.club",teamTag);PlayerPrefs.Save();
            clubSaved=false;host=make;mode=2;waiting=true;menu=false;clubSetup=false;ended=false;status="";grid=null;
        }catch(Exception){CloseClub();roomNote="Check driver, teamTag, IP, invite and port 41788.";}
    }
    string Entry(float x,float y,string title,string value,int len){
        Label(new Rect(x,y,340,27),title,16,Soft);
        return GUI.TextField(new Rect(x,y+31,340,45),value,len,new GUIStyle(GUI.skin.textField){fontSize=19,alignment=TextAnchor.MiddleLeft});
    }
    void ClubPanel(){
        float x=W/2-385,y=H/2-214;
        Fill(new Rect(x,y,770,428),Ink);Fill(new Rect(x,y,770,5),Accent);
        Label(new Rect(x+26,y+15,695,43),"CLAN GRID    /    "+tracks[selected].name+"    /    "+laps+" LAPS",23,Color.white);
        if(clubSetup){
            profile.driver=Entry(x+25,y+70,"DRIVER",profile.driver,10);
            teamTag=Entry(x+401,y+70,"CLAN TAG   /   SAME TAG = TEAM",teamTag,4);
            clubIP=Entry(x+25,y+172,"HOST IPv4   /   JOIN ONLY",clubIP,15);
            pin=Entry(x+401,y+172,"INVITE   /   HOST CAN LEAVE BLANK",pin,8);
            Label(new Rect(x+25,y+260,718,36),roomNote==""?"2-12 drivers. Match track, laps and invite. Choose a tag to create or join a clan.":roomNote,16,Soft);
            string key="club6."+Club.Clean(teamTag,4);
            Label(new Rect(x+25,y+297,718,34),"ON THIS DEVICE    /    "+PlayerPrefs.GetInt(key+".starts")+" COMPLETED    /    "+PlayerPrefs.GetInt(key+".score")+" CLAN POINTS",15,Color.white);
            if(Button(new Rect(x+25,y+345,175,56),"BACK"))clubSetup=false;
            if(Button(new Rect(x+218,y+345,245,56),"JOIN ROOM"))JoinClub(false);
            if(Button(new Rect(x+481,y+345,260,56),"HOST ROOM",true))JoinClub(true);
            return;
        }
        Label(new Rect(x+25,y+60,724,35),ended?"CLAN POINTS     "+club.Scores():(host?"IP  "+local+"     ":"")+"INVITE  "+pin+"     "+club.Drivers.Count+"/12",ended&&club.Drivers.Count>8?12:17,Soft);
        for(int i=0;i<club.Drivers.Count;i++){
            var d=club.Drivers[i];float a=x+25+365*(i/6),b=y+104+37*(i%6);
            Fill(new Rect(a,b,352,33),i==club.Self?Accent:Slate);
            Label(new Rect(a+9,b,341,33),"#"+Design.Decode(d.Paint).number.ToString("00")+" ["+d.Tag+"]  "+d.Name+"   "+(ended?(d.Finish<0?"DNF":d.Finish==0?"RACING":TimeText(d.Finish*.001)):i==0?"LEADER":"READY"),16,Color.white);
        }
        if(Button(new Rect(x+25,y+350,191,55),host?"CLOSE ROOM":"LEAVE")){Back();return;}
        if(host&&!ended){
            if(Button(new Rect(x+227,y+350,227,55),Time.unscaledTime<copiedUntil?"COPIED":"COPY INVITE")){
                GUIUtility.systemCopyBuffer="Gridline GP 10.0 | Clan Race | "+tracks[selected].name+" | "+laps+" laps | Join Room | IP "+local+" | Invite "+pin+" | Clan "+teamTag+" | Same Wi-Fi or private network";
                copiedUntil=Time.unscaledTime+2;
            }
            if(club.Drivers.Count>=2){
                if(Button(new Rect(x+468,y+350,267,55),"START CLAN RACE",true))club.Launch=true;
            }else Label(new Rect(x+475,y+350,257,55),"Waiting for drivers",17,Soft);
        }else if(!ended&&club.Self==0&&club.Drivers.Count>=2){
            if(Button(new Rect(x+244,y+350,489,55),"START CLAN RACE",true))club.Launch=true;
        }else Label(new Rect(x+234,y+345,517,66),ended?(clubSaved?"Clan points saved on this device.":"Keep the room open until everyone finishes."):"Waiting for drivers and the room leader.",17,Soft);
    }
    bool ClubUpdate(){
        double now=Time.realtimeSinceStartupAsDouble;
        try{
            if(room!=null)room.Poll(now);
            club.Poll(now,drive,grid==null?0:grid.times[0]);
        }catch(SocketException){if(awarded)return false;Back("Room connection interrupted.");return false;}
        if(club.Error!=""){if(awarded)return false;Back(club.Error);return false;}
        if(awarded||club.Start<0)return false;
        if(ended&&!clubSaved&&club.Drivers.TrueForAll(member=>member.Finish!=0)){
            clubSaved=true;
            string key="club6."+teamTag;
            PlayerPrefs.SetInt(key+".starts",PlayerPrefs.GetInt(key+".starts")+1);
            PlayerPrefs.SetInt(key+".score",PlayerPrefs.GetInt(key+".score")+club.Points(teamTag));PlayerPrefs.Save();
        }
        if(waiting){
            waiting=false;lastLight=-1;
            grid=new Grid(drive,club.Drivers.Count-1,laps,0);
            for(int i=0;i<grid.cars.Length;i++){
                var d=grid.cars[i];int slot=club.Slot(i);
                d.offset=slot%2==0?2:-2;d.progress=slot*5;
            }
            ApplyCar();world.Place(drive,0);world.Field(grid,paint,club);world.ShowLine(line);
        }
        countdown=(float)(club.Start-now);
        float f=1-Mathf.Exp(-Time.unscaledDeltaTime*18);
        if(countdown<=0)for(int i=1;i<grid.cars.Length;i++){
            var a=club.Drivers[club.Slot(i)];var d=grid.cars[i];
            double dist=Grid.Distance(d)+(a.Distance*.001-Grid.Distance(d))*f;
            d.laps=(int)(dist/d.road.length);d.progress=dist-d.laps*d.road.length;
            d.offset+=(a.Offset*.001-d.offset)*f;d.heading+=(a.Heading*.0001-d.heading)*f;d.speed=a.Speed*.001;
            grid.times[i]=a.Finish<0?-1:a.Finish*.001;
            if(a.Finish<0){d.progress=0;d.laps=0;}
        }
        return true;
    }
}
}

using UnityEngine;
namespace Gridline {
public partial class GridlineGame {
    readonly Texture2D[] posters=new Texture2D[3];
    static readonly string[] teams={"VOLT","CORSA","SOLAR"};
    static readonly string[] liveries={"Graphite / Electric cyan","Scarlet / Ivory","Papaya / Carbon"};
    static readonly string[] objectives={"Finish in the top 3","Win the championship","Finish in the top 2"};
    static readonly Color[] badges={new Color(.08f,.9f,1),new Color(1,.23f,.27f),new Color(1,.56f,.1f)};
    int teamPick;
    bool liveTeam,wideTeam;
    void ReleasePosters(){
        for(int i=0;i<posters.Length;i++){
            if(posters[i]!=null)Resources.UnloadAsset(posters[i]);
            posters[i]=null;
        }
    }
    void ShowLook(Design d){
        world.Dress(world.car,0,d);
        world.Custom(d.StudioTeam==0&&d.helmet==1?7:d.helmet,d.StudioTeam==0&&d.suit==1?6:d.suit,d.kit);
    }
    void OpenTeams(){
        page=6;wideTeam=liveTeam=photo=false;
        PreviewTeam(Mathf.Max(0,CurrentDesign.StudioTeam));
    }
    void PreviewTeam(int id){
        teamPick=id;
        if(posters[id]==null)posters[id]=Resources.Load<Texture2D>("Team"+teams[id]);
        if(posters[id]==null)liveTeam=true;
        var look=Design.TeamLook(id,CurrentDesign);
        world.Identity(face,tone,hair,dye,look.trim,false);
        ShowLook(look);
    }
    void TeamStudio(){
        int id=teamPick;
        Color c=badges[id];
        float pane=278,foot=78;
        var poster=posters[id];
        if(!liveTeam&&poster!=null){
            Fill(new Rect(-W,-H,3*W,3*H),new Color(.018f,.021f,.032f));
            Rect art=wideTeam?new Rect(0,0,W,H):new Rect(pane,0,W-pane,H-foot);
            GUI.DrawTexture(art,poster,ScaleMode.ScaleToFit);
        }
        if(wideTeam){
            if(GUI.Button(new Rect(0,0,W,H),GUIContent.none,GUIStyle.none))wideTeam=false;
            return;
        }
        Fill(new Rect(0,0,pane,H-foot),Ink);
        Fill(new Rect(0,0,pane,4),c);
        if(Button(new Rect(16,16,99,41),"BACK")){ApplyCar();page=0;ReleasePosters();return;}
        Label(new Rect(130,16,136,41),"TEAM   /   0"+(id+1),16,Soft);
        Label(new Rect(17,66,245,55),teams[id],43,c);
        Label(new Rect(18,120,246,29),liveries[id],17,Color.white);
        Fill(new Rect(18,160,242,1),Slate);
        Label(new Rect(18,169,240,26),"DRIVER    /    "+profile.driver.ToUpperInvariant(),17,Color.white);
        Label(new Rect(18,199,244,26),Career.Cars[profile.chassis]+"     #"+design.number.ToString("00"),16,Soft);
        Label(new Rect(18,238,242,26),"SEASON "+profile.season+"     /     TARGET",15,c);
        Label(new Rect(18,264,249,30),objectives[id],17,Color.white);
        Label(new Rect(18,294,250,25),profile.round==0?"No rounds completed":"P"+profile.Rank+"    /    "+profile.points[0]+" PTS",15,Soft);
        if(poster!=null&&Button(new Rect(16,H-foot-68,142,48),liveTeam?"ARTWORK":"LIVE 3D"))liveTeam=!liveTeam;
        if(Button(new Rect(163,H-foot-68,99,48),"FULL"))wideTeam=true;
        Fill(new Rect(0,H-foot,W,foot),new Color(.035f,.044f,.068f));
        float w=(W-270)/3;
        for(int j=0;j<3;j++){
            var r=new Rect(12+w*j,H-66,w-9,54);
            Fill(r,j==id?Color.Lerp(Slate,badges[j],.24f):Slate);
            Fill(new Rect(r.x,r.yMax-4,r.width,4),j==id?badges[j]:Slate);
            Label(r,teams[j]+(CurrentDesign.StudioTeam==j?"   /   FITTED":""),18,Color.white,TextAnchor.MiddleCenter);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none))PreviewTeam(j);
        }
        Rect apply=new Rect(W-250,H-66,238,54);
        Fill(apply,c);Label(apply,"APPLY TEAM KIT",19,Color.black,TextAnchor.MiddleCenter);
        if(GUI.Button(apply,GUIContent.none,GUIStyle.none)){
            var look=Design.TeamLook(teamPick,CurrentDesign);
            design=look;paint=look.body;profile.skin=look.pattern;piping=look.trim;
            profile.helmet=look.helmet;profile.suit=look.suit;
            ApplyCar();ConfirmChange("SAVED    /    "+teams[teamPick],false);
            page=5;garageShot=0;spinView=-34;ReleasePosters();
        }
    }
}
}
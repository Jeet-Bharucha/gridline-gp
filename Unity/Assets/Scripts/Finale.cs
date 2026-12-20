using System;
using System.Collections.Generic;
using UnityEngine;
namespace Gridline {
public partial class GridlineGame {
    AudioSource applause;
    float flagTime;
    bool awarded,showStage,choosing;
    int[] result;
    string[] podium;
    string teamResult;
    int myPlace;
    float SinceFlag {get{return Time.unscaledTime-flagTime;}}
    void LoadMusic(){
        applause=gameObject.AddComponent<AudioSource>();
        applause.playOnAwake=false;applause.clip=Resources.Load<AudioClip>("Podium");applause.volume=.8f;
    }
    void ClearResult(){
        if(applause!=null)applause.Stop();
        awarded=showStage=false;prize=teamResult="";result=null;
    }
    void ResolveFinish(){
        if(!ended||awarded)return;
        if(mode==2){
            if(club!=null){
                if(!clubSaved)return;
                teamResult=club.Scores();
                for(int i=0;i<grid.times.Length;i++)grid.times[i]=club.Drivers[club.Slot(i)].Finish*.001;
            }else if(grid.times[1]<=0)return;
        }
        var ranks=new List<int>();
        foreach(int i in grid.Order())if(mode==1||grid.times[i]>0)ranks.Add(i);
        if(!ranks.Contains(0))return;
        if(club!=null)ranks.Sort((a,b)=>{
            int delta=grid.times[a].CompareTo(grid.times[b]);
            return delta!=0?delta:club.Slot(a).CompareTo(club.Slot(b));
        });
        result=ranks.ToArray();myPlace=1+ranks.IndexOf(0);
        podium=new string[Math.Min(result.Length,3)];
        for(int j=0;j<podium.Length;j++){
            int k=result[j];
            podium[j]=club!=null?club.Drivers[club.Slot(k)].Name:mode==1?names[k]:k==0?profile.driver:"FRIEND";
        }
        awarded=true;prize=mode==1?profile.Reward(result,seasonRace):profile.Award(myPlace);
        SaveCareer();world.Celebrate(result,profile.suit,profile.helmet,paint);
        PlayStage();
    }
    void PlayStage(){
        showStage=true;flagTime=Time.unscaledTime;
        applause.Stop();applause.mute=!sound;if(applause.clip!=null)applause.Play();
    }
    void ShowResult(){
        float t=SinceFlag;
        Fill(new Rect(14,12,W-28,59),Ink);
        Label(new Rect(31,14,W-208,53),"P"+myPlace+"    /    "+tracks[selected].name+"     "+TimeText(grid.times[0])+"    "+prize,20,Color.white);
        if(Button(new Rect(W-151,20,125,42),sound?"MUTE":"SOUND")){sound=!sound;applause.mute=!sound;}
        if(t<1.15f){
            for(int i=0;i<24;i++)for(int j=0;j<2;j++)
                Fill(new Rect(W*.5f-144+i*12,81+j*12,12,12),(i+j)%2==0?Color.white:Color.black);
        }
        if(t>5.8f){
            for(int j=0;j<podium.Length;j++){
                int lane=podium.Length==1?1:j==0?1:j==1?0:2;
                float x=W/2+(lane-1)*218;
                Fill(new Rect(x-104,H-143,208,67),Ink);
                Fill(new Rect(x-104,H-143,208,4),j==0?new Color(1,.76f,.19f):j==1?Soft:new Color(.89f,.46f,.24f));
                Label(new Rect(x-102,H-138,204,28),"P"+(j+1)+"    "+podium[j],18,Color.white,TextAnchor.MiddleCenter);
                Label(new Rect(x-102,H-110,204,28),Career.Cash(j+1)+" CR  +  "+Career.Parts(j+1)+" BP",16,Soft,TextAnchor.MiddleCenter);
            }
        }
        if(Button(new Rect(W-215,H-62,200,48),"RESULTS",true))showStage=false;
    }
    void Results(){
        float x=(W-824)/2,y=(H-442)/2;
        Fill(new Rect(x,y,824,442),Ink);Fill(new Rect(x,y,824,5),Accent);
        Label(new Rect(x+24,y+12,780,46),tracks[selected].name+"     /     FINAL CLASSIFICATION",24,Color.white);
        for(int i=0;i<result.Length;i++){
            int k=result[i];float u=x+23+i/6*394,v=y+67+i%6*40;
            string who=club!=null?"["+club.Drivers[club.Slot(k)].Tag+"] "+club.Drivers[club.Slot(k)].Name:mode==1?names[k]:k==0?profile.driver:"FRIEND";
            Fill(new Rect(u,v,383,36),k==0?Accent:Slate);
            Label(new Rect(u+10,v,212,36),"P"+(i+1)+"   "+who,16,Color.white);
            Label(new Rect(u+206,v,171,36),Career.Cash(i+1)+" CR  + "+Career.Parts(i+1)+" BP",16,Color.white);
        }
        Label(new Rect(x+25,y+311,779,32),"BEST   "+TimeText(drive.best)+"     LAST   "+TimeText(drive.lastLap)+"     "+prize,17,Color.white);
        Label(new Rect(x+25,y+341,782,29),teamResult!=""?"CLANS    "+teamResult:"CREDITS    "+profile.credits+"        BLUEPRINTS    "+profile.prints,14,Soft);
        if(Button(new Rect(x+25,y+379,230,46),"REPLAY PODIUM"))PlayStage();
        if(Button(new Rect(x+269,y+379,232,46),"MAIN MENU")){Back();return;}
        if(Button(new Rect(x+515,y+379,284,46),seasonRace?"CHAMPIONSHIP":"GARAGE",true)){
            bool season=seasonRace;Back();page=season?3:1;notice="";
        }
    }
    int preview;
    void CircuitPicker(){
        float x=(W-960)/2,y=(H-450)/2;
        Fill(new Rect(x,y,960,450),Ink);
        Label(new Rect(x+18,y+6,550,44),"SELECT CIRCUIT     /     "+tracks.Length+" VENUES",23,Color.white);
        if(Button(new Rect(x+825,y+9,118,39),"CANCEL")){choosing=false;return;}
        for(int i=0;i<tracks.Length;i++){
            var tr=tracks[i];float a=x+16+i%2*286,b=y+59+i/2*76;
            var box=new Rect(a,b,279,70);
            if(maps[i]==null)maps[i]=MapArt(tr,out _,true);
            Fill(box,i==preview?new Color(.17f,.235f,.32f):Slate);
            if(i==preview)Fill(new Rect(a,b,4,70),Mint);
            GUI.DrawTexture(new Rect(a+7,b+3,64,64),maps[i]);
            Label(new Rect(a+76,b+5,201,32),tr.name,16,Color.white);
            Label(new Rect(a+76,b+34,200,29),(tr.length/1000).ToString("F3")+" km   /   "+tr.time.ToUpperInvariant(),14,Soft);
            if(GUI.Button(box,GUIContent.none,GUIStyle.none))preview=i;
        }
        var t=tracks[preview];
        float px=x+596;
        Label(new Rect(px,y+55,348,35),t.name,21,Color.white,TextAnchor.MiddleCenter);
        GUI.DrawTexture(new Rect(px+53,y+91,242,242),maps[preview]);
        Label(new Rect(px,y+329,348,24),"S1   /   S2   /   S3       RED   •   START",14,Soft,TextAnchor.MiddleCenter);
        for(int j=0;j<3;j++)Fill(new Rect(px+45+j*33,y+351,25,3),j==0?Mint:j==1?new Color(1,.75f,.21f):new Color(.47f,.64f,1));
        Label(new Rect(px,y+355,348,29),mode==0?"TIME TRIAL":laps+" LAPS    /    "+(t.length*laps/1000).ToString("F3")+" km",16,Soft,TextAnchor.MiddleCenter);
        if(Button(new Rect(px,y+387,348,45),"USE CIRCUIT",true)){choosing=false;if(preview!=selected)Load(preview);}
    }
}
}

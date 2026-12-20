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
        Label(new Rect(x+25,y+311,779,32),"YOUR PRIZE     "+prize,19,Color.white);
        Label(new Rect(x+25,y+341,782,29),teamResult!=""?"CLANS    "+teamResult:"CREDITS    "+profile.credits+"        BLUEPRINTS    "+profile.prints,14,Soft);
        if(Button(new Rect(x+25,y+379,230,46),"REPLAY PODIUM"))PlayStage();
        if(Button(new Rect(x+269,y+379,232,46),"MAIN MENU")){Back();return;}
        if(Button(new Rect(x+515,y+379,284,46),seasonRace?"CHAMPIONSHIP":"GARAGE",true)){
            bool season=seasonRace;Back();page=season?3:1;notice="";
        }
    }
    void CircuitPicker(){
        float x=(W-940)/2,y=(H-450)/2;
        Fill(new Rect(x,y,940,450),Ink);
        Label(new Rect(x+20,y+10,642,47),"SELECT CIRCUIT    /    10 TRACKS",25,Color.white);
        if(Button(new Rect(x+755,y+10,165,44),"CANCEL")){choosing=false;return;}
        for(int i=0;i<tracks.Length;i++){
            var tr=tracks[i];float a=x+20+i%2*453,b=y+64+i/2*63;
            var box=new Rect(a,b,446,57);
            Fill(box,i==selected?Accent:Slate);
            Label(new Rect(a+12,b,299,57),(i+1).ToString("00")+"   "+tr.name,18,Color.white);
            Label(new Rect(a+300,b,139,57),(tr.length/1000).ToString("F2")+" km  "+tr.time.ToUpperInvariant(),13,Color.white);
            if(GUI.Button(box,GUIContent.none,GUIStyle.none)){choosing=false;if(i!=selected)Load(i);return;}
        }
        Label(new Rect(x+20,y+386,900,54),"RACE PRIZES      1st  1,500 CR + 5 BP      /      2nd  1,000 CR + 3 BP      /      3rd  650 CR + 2 BP",17,Soft);
    }
}
}

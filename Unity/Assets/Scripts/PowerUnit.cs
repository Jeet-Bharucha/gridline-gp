using UnityEngine;
using System;
namespace Gridline {
public partial class GridlineGame {
    AudioEchoFilter tunnelEcho;
    AudioSource motor,tyres,intake,air,box,enemy,fx;
    AudioClip shiftClip,hitClip,beep;
    int lastGear,lastLight;
    float shift,spool; AudioSource turbo,coast;
    bool impact;
    AudioClip Synth(int kind){
        const int rate=48000;
        int size=kind<5?rate:kind==5?6500:kind==6?16400:6700;
        var samples=new float[size];
        var rand=new System.Random(19+kind);
        double low=0,mid=0;
        for(int i=0;i<size;i++){
            double t=(double)i/rate,p=t*Math.PI*2,n=rand.NextDouble()*2-1;
            low+=.028*(n-low);mid+=.22*(n-mid);
            double a=p*300+.14*Math.Sin(p*5)+.08*Math.Sin(p*17);
            double v;
            switch(kind){
                case 0:
                    v=Math.Tanh(1.5*Math.Sin(a)+.64*Math.Sin(2*a+.65)+.44*Math.Sin(3*a)+.2*Math.Sin(7*a)+.43*Math.Sin(50*p))*(.79+.13*Math.Sin(100*p)+.08*Math.Sin(25*p));break;
                case 1:v=.41*Math.Sin(a*1.5)+.23*Math.Sin(a*3.5)+.17*Math.Sin(a*5)+.14*Math.Sin(p*84)+.25*mid;break;
                case 2:v=low*3.3+mid*.33;break;
                case 3:v=.65*(mid-low)+.3*Math.Sin(p*804+low*3)+.18*Math.Sin(p*931);break;
                case 4:v=.51*Math.Sin(p*940+.2*Math.Sin(p*20))+.22*Math.Sin(p*1880)+.13*Math.Sin(p*420);break;
                case 5:v=Math.Exp(-35*t)*(n*.62+Math.Sin(p*(195-640*t))*.75);break;
                case 6:v=Math.Exp(-12*t)*(n*.47+low*3+Math.Sin(p*72));break;
                default:v=Math.Sin(880*p)*Math.Min(1,t*160)*Math.Min(1,(size-i)/550.0);break;
            }
            samples[i]=(float)Math.Tanh(v);
        }
        var clip=AudioClip.Create("Gridline "+kind,size,1,rate,false);
        clip.SetData(samples,0);return clip;
    }
    AudioSource Voice(AudioClip clip){
        var node=new GameObject("Engine channel");
        node.transform.SetParent(transform,false);
        var s=node.AddComponent<AudioSource>();s.playOnAwake=false;s.clip=clip;
        if(clip!=null){s.loop=true;s.volume=0;s.Play();}
        return s;
    }
    AudioClip coin;
    AudioSource till;
    AudioClip MintCoin(){
        const int hz=44100;
        var samples=new float[hz/2];
        for(int i=0;i<samples.Length;i++){
            for(int j=0;j<2;j++){
                double t=i/(double)hz-j*.089;
                if(t<0)continue;
                double a=2*Math.PI*t*(j==0?1150:1725);
                double ring=Math.Sin(a)+.41*Math.Sin(a*2.41)+.21*Math.Sin(a*3.16);
                samples[i]+=(float)(.36*ring*Math.Min(1,t*600)*Math.Exp(-t*(j==0?29:14)));
            }
        }
        var clip=AudioClip.Create("Purchase",samples.Length,1,hz,false);
        clip.SetData(samples,0);return clip;
    }
    void AudioStart(){
        till=Voice(null);coin=MintCoin();
        turbo=Voice(Synth(4));coast=Voice(Synth(2));motor=Voice(Synth(0));tunnelEcho=motor.gameObject.AddComponent<AudioEchoFilter>();tunnelEcho.delay=108;tunnelEcho.decayRatio=.32f;tunnelEcho.wetMix=0;enemy=Voice(motor.clip);intake=Voice(Synth(1));air=Voice(Synth(2));
        tyres=Voice(Synth(3));box=Voice(Synth(4));fx=Voice(null);
        shiftClip=Synth(5);hitClip=Synth(6);beep=Synth(7);
    }
    void AudioMix(){
        bool live=sound&&!menu&&!paused&&!ended&&!waiting;
        fx.mute=!live;till.mute=!sound;
        tunnelEcho.wetMix=Mathf.MoveTowards(tunnelEcho.wetMix,live&&world.Covered(drive.Index)?.29f:0,Time.deltaTime*2);
        int light=Mathf.CeilToInt(countdown);
        if(live&&light>=0&&light!=lastLight){fx.pitch=light==0?1.5f:1;fx.PlayOneShot(beep,.24f);}
        lastLight=light;
        if(drive.Gear!=lastGear){
            if(live&&lastGear>0){fx.pitch=drive.Gear>lastGear?1.1f:.81f;fx.PlayOneShot(shiftClip,.36f);}
            lastGear=drive.Gear;shift=.076f;
        }
        if(live&&(drive.contact||drive.impact>.3)&&!impact&&drive.impact>.06){fx.pitch=1;fx.PlayOneShot(hitClip,.25f+.5f*(float)drive.impact);}
        impact=drive.contact||drive.impact>.3;
        shift=Mathf.Max(0,shift-Time.deltaTime);
        float v=(float)drive.speed/97,rev=(float)drive.Revs;
        float rpm=(float)drive.RPM/6100f;
        motor.pitch=Mathf.Lerp(motor.pitch,rpm,Time.deltaTime*24);
        intake.pitch=motor.pitch;box.pitch=.6f+.87f*v;
        float load=drive.acceleration>0?1:.49f;
        spool=Mathf.MoveTowards(spool,live && drive.acceleration>0?rev:0,Time.deltaTime*2.3f);
        turbo.pitch=.56f+1.62f*spool;turbo.volume=live?.068f*spool:0;
        coast.pitch=.58f+rev;coast.volume=live && drive.acceleration<0?.21f*spool+.09f*(float)drive.locking:0;
        motor.volume=live?(shift>0?.04f:.28f*load):0;
        intake.volume=live?.17f*load*rev:0;
        box.volume=live?v*(view==1?.15f:.065f):0;
        air.volume=live?v*v*(view==1?.1f:.32f)+(grid==null?0:.16f*(float)grid.rain):0;
        tyres.pitch=.71f+.54f*v;
        tyres.volume=live?Mathf.Clamp01((float)(.44*drive.slip+.3*drive.kerb+.16*drive.runoff+.35*drive.impact))*Mathf.Clamp01(v*9):0;
        enemy.volume=0;
        if(!live||grid==null)return;
        double near=55;
        for(int i=1;i<grid.cars.Length;i++){
            var d=grid.cars[i];double gap=Grid.Distance(d)-Grid.Distance(drive);
            if(grid.times[i]>0||Math.Abs(gap)>=near)continue;
            near=Math.Abs(gap);
            enemy.panStereo=Mathf.Clamp((float)(d.offset-drive.offset)/5,-.85f,.85f);
            enemy.pitch=Mathf.Clamp((float)((d.RPM/6100)*(1-Math.Sign(gap)*(d.speed-drive.speed)/345)),.4f,2.6f);
            enemy.volume=.18f*(1-(float)near/55);
        }
    }
}
}

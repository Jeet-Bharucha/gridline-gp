using System;
using System.Globalization;

namespace Gridline {
public class Circuit {
    public string id,name,time,theme;
    public double length,width,step;
    public double[] x,z,y,bend;
    public int BoxIndex => (int)Math.Round(84/step);
    public double Box => BoxIndex*step;
    public int Count { get { return x.Length; } }
    public int Wrap(int i){return (i%Count+Count)%Count;}
    static double D(string s){return double.Parse(s,CultureInfo.InvariantCulture);}
    public Circuit(string data){
        var lines=data.Trim().Split('\n');var meta=lines[0].Split('|');
        id=meta[0];name=meta[1];length=D(meta[2]);width=D(meta[3]);time=meta[4];theme=meta[5];
        int n=lines.Length-1;step=length/n;
        x=new double[n];z=new double[n];y=new double[n];bend=new double[n];
        for(int i=0;i<n;i++){
            var a=lines[i+1].Split(',');x[i]=D(a[0]);z[i]=D(a[1]);y[i]=D(a[2]);
        }
        for(int i=0;i<n;i++){
            int a=Wrap(i-3),b=Wrap(i+3);
            double ax=x[i]-x[a],az=z[i]-z[a],bx=x[b]-x[i],bz=z[b]-z[i];
            bend[i]=Math.Atan2(az*bx-ax*bz,ax*bx+az*bz)/(3*step);
        }
    }
    public static Circuit[] Read(string data){
        return Array.ConvertAll(data.Replace("\r","").Trim().Split(new[]{"\n#\n"},StringSplitOptions.None),s=>new Circuit(s));
    }
}

// Road-relative bicycle model. Forward distance is continuous through the start line.
public partial class Drive {
    public readonly Circuit road;
    public double speed,progress,offset,heading,steer,clock,lastLap,best;
    public int laps;
    public bool Assisted, BrakeAssist, Traction;
    public bool drs {get;private set;}
    public double throttleInput,brakeInput;
    public bool DrsReady {
        get {
            if(!strategy||road.step<=0||speed<32||wet>.12||InLane||service>0||contact||runoff>.05||Math.Abs(steer)>.22)return false;
            for(int j=0;j<road.Count&&j*road.step<72;j++)
                if(Math.Abs(road.bend[road.Wrap(Index+j)])>.0025)return false;
            return true;
        }
    }
    public void ToggleWing(){drs=!drs&&DrsReady;}
    public double impact, slip, runoff, kerb, acceleration, wheelAngle;
    public bool contact;
    public const double WallDistance=3.25;
    public double Edge {get{return road.width+WallDistance-1.05;}}
    public int Gear {get{return gear;}}
    public double Revs {get{return Limit((RPM-2600)/10400,0,1);}}
    public double cornerPace=1,wet,wear,damage,power=1,downforce=1,service;
    public int compound,nextTyre;
    public bool strategy,pit;
    public bool InLane {get;private set;}
    double entryOffset,entryAt;
    public const double Entry=320;
    public bool CanBook(int total) => !InLane && laps+1<total && road.length-progress>=Entry;
    public readonly double[] splits=new double[3], fastest=new double[3];
    public int sectors;
    public double splitDelta,splitAge=99,lapDelta;
    void Timing(double dt,double ds){
        splitAge+=dt;
        double end=progress+ds;
        while(sectors<3){
            double line=road.length*(sectors+1)/3;
            if(end<line)break;
            double at=clock+dt*Limit((line-progress)/Math.Max(ds,1e-10),0,1);
            double part=at-(sectors>0?splits[0]:0)-(sectors>1?splits[1]:0);
            splitDelta=fastest[sectors]==0?0:part-fastest[sectors];
            if(fastest[sectors]==0||splitDelta<0)fastest[sectors]=part;
            splits[sectors++]=part;splitAge=0;
            if(sectors==3){
                lapDelta=best==0?0:at-best;
                lastLap=at;if(best==0||at<best)best=at;
                laps++;sectors=0;clock+=dt-at;progress=end-road.length;return;
            }
        }
        clock+=dt;progress=end;
    }
    // Requested stops use a guided, speed-limited path across the timing line.
    void LaneTick(double dt){
        double s=progress>road.length/2?progress-road.length:progress;
        double left=pit?road.Box-s:-1;
        double cap=left>0?Math.Min(22.22,Math.Sqrt(2*9*left)):22.22;
        double before=speed;
        speed+=Limit(cap-speed,-19*dt,8*dt);
        acceleration=(speed-before)/dt;
        double ds=(before+speed)*.5*dt;
        bool stop=left>0&&ds>=left-1e-6;
        if(stop)ds=left;
        Timing(dt,ds);
        s+=ds;
        double lane=-road.width-1.54;
        double t=Limit((s-entryAt)/Math.Max(1,-entryAt-36),0,1);
        double u=Limit((s-road.Box-20)/100,0,1);
        double next=entryOffset+(lane-entryOffset)*t*t*(3-2*t)+(3.3*u*u*(3-2*u));
        heading=Math.Atan2(next-offset,Math.Max(ds,.001));offset=next;
        steer=wheelAngle=kerb=runoff=slip=impact=locking=spinLoss=slide=0;contact=false;
        if(stop){progress=road.Box;service=3+damage*6;speed=0;heading=0;}
        if(u>=1){InLane=false;heading=0;acceleration=0;}
    }
    public double Grip {get{
        double fresh=compound==0?1.055-.53*wet:compound==1?1-.47*wet:.82+.065*wet;
        return strategy?fresh*(1-.29*wear)*(1-.18*damage)*downforce:1;
    }}
    public Drive(Circuit r){road=r;}
    public int Index {get{return road.Wrap((int)Math.Floor(progress/road.step));}}
    static double Limit(double x,double a,double b){return Math.Max(a,Math.Min(b,x));}
    public void Tick(double dt,double wheel,double gas,double brake){
        throttleInput=brakeInput=0;
        if(service>0||InLane)drs=false;
        if(service>0){
            speed=0;clock+=dt;service=Math.Max(0,service-dt);
            if(service==0){progress=road.Box;RefreshTyres(); wear=damage=0;compound=nextTyre;pit=false;}
            return;
        }
        if(strategy&&pit&&!InLane&&road.length-progress<=Entry&&road.length-progress>260){
            InLane=true;entryOffset=offset;entryAt=progress-road.length;
        }
        if(InLane){drs=false;LaneTick(dt);return;}
        int i=Index;
        double k=road.bend[i],grip=15+0.0038*speed*speed;
        double target=97;
        if(BrakeAssist){
            // Braking envelope for the next 200 metres.
            for(int j=0;j<70;j+=2){
                double curvature=Math.Abs(road.bend[road.Wrap(i+j)]);
                double cap=13*cornerPace*Grip/Math.Max(.001,curvature-.003);
                target=Math.Min(target,Math.Sqrt(cap+32*cornerPace*Grip*Math.Max(0,j*road.step-7)));
            }
            if(speed>target){brake=Math.Max(brake,Limit((speed-target)*.5,0,1));gas=0;}
        }
        // Estimate how much of each tyre is on the kerb or paved apron.
        double lateral=Math.Abs(offset)-road.width;
        double outside=Limit((lateral+.98)/.36,0,1);
        double inside=Limit((lateral-.62)/.36,0,1);
        runoff=.5*(Limit((lateral-.02)/.36,0,1)+Limit((lateral-1.62)/.36,0,1));
        kerb=Limit(.5*(outside+inside)-runoff,0,1);
        double surface=(1-.12*kerb-.32*runoff)*Grip;
        if(strategy)wear=Limit(wear+speed*dt/road.length*(compound==0?.39:compound==1?.19:.24+.26*(1-wet))*(1+.38*slip+.18*brake),0,1);
        double before=speed;
        Dynamics(dt,ref gas,ref brake,ref surface);
        double thrust=Math.Min(12.8,530/Math.Max(speed,1));
        double traction=surface*(1-.26*Math.Abs(steer));
        if(Traction)gas=Math.Min(gas,traction);
        throttleInput=gas;brakeInput=brake;
        if(drs&&(brake>.01||gas<.55||Math.Abs(wheel)>.3||!DrsReady))drs=false;
        if(drs)grip*=.94;
        double drag=(drs?.78:1)*.00057*(1+.09*wing)*speed*speed+.26+runoff*(1.6+.00085*speed*speed);
        acceleration=gas*thrust*power*delivery*(1-.35*damage)*(1-.15*wet)-brake*(22+.002*speed*speed)*surface-drag;
        speed=Limit(speed+dt*acceleration,0,97);
        // Quick release prevents a held digital steering input after lifting a key.
        double rate=Math.Abs(wheel)<.01?7:3.6;
        #if UNITY_IOS || UNITY_ANDROID
        // Mobile manual steering only. Keep the original high-speed and pit response.
        double agility = Assisted
            ? 0 : Limit((55-speed)/30,0,1);
        if(Math.Abs(wheel)>=.01) rate+=.9*agility;
#endif
        if(player && Math.Abs(wheel)>.01)rate*=sensitivity;
        steer+=Limit(wheel-steer,-dt*rate,dt*rate);
        
        double ds=speed*Math.Cos(heading)*dt/Limit(1-k*offset,.65,1.45);
        wheelAngle=.44*steer/(1+speed/20);
        #if UNITY_IOS || UNITY_ANDROID
        // A little extra lock for tight hairpins. Preserve the tyre grip limit below.
        wheelAngle*=1+.10*agility;
#endif
        double yaw=speed*Math.Tan(wheelAngle)/3.6;
        // Follow the local tangent on request. No target lane or offset spring.
        if(Assisted){
            double follow=k*ds/dt-2.7*heading*Math.Min(1,speed/4);
            yaw+=follow;
            wheelAngle=Math.Atan(3.6*yaw/Math.Max(speed,.1));
        }
        if(player && !Assisted){
            yaw+=slide;
            grip*=1+wing*.07*Math.Min(1,speed*speed/2400);
        }
        double maxYaw=grip*surface*Math.Sqrt(1-.53*brake*brake)/Math.Max(speed,2);
        slip=Limit(Math.Abs(yaw)/maxYaw-1,0,1);
        if(player)maxYaw*=1-.32*locking-.14*spinLoss;
        slip=Math.Max(slip,Math.Max(locking,spinLoss));
        heading=Limit(heading+Limit(yaw,-maxYaw,maxYaw)*dt-k*ds,-1.25,1.25);
        double next=offset+speed*Math.Sin(heading)*dt;
        impact=Math.Max(0,impact-dt*2.2);
        contact=Math.Abs(next)>=Edge-1e-7;
        if(contact){
            // Inelastic wall: discard only incoming normal velocity. No inward kick.
            double side=Math.Sign(next);
            double incoming=side*speed*Math.Sin(heading);
            if(incoming>0){
                impact=Math.Max(impact,Limit(incoming/16,0,1));
                if(strategy)damage=Limit(damage+Math.Max(0,incoming-2.5)*.010,0,1);
                speed=Math.Max(0,speed*Math.Cos(heading)-.13*incoming-2.8*dt);
                heading=0;
            }
            next=Limit(next,-Edge,Edge);
        }
        offset=next;
        acceleration=(speed-before)/dt;
        Timing(dt,ds);
    }
}
}

namespace Gridline {
public partial class Drive {
    public bool player,manual,wake;
    public int difficulty=1,wing;
    public double sensitivity=1,bias=.56,locking,spinLoss,slide,brakeHeat,delivery=1;
    public readonly double[] temp={75,75,75,75};
    public readonly double[] pressure={22,22,20,20};
    public double frontPsi=22,rearPsi=20;
    static readonly double[] ratios={0,25,36,47,57,67,77,87,99};
    int gear=1;
    double cut;
    public double RPM {get{return Limit(13600*speed/ratios[gear]+spinLoss*1300,2600,13600);}}
    public void Shift(int dir){
        if(!manual||cut>0||dir==0)return;
        int n=gear+Math.Sign(dir);
        if(n<1||n>8||speed>ratios[n])return;
        gear=n;cut=.078;
    }
    void RefreshTyres(){
        for(int i=0;i<4;i++)temp[i]=72;
        locking=spinLoss=slide=0;
    }
    void Dynamics(double dt,ref double gas,ref double brake,ref double surface){
        cut=Math.Max(0,cut-dt);
        if(!manual&&cut==0){
            if(gear<8&&speed>ratios[gear]*.95){gear++;cut=.052;}
            else if(gear>1&&speed<ratios[gear-1]*.84){gear--;cut=.05;}
        }
        if(!player)return;
        double severity=difficulty==0?0:difficulty==1?.56:1;
        double turn=Limit(steer*speed/14,-1,1);
        double loss=0;
        for(int j=0;j<4;j++){
            bool front=j<2;
            double lateral=Math.Abs(turn)*(1+turn*(j%2==0?.32:-.32));
            double target=28+Math.Min(42,speed*1.25)+lateral*42+brake*(front?74:36)
                +(front?locking*87:spinLoss*90+gas*15)-wet*18;
            temp[j]+=dt*(target-temp[j])*(target>temp[j]?.16:.053);
            pressure[j]=(front?frontPsi:rearPsi)+.055*(temp[j]-75);
            loss+=Math.Max(0,Math.Abs(temp[j]-(compound==2?72:92))-14)*.0019
                +Math.Abs(pressure[j]-(front?23:21))*.009;
        }
        surface*=Limit(1-severity*loss*.25-(wake?.055*severity:0),.69,1);
        brakeHeat=Limit(brakeHeat+dt*(brake*speed*.009-.105-.13*brakeHeat),0,1);
        double demand=brake*(1+Math.Abs(turn)*.35+(bias-.56)*3);
        locking=!BrakeAssist&&speed>5?severity*Limit((demand-surface-.12-speed*.002)*3,0,1):0;
        brake*=1-.22*locking;
        spinLoss=Traction?0:severity*Limit((gas*(1.16+Math.Abs(turn)*.38)-surface-speed*.008)*2,0,1);
        slide+=(turn*(spinLoss*.32+brake*(.56-bias)*3)-slide)*Math.Min(1,dt*6);
        double rev=RPM/13600;
        delivery=(cut>0?.28:1)*(1-.28*spinLoss)*(1-.48*Math.Pow(1-rev,2));
        if(gear==1&&cut<=0)delivery=(.92+.08*rev)*(1-.28*spinLoss);
        if(speed>=ratios[gear])delivery=0;
    }
}
}

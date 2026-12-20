using System;
namespace Gridline {
public class Grid {
    public readonly Drive[] cars;
    public readonly double[] times;
    public readonly int laps;
    readonly int pace;
    public double elapsed,charge=1;
    public bool tow,deploy;
    public int weather;
    public double rain;
    public int[] Order(){
        int[] ids=new int[cars.Length];
        for(int i=0;i<cars.Length;i++)ids[i]=i;
        Array.Sort(ids,(a,b)=>times[a]>0?(times[b]>0?times[a].CompareTo(times[b]):-1):times[b]>0?1:Distance(cars[b]).CompareTo(Distance(cars[a])));
        return ids;
    }
    public void Contact(){
        for(int i=0;i<cars.Length;i++)for(int j=i+1;j<cars.Length;j++){
            var a=cars[i];var b=cars[j];
            if(times[i]>0||times[j]>0||a.InLane||b.InLane||a.service>0||b.service>0)continue;
            double gap=Distance(a)-Distance(b);
            gap-=Math.Round(gap/a.road.length)*a.road.length;
            if(Math.Abs(gap)>4.86||Math.Abs(a.offset-b.offset)>1.96)continue;
            if(gap<0){var temp=a;a=b;b=temp;}
            double sign=a.offset>=b.offset?1:-1;
            double impulse=Math.Max(0,b.speed-a.speed);
            double side=Math.Max(0,sign*(b.speed*Math.Sin(b.heading)-a.speed*Math.Sin(a.heading)));
            double energy=Math.Min(1,(impulse+side)/24);
            if(energy>.05){
                a.impact=b.impact=energy;
                a.damage=Math.Min(1,a.damage+.11*energy);
                b.damage=Math.Min(1,b.damage+.19*energy);
            }
            a.speed=Math.Min(97,a.speed+.23*impulse);
            b.speed=Math.Max(0,b.speed-.9*impulse);
            if(sign*a.heading<0)a.heading*=.42;
            if(sign*b.heading>0)b.heading*=.42;
            double push=Math.Min(.025,(1.96-Math.Abs(a.offset-b.offset))*.5);
            a.offset=Math.Max(-a.Edge,Math.Min(a.Edge,a.offset+sign*push));
            b.offset=Math.Max(-b.Edge,Math.Min(b.Edge,b.offset-sign*push));
        }
    }
    public static double Distance(Drive d){return d.laps*d.road.length+d.progress;}
    public int Position {
        get {
            int pos=1;
            for(int i=1;i<cars.Length;i++)
                if(times[i]>0?(times[0]==0||times[i]<times[0]):times[0]==0&&Distance(cars[i])>Distance(cars[0]))pos++;
            return pos;
        }
    }
    public Grid(Drive player,int opponents,int length,int level){
        cars=new Drive[1+opponents];cars[0]=player;
        times=new double[cars.Length];laps=length;pace=level;
        for(int i=1;i<cars.Length;i++)
            cars[i]=new Drive(player.road){Assisted=true,BrakeAssist=true,offset=i%2==1?-2:2,progress=8*i};
    }
    public void Tick(double dt,double steer,double gas,double brake,bool boost,bool duel){
        elapsed+=dt;
        rain=weather==1?1:weather==2?Math.Max(0,Math.Min(1,.32-.78*Math.Cos(elapsed*.056))):0;
        foreach(var car in cars)car.wet=rain;
        var p=cars[0];tow=false;
        for(int i=1;i<cars.Length;i++){
            var d=cars[i];
            double gap=Distance(d)-Distance(p);
            if(!d.InLane&&!p.InLane&&gap>5&&gap<40&&Math.Abs(d.offset-p.offset)<1.5&&p.speed>30&&times[i]==0)tow=true;
            if(duel||times[i]>0)continue;
            if(d.strategy&&d.CanBook(laps)&&d.road.length-d.progress<450&&(d.wear>.53||d.damage>.45||rain>.7&&d.compound!=2)){
                d.pit=true;d.nextTyre=rain>.4?2:1;
            }
            double throttle=.84+.087*pace+.013*i+.018*Math.Sin(elapsed*.43+i);
            d.power=1.02+.064*pace;
            d.downforce=1.035+.04*pace;
            d.cornerPace=1.015+.04*pace;
            double lane=(i%2==1?-1:1)*(1.6+.58*Math.Sin(d.progress*.006+i));
            for(int j=0;j<cars.Length;j++){
                var ahead=cars[j];
                double delta=Distance(ahead)-Distance(d);
                if(ahead.InLane||delta<=0||delta>25||Math.Abs(ahead.offset-d.offset)>2.25||times[j]>0)continue;
                lane=ahead.offset>=0?-2.6:2.6;
                if(delta<7&&d.speed>ahead.speed)throttle*=.55;
            }
            double wheel=Math.Max(-.35,Math.Min(.35,(lane-d.offset)*.055-d.heading*.79));
            d.Tick(dt,wheel,Math.Min(1,throttle),0);
            if(d.laps>=laps)times[i]=elapsed-d.clock;
        }
        if(times[0]>0)return;
        deploy=boost&&gas>0&&charge>0&&p.speed>15&&!p.InLane&&p.service<=0;
        charge=Math.Max(0,Math.Min(1,charge+dt*((p.speed>1?brake*.052:0)-(deploy?.105:0))));
        p.wake=tow; p.Tick(dt,steer,gas,brake);
        if(!duel&&cars.Length>1)Contact();
        if(!p.InLane&&!p.contact&&p.runoff<.1&&gas>0&&p.delivery>0)p.speed=Math.Min(97,p.speed+dt*gas*((tow?1.25:0)+(deploy?3.8:0)));
        if(p.laps>=laps)times[0]=elapsed-p.clock;
    }
}
}

using Gridline;
using System;
using System.IO;
class SeasonTest {
    static void Check(bool pass,string why){if(!pass)throw new Exception(why);}
    static void Main(string[] args){
        var tracks=Circuit.Read(File.ReadAllText("Assets/Resources/Circuits.txt"));
        var t=tracks[0];
        if(args.Length>0){
            var a=new Drive(t);var b=new Drive(t);
            using(var h=new Duel("127.0.0.1",args[0],true,0,3,0))
            using(var g=new Duel("127.0.0.1",args[0],false,0,3,0)){
                for(int i=0;i<32;i++){
                    a.progress=55;b.progress=71;
                    h.Poll(i*.055,a,0);g.Poll(i*.055,b,0);
                    System.Threading.Thread.Sleep(53);
                }
                Check(h.Ready&&g.Ready&&h.Distance==71&&g.Distance==55,"relay");
                Console.WriteLine("Relay and both clients passed");
            }
            return;
        }
        var c=new Career();c.Select(2);Check(c.chassis==0,"purchase without funds");
        for(int i=0;i<10;i++)c.Reward(new[]{0,1,2,3,4,5},true);
        Check(c.titles==1&&c.points[0]==250,"championship");
        c.NextSeason();c.Select(2);c.Upgrade(true);
        Check(c.chassis==2&&c.motor[2]==1&&c.round==0&&c.points[0]==0,"progression");
        var car=new Drive(t){strategy=true,wet=1};
        double dryTyre=car.Grip;car.compound=2;Check(car.Grip>dryTyre,"wet tyres");
        var grid=new Grid(car,1,1,1);car.speed=67;grid.cars[1].progress=4;grid.cars[1].offset=0;
        grid.Contact();Check(car.damage>0&&car.speed<67&&grid.cars[1].speed>0,"contact");
        foreach(var track in tracks){
            var d=new Drive(track){strategy=true,Assisted=true,BrakeAssist=true,pit=true,nextTyre=2,damage=.18};
            var race=new Grid(d,5,2,1){weather=2};
            foreach(var other in race.cars)other.strategy=true;
            bool pit=false,wet=false;
            for(int i=0;i<65000;i++){
                race.Tick(.01,0,1,0,false,false);
                pit|=d.service>0;wet|=d.wet>.9;
                if(Array.TrueForAll(race.times,x=>x>0))break;
            }
            Console.WriteLine(track.name+" service "+pit+" wet "+wet+" finish "+race.times[0]);
            Check(pit&&wet&&d.compound==2&&d.wear>0&&Array.TrueForAll(race.times,x=>x>0),"race "+track.name);
        }
    }
}

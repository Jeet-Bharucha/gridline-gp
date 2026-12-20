using System;
using System.IO;
using Gridline;
class V8Test {
    static void Assert(bool ok,string note){if(!ok)throw new Exception(note);}
    static void Main(){
        var tracks=Circuit.Read(File.ReadAllText("Assets/Resources/Circuits.txt"));
        foreach(var t in tracks){
            for(int level=0;level<3;level++){
                var d=new Drive(t){player=true,difficulty=level,Assisted=true,BrakeAssist=true,strategy=true};
                var race=new Grid(d,5,1,1){weather=2};
                foreach(var other in race.cars)other.strategy=true;
                for(int i=0;i<40000&&race.times[0]==0;i++)race.Tick(.01,0,1,0,false,false);
                Assert(race.times[0]>0&&!double.IsNaN(d.speed)&&d.temp[2]>0,t.id);
            }
        }
        var a=new Drive(tracks[0]){player=true,manual=true,speed=20};
        a.Shift(1);Assert(a.Gear==2,"upshift");
        for(int i=0;i<20;i++)a.Tick(.01,1,1,0);
        Assert(a.steer>.89&&a.temp[0]!=a.temp[1],"steer and tyres");
        a.speed=34;a.Shift(-1);Assert(a.Gear==2,"overrev guard");
        a.speed=12;a.Shift(-1);Assert(a.Gear==1,"downshift");
        var b=new Drive(tracks[0]){player=true,speed=40,difficulty=2,wet=1,strategy=true};
        b.Tick(.01,1,0,1);Assert(b.locking>0,"lockup");
        b.BrakeAssist=true;b.Tick(.01,1,0,1);Assert(b.locking==0,"brake assist");
        Array.Clear(tracks[0].bend,0,tracks[0].Count); // isolate the gearbox on a straight
        var c=new Drive(tracks[0]){player=true};
        for(int i=0;i<2300;i++)c.Tick(.01,0,1,0);
        Assert(c.Gear==8,"auto");
        Console.WriteLine("30 assisted weather races, mobile steering, gear changes, lockup and tyre tests passed.");
    }
}


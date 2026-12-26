using System;
using System.IO;
using Gridline;
class NightTest {
    static void Check(bool ok){if(!ok)throw new Exception("Night sprint check failed");}
    static void Main(){
        var track=Array.Find(Circuit.Read(File.ReadAllText("Assets/Resources/Circuits.txt")),t=>t.id=="sgp");
        var d=new Drive(track){strategy=true,speed=60};
        int eligible=0;
        for(int i=0;i<track.Count;i++){
            d.progress=i*track.step;
            if(!d.DrsReady)continue;
            eligible++;
            var standard=new Drive(track){strategy=true,speed=60,progress=d.progress};
            d.ToggleWing();d.Tick(.01,0,1,0);standard.Tick(.01,0,1,0);
            Check(d.drs&&d.speed>standard.speed);
            d.Tick(.01,0,0,1);Check(!d.drs);
            d=new Drive(track){strategy=true,speed=60,progress=i*track.step,wet=1};
            d.ToggleWing();Check(!d.drs);d.wet=0;
        }
        Check(eligible>0);
        var grid=new Grid(new Drive(track),7,2,1);
        for(int j=0;j<1000;j++)grid.Tick(.01,0,1,0,false,false);
        Check(grid.Order().Length==8&&grid.laps==2);
        Console.WriteLine("Eight-car start and DRS tests passed at "+eligible+" Marina Bay samples.");
    }
}
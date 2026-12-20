using System;
using System.IO;
using Gridline;
class Pace {
    static void Main(){
        foreach(var t in Circuit.Read(File.ReadAllText("Assets/Resources/Circuits.txt"))){
            var g=new Grid(new Drive(t){Assisted=true,BrakeAssist=true},5,1,1);
            foreach(var d in g.cars)d.strategy=true;
            for(int i=0;i<48000;i++){
                g.Tick(.01,0,1,0,false,false);
                if(Array.TrueForAll(g.times,v=>v>0))break;
            }
            double time=0;
            for(int i=1;i<=5;i++){
                if(g.times[i]==0)throw new Exception("Failed to finish");
                time+=g.times[i];
            }
            Console.WriteLine(t.id+" "+(time/5).ToString("F2"));
        }
    }
}

using Gridline;
using System;
using System.IO;
class V9Test {
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Main(){
        foreach(var t in Circuit.Read(File.ReadAllText("Assets/Resources/Circuits.txt"))){
            var d=new Drive(t){strategy=true,player=true,pit=true,progress=t.length-321,speed=97,offset=4,nextTyre=1,damage=.35};
            int stops=0;
            for(int j=0;j<5000;j++){
                bool waiting=d.service>0;
                d.Tick(.01,0,1,0);
                if(!waiting&&d.service>0){
                    Check(d.laps==1&&Math.Abs(d.progress-t.Box)<.01&&d.offset < -t.width-1,"pit alignment");
                    stops++;
                }
                if(!d.InLane&&d.laps>0)break;
            }
            Check(stops==1&&!d.InLane&&d.compound==1&&d.damage==0&&!d.CanBook(2),"exit "+t.name);
            d=new Drive(t){Assisted=true,BrakeAssist=true};
            double time=0,total=0;
            for(int j=0;j<60000&&d.laps<2;j++){
                int n=d.laps;
                d.Tick(.01,0,1,0);time+=.01;
                if(n!=d.laps){
                    Check(Math.Abs(d.lastLap-d.splits[0]-d.splits[1]-d.splits[2])<1e-6,"sectors");
                    total+=d.lastLap;
                    Check(Math.Abs(time-total-d.clock)<1e-6,"clock");
                }
            }
            Check(d.laps==2,"laps");
        }
        Console.WriteLine("Ten circuits passed pit location, entry at speed, service, exit and lap splits.");
    }
}

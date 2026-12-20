using System;
using System.IO;
using Gridline;
class Smoke {
    static void TestEdges(Circuit t){
        foreach(int side in new[]{-1,1}){
            var wall=new Drive(t){speed=45,offset=side*(t.width+1.3),heading=.22*side};
            bool hit=false;
            for(int i=0;i<1200;i++){
                double prior=wall.offset, incomingSpeed=wall.speed;
                wall.Tick(.01,side*.32,1,0);
                hit|=wall.contact;
                if(Math.Abs(wall.offset-prior)>(incomingSpeed+12.8*.01)*.01+1e-7 || double.IsNaN(wall.offset))throw new Exception("Offset discontinuity");
            }
            if(!hit)throw new Exception("No contact");
        }
        Array.Clear(t.bend,0,t.Count); // isolate contact response on a straight
        foreach(int side in new[]{-1,1})foreach(double dt in new[]{.005,.01,1.0/120}){
            var d=new Drive(t);
            if(d.Assisted||d.BrakeAssist||d.Traction)throw new Exception("Defaults");
            d.speed=50;d.offset=side*(t.width+1.4);
            for(int n=0;n<100;n++)d.Tick(dt,0,1,0);
            if(Math.Abs(d.offset-side*(t.width+1.4))>.001||d.runoff<=0)throw new Exception("Apron drift");
            d.heading=side*.25;
            for(int n=0;n<100&&!d.contact;n++)d.Tick(dt,0,0,0);
            if(!d.contact||d.speed<35||d.impact<=0)throw new Exception("Glancing contact");
            for(int n=0;n<100;n++)d.Tick(dt,0,1,0);
            if(Math.Abs(d.offset-side*d.Edge)>.001)throw new Exception("Wall bounced");
            for(int n=0;n<40;n++)d.Tick(dt,-side,1,0);
            if(side*d.offset>=d.Edge-.05)throw new Exception("Stuck");
            var a=new Drive(t){Assisted=true,BrakeAssist=true,offset=3*side,speed=20};
            for(int n=0;n<100;n++)a.Tick(dt,0,1,0);
            if(Math.Abs(a.offset-3*side)>.001)throw new Exception("Assist centres");
        }
    }
    static void Main(){
        var tracks=Circuit.Read(File.ReadAllText("Assets/Resources/Circuits.txt"));
        if(tracks.Length!=10)throw new Exception("Missing circuit");
        foreach(var t in tracks){
            var d=new Drive(t){Assisted=true,BrakeAssist=true};
            double max=0;
            for(int i=0;i<36000 && d.laps<2;i++){
                d.Tick(.01,0,1,0);
                if(double.IsNaN(d.speed+d.offset+d.heading+d.progress))throw new Exception(t.id);
                max=Math.Max(max,Math.Abs(d.offset));
            }
            Console.WriteLine("{0} {1} laps {2:F1}s peak offset {3:F2}m",t.id,d.laps,d.lastLap,max);
            if(d.laps!=2 || d.lastLap<30 || max>d.Edge+.001)throw new Exception("Lap check");
            var manual=new Drive(t);manual.Assisted=false;
            for(int i=0;i<100;i++)manual.Tick(.01,0,1,0);
            manual.Tick(.01,1,1,0);
            if(manual.steer<=0 || manual.speed<10)throw new Exception("Steering/acceleration");
            for(int i=0;i<100;i++)manual.Tick(.01,0,0,1);
            if(manual.speed!=0)throw new Exception("Braking");
            TestEdges(t);
        }
    }
}

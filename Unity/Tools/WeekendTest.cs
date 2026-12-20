using Gridline;
using System;
using System.IO;
class WeekendTest {
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Main(){
        var tracks=Circuit.Read(File.ReadAllText("Assets/Resources/Circuits.txt"));
        foreach(var t in tracks){
            var d=new Drive(t){Assisted=true,BrakeAssist=true};
            var g=new Grid(d,5,1,1);
            for(int i=0;i<36000;i++){
                g.Tick(.01,0,1,0,i<1500,false);
                if(Array.TrueForAll(g.times,x=>x>0))break;
            }
            Check(g.Position>=1&&g.Position<=6&&g.charge<.01,"race");
            Check(Array.TrueForAll(g.times,x=>x>30),"finish "+t.name);
            Console.WriteLine(t.name+" 6 finishers, P"+g.Position);
        }
        var a=new Drive(tracks[0]);var b=new Drive(tracks[0]);
        using(var host=new Duel(null,0,3,0))
        using(var guest=new Duel("127.0.0.1",0,3,0)){
            for(int i=0;i<100;i++){
                host.Poll(i*.02,a,0);guest.Poll(i*.02,b,0);
                System.Threading.Thread.Sleep(1);
            }
            Check(host.Ready&&guest.Ready&&Math.Abs(host.Start-guest.Start)<.1,"sync");
            a.progress=44;b.offset=-2;
            for(int i=100;i<130;i++){
                host.Poll(i*.02,a,0);guest.Poll(i*.02,b,0);
                System.Threading.Thread.Sleep(1);
            }
            Check(guest.Distance==44&&host.Offset==-2,"state");
            a.progress=0;a.laps=3;
            for(int i=0;i<10;i++){host.Poll(5+i*.1,a,320);guest.Poll(5+i*.1,b,0);System.Threading.Thread.Sleep(1);}
            Check(guest.Finish==320,"finish packet");
            host.Poll(6,a,320);host.Poll(14,a,320);Check(host.Lost,"timeout");
        }
        using(var host=new Duel(null,0,3,0))
        using(var guest=new Duel("127.0.0.1",1,1,0)){
            for(int i=0;i<20;i++){host.Poll(i*.05,a,0);guest.Poll(i*.05,b,0);System.Threading.Thread.Sleep(1);}
            Check(!host.Ready&&!guest.Ready&&host.Mismatch&&guest.Mismatch,"mismatch");
        }
        Console.WriteLine("UDP loopback passed");
    }
}

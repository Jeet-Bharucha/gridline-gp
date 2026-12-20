using System;
using System.Diagnostics;
using System.Threading;
using Gridline;
class ClanServer {
    static void Main(){
        string pin=Environment.GetEnvironmentVariable("GRIDLINE_ROOM")??"";
        if(pin.Length!=8||Club.Clean(pin,8)!=pin)
            throw new ArgumentException("Set GRIDLINE_ROOM to eight uppercase letters or digits.");
        using(var lobby=new Club.Server(pin)){
            var watch=Stopwatch.StartNew();
            Console.WriteLine("Gridline GP private clan room listening on UDP 41788.");
            while(true){
                lobby.Poll(watch.Elapsed.TotalSeconds);
                Thread.Sleep(5);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Gridline {
// One private, non-contact race. All counters use integer wire units.
public sealed class Club : IDisposable {
    public const int Port=41788;
    public sealed class Driver {
        public string Name,Tag;
        public int Id,Distance,Offset,Heading,Speed,Finish,Paint,Seq;
        public double Seen;
        public IPEndPoint Endpoint;
        public string Encode(){return string.Join(",",Id,Name,Tag,Paint,Distance,Offset,Heading,Speed,Finish);}
        public static Driver Read(string row){
            var a=row.Split(',');
            if(a.Length!=9)return null;
            var d=new Driver{Name=Clean(a[1],10),Tag=Clean(a[2],4)};
            if(!int.TryParse(a[0],out d.Id)||!int.TryParse(a[3],out d.Paint)||!int.TryParse(a[4],out d.Distance)||
               !int.TryParse(a[5],out d.Offset)||!int.TryParse(a[6],out d.Heading)||!int.TryParse(a[7],out d.Speed)||!int.TryParse(a[8],out d.Finish))return null;
            if(d.Paint<0||d.Paint>=Design.Count||d.Distance<0||d.Distance>36000000||Math.Abs((long)d.Offset)>11000||Math.Abs((long)d.Heading)>13000||
               d.Speed<0||d.Speed>98000||d.Finish< -1||d.Finish>86400000||d.Tag==""||d.Name=="")return null;
            return d;
        }
    }
    public static string Clean(string text,int len){
        string result="";
        foreach(char c in (text??"").ToUpperInvariant()){
            if(c>='A'&&c<='Z'||c>='0'&&c<='9')result+=c;
            if(result.Length==len)break;
        }
        return result;
    }
    public class Server : IDisposable {
        readonly UdpClient udp;
        readonly string pin;
        readonly List<Driver> cars=new List<Driver>();
        int track=-1,laps,seq;
        double next,start=-1;
        public Server(string invite){
            pin=invite;udp=new UdpClient(Port);
        }
        public void Dispose(){udp.Close();}
        void Send(string text,IPEndPoint peer){
            byte[] bytes=Encoding.ASCII.GetBytes(text);
            try{udp.Send(bytes,bytes.Length,peer);}catch(SocketException){}
        }
        public void Poll(double now){
            for(int i=cars.Count-1;i>=0;i--){
                var d=cars[i];
                if(now-d.Seen<=8)continue;
                if(start<0)cars.RemoveAt(i);else if(d.Finish==0)d.Finish=-1;
            }
            if(cars.Count==0){start=-1;track=-1;}
            for(int j=0;j<120&&udp.Available>0;j++){
                IPEndPoint ep=null;
                byte[] bytes;
                try{bytes=udp.Receive(ref ep);}
                catch(SocketException e){
                    if(e.SocketErrorCode==SocketError.ConnectionReset)continue;
                    throw;
                }
                if(bytes.Length>160)continue;
                var a=Encoding.ASCII.GetString(bytes).Split('|');
                int circuit,n,q;
                if(a.Length!=7||a[0]!="G81"||a[1]!=pin||!int.TryParse(a[2],out circuit)||!int.TryParse(a[3],out n)||
                   !int.TryParse(a[4],out q)||circuit<0||circuit>9||n!=1&&n!=3&&n!=5)continue;
                var d=Driver.Read(a[6]);if(d==null||d.Finish<0)continue;
                int index=cars.FindIndex(c=>c.Endpoint.Equals(ep)&&c.Id==d.Id);
                if(a[5]=="bye"){
                    if(index>=0&&start<0)cars.RemoveAt(index);
                    else if(index>=0&&cars[index].Finish==0)cars[index].Finish=-1;
                    continue;
                }
                if(track<0){track=circuit;laps=n;}
                if(track!=circuit||laps!=n){Send("ERR|Match track and lap count",ep);continue;}
                if(index<0){
                    if(start>=0||cars.Count>=12||cars.Exists(c=>c.Id==d.Id)){Send("ERR|Race started or full",ep);continue;}
                    index=cars.Count;cars.Add(d);
                }else{
                    var prev=cars[index];if(prev.Seq>=q||prev.Finish<0)continue;
                    d.Name=prev.Name;d.Tag=prev.Tag;d.Paint=prev.Paint;
                    if(prev.Finish>0)d.Finish=prev.Finish;
                }
                d.Endpoint=ep;d.Seq=q;d.Seen=now;cars[index]=d;
                if(start<0&&a[5]=="go"&&index==0&&cars.Count>=2)start=now+5;
                if(now<start||start<0){d.Distance=index*5000;d.Offset=index%2==0?2000:-2000;d.Speed=0;d.Finish=0;}
            }
            if(now<next||cars.Count==0)return;
            next=now+(start<0?.12:.047);
            var packet=new StringBuilder("GRID81|").Append(++seq).Append('|').Append(start<0?-1:(int)Math.Max(0,(start-now)*1000));
            foreach(var c in cars)packet.Append('|').Append(c.Encode());
            string text=packet.ToString();
            foreach(var c in cars)if(c.Finish>=0&&now-c.Seen<8)Send(text,c.Endpoint);
        }
    }
    readonly UdpClient socket;
    readonly IPEndPoint endpoint;
    readonly string header;
    readonly Driver me;
    public readonly List<Driver> Drivers=new List<Driver>();
    public int Self=-1;
    public string Error="";
    public double Start=-1;
    public bool Launch;
    int seq,received;
    double next,last;
    public Club(string ip,string pin,int track,int laps,string name,string tag,int paint,double now){
        IPAddress addr;
        if(!IPAddress.TryParse(ip,out addr)||addr.GetAddressBytes().Length!=4||addr.GetAddressBytes()[0]>=224||addr.GetAddressBytes()[0]==0||
           pin.Length!=8||Clean(pin,8)!=pin||Clean(tag,4)==""||Clean(name,10)=="")throw new ArgumentException();
        endpoint=new IPEndPoint(addr,Port);
        header="G81|"+pin+"|"+track+"|"+laps+"|";
        me=new Driver{Id=Guid.NewGuid().GetHashCode(),Name=Clean(name,10),Tag=Clean(tag,4),Paint=paint};
        socket=new UdpClient(0);last=now;
    }
    void Send(string action){
        var bytes=Encoding.ASCII.GetBytes(header+(++seq)+"|"+action+"|"+me.Encode());
        socket.Send(bytes,bytes.Length,endpoint);
    }
    public void Dispose(){try{Send("bye");}catch(SocketException){}socket.Close();}
    public void Poll(double now,Drive d,double finish){
        if(now>=next){
            next=now+(Start<0?.125:.047);
            me.Distance=(int)(Grid.Distance(d)*1000);me.Offset=(int)(d.offset*1000);
            me.Speed=(int)(d.speed*1000);me.Heading=(int)(d.heading*10000);me.Finish=(int)(finish*1000);
            Send(Launch?"go":"race");
        }
        for(int j=0;j<24&&socket.Available>0;j++){
            IPEndPoint from=null;var b=socket.Receive(ref from);
            if(!endpoint.Equals(from)||b.Length>1200)continue;
            var a=Encoding.ASCII.GetString(b).Split('|');
            if(a.Length==2&&a[0]=="ERR"){Error=a[1];return;}
            int q,ms;
            if(a.Length<4||a.Length>15||a[0]!="GRID81"||!int.TryParse(a[1],out q)||q<=received||!int.TryParse(a[2],out ms)||ms< -1||ms>5000)continue;
            var snapshot=new List<Driver>();
            for(int i=3;i<a.Length;i++){var driver=Driver.Read(a[i]);if(driver==null)break;snapshot.Add(driver);}
            int self=snapshot.FindIndex(x=>x.Id==me.Id);
            if(snapshot.Count!=a.Length-3||self<0||Start>=0&&snapshot.Count!=Drivers.Count)continue;
            Self=self;Drivers.Clear();Drivers.AddRange(snapshot);
            last=now;received=q;
            if(Start<0&&ms>=0)Start=now+ms*.001;
        }
        if(now-last>9)Error="Room unavailable. Check IP, invite and connection.";
    }
    public int Slot(int local){return (Self+local)%Drivers.Count;}
    public int Points(string tag){
        int points=0;
        foreach(var d in Drivers)if(d.Tag==tag&&d.Finish>0)
            points+=12-Drivers.FindAll(c=>c.Finish>0&&(c.Finish<d.Finish||c.Finish==d.Finish&&Drivers.IndexOf(c)<Drivers.IndexOf(d))).Count;
        return points;
    }
    public string Scores(){
        var totals=new Dictionary<string,int>();
        foreach(var d in Drivers){
            if(!totals.ContainsKey(d.Tag))totals[d.Tag]=Points(d.Tag);
        }
        var rows=new List<string>();
        foreach(var t in totals)rows.Add(t.Key+" "+t.Value);
        rows.Sort((a,b)=>totals[b.Split(' ')[0]].CompareTo(totals[a.Split(' ')[0]]));
        return string.Join("   ",rows.ToArray());
    }
}
}

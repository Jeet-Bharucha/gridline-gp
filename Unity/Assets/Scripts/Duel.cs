using System;
using System.Net;
using System.Net.Sockets;

namespace Gridline {
// Private network, two peers. Each driver simulates their own non-contact car.
public sealed class Duel : IDisposable {
    public const int Port=41786;
    readonly UdpClient udp;
    readonly int track,laps,id=Guid.NewGuid().GetHashCode()|1;
    readonly bool host;
    IPEndPoint peer;
    int other,sequence,received;
    double last,sendAt;
    public bool Ready,Lost,Mismatch;
    public double Start=double.PositiveInfinity,Finish,Distance,Offset,Heading,Speed;
    public static bool Local(IPAddress ip){
        var b=ip.GetAddressBytes();
        return b.Length==4&&(b[0]==10||b[0]==127||(b[0]==192&&b[1]==168)||(b[0]==172&&b[1]>=16&&b[1]<32));
    }
    public Duel(string address,int circuit,int count,double now){
        track=circuit;laps=count;host=address==null;last=now;
        if(!host){
            IPAddress ip;
            if(!IPAddress.TryParse(address,out ip)||!Local(ip))throw new ArgumentException("Use a private IPv4 address.");
            peer=new IPEndPoint(ip,Port);
        }
        udp=new UdpClient(host?Port:0);
    }
    readonly int room;
    public Duel(string relay,string pin,bool server,int circuit,int count,double now){
        track=circuit;laps=count;host=server;last=now;
        IPAddress ip;
        if(!IPAddress.TryParse(relay,out ip)||ip.GetAddressBytes().Length!=4||ip.GetAddressBytes()[0]>=224||ip.GetAddressBytes()[0]==0||
           !int.TryParse(pin,out room)||room<10000000||room>99999999)throw new ArgumentException("Relay or invite invalid.");
        peer=new IPEndPoint(ip,41787);
        udp=new UdpClient(0);
    }
    public void Dispose(){udp.Close();}
    static int I(byte[] b,int k){return BitConverter.ToInt32(b,k*4);}
    public void Poll(double now,Drive car,double finish){
        for(int j=0;j<32&&udp.Available>0;j++){
            IPEndPoint from=null;
            var b=udp.Receive(ref from);
            if(peer!=null&&!from.Equals(peer))continue;
            if(room==0?(b.Length!=52||!Local(from.Address)):(b.Length!=56||I(b,13)!=room))continue;
            if(I(b,0)!=0x47503531)continue;
            if(I(b,1)!=track||I(b,2)!=laps){
                Mismatch=true;
                if(host&&peer==null&&now>=sendAt){
                    sendAt=now+.5;Buffer.BlockCopy(BitConverter.GetBytes(track),0,b,4,4);Buffer.BlockCopy(BitConverter.GetBytes(laps),0,b,8,4);
                    udp.Send(b,b.Length,from);
                }
                continue;
            }
            if(I(b,3)==0||other!=0&&other!=I(b,3)||I(b,4)!=0&&I(b,4)!=id||I(b,5)<=received)continue;
            if(!host&&I(b,4)!=id)continue;
            if(I(b,7)<0||I(b,7)>car.road.length*laps*1000+2000||Math.Abs((long)I(b,8))>car.Edge*1000+1||
               Math.Abs((long)I(b,9))>13000||I(b,10)<0||I(b,10)>98000||I(b,11)<0||I(b,12)!=(host?0:1))continue;
            other=I(b,3);peer=from;received=I(b,5);last=now;Mismatch=false;
            if(!Ready&&I(b,4)==id){
                if(host){Ready=true;Start=now+4;}
                else if(I(b,6)>=0&&I(b,6)<=4000){Ready=true;Start=now+.001*I(b,6);}
            }
            Distance=.001*I(b,7);Offset=.001*I(b,8);Heading=.0001*I(b,9);
            Speed=.001*I(b,10);Finish=.001*I(b,11);
        }
        Lost=now-last>(Ready?6:60);
        if(peer==null||now<sendAt||Lost)return;
        sendAt=now+.04;
        int[] values={0x47503531,track,laps,id,other,++sequence,Ready?(int)Math.Max(0,(Start-now)*1000):-1,
            (int)((car.laps*car.road.length+car.progress)*1000),(int)(car.offset*1000),(int)(car.heading*10000),
            (int)(car.speed*1000),(int)(finish*1000),host?1:0};
        byte[] packet=new byte[room==0?52:56];Buffer.BlockCopy(values,0,packet,0,52);
        if(room!=0)Buffer.BlockCopy(BitConverter.GetBytes(room),0,packet,52,4);
        udp.Send(packet,packet.Length,peer);
    }
}
}

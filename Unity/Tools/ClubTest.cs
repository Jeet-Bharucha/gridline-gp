using System;
using System.IO;
using Gridline;
class ClubTest {
    static void Assert(bool test,string reason){if(!test)throw new Exception(reason);}
    static int Kit(int id){
        var d=Design.TeamLook(id,new Design{number=id});
        d.carbon=id%4;
        return d.Code;
    }
    static void Main(){
        var track=Circuit.Read(File.ReadAllText("Assets/Resources/Circuits.txt"))[0];
        var a=new Club[13];var d=new Drive[13];double now=0;
        using(var server=new Club.Server("12489632")){
            try{
                for(int i=0;i<13;i++){
                    d[i]=new Drive(track);
                    a[i]=new Club("127.0.0.1","12489632",0,3,"Driver"+i,i%2==0?"TEAM":"EAST",Kit(i%12),now);
                    a[i].Poll(now,d[i],0);System.Threading.Thread.Sleep(5);server.Poll(now);
                }
                for(int step=0;step<120;step++){
                    now+=.075;
                    if(step==10){
                        Assert(a[12].Error!="","13th racer accepted");
                        for(int k=0;k<12;k++)Assert(a[k].Drivers.Count==12&&a[k].Self==k,"roster");
                        a[0].Launch=true;
                    }
                    server.Poll(now);
                    for(int k=0;k<13;k++){
                        if(step==90)d[k].progress=100+k;
                        a[k].Poll(now,d[k],step>100&&k<11?100+k:0);
                    }
                    System.Threading.Thread.Sleep(2);
                }
                for(int k=0;k<12;k++){
                    for(int j=0;j<12;j++)Assert(a[k].Drivers[j].Paint==Kit(j),"paint sync");
                    Assert(a[k].Start>5&&a[k].Start<7,"countdown");
                    Assert(a[k].Drivers[8].Distance==108000&&a[k].Drivers[9].Finish==109000,"exchange");
                    Assert(a[k].Scores().Contains("TEAM 42")&&a[k].Scores().Contains("EAST 35"),"clan score");
                }
                a[11].Dispose();a[11]=null;
                for(int i=0;i<5;i++){now+=.1;server.Poll(now);a[1].Poll(now,d[1],101);System.Threading.Thread.Sleep(5);}
                Assert(a[1].Drivers[11].Finish==-1,"DNF");
                Console.WriteLine("12 clients passed, room capacity, countdown, positions, times, team scores and disconnect.");
            }finally{foreach(var client in a)if(client!=null)client.Dispose();}
        }
    }
}

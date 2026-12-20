using System;
using Gridline;
class TeamTest {
    static void Main(){
        if(Design.Teams.Length!=12)throw new Exception("roster");
        var original=new Design{number=48,kit=2,carbon=3};
        for(int id=0;id<Design.Teams.Length;id++){
            var d=Design.Decode(Design.TeamLook(id,original).Code);
            if(d.StudioTeam!=id||d.number!=48||d.kit!=2||d.carbon!=0||original.carbon!=3)
                throw new Exception("Team selection");
            var ink=new int[4];
            for(int i=0;i<256;i++)for(int j=0;j<512;j++)ink[d.InkAt(i,j)]++;
            if(ink[0]==0||ink[1]==0||ink[3]==0)throw new Exception("Missing graphics");
        }
        Console.WriteLine("12 team paint masks, race numbers, kit and design sync passed");
    }
}
using Gridline;
using System;
using System.Collections.Generic;
class DesignTest {
    static void Main(){
        var old=Design.Decode(Design.Legacy-1);
        if(old.carbon!=0||old.Code!=Design.Legacy-1)throw new Exception("8.1 design");
        var look=new Design{body=1,number=7};
        foreach(int n in new[]{3,2,1,0}){
            look.CycleCarbon();look=Design.Decode(look.Code);
            if(look.carbon!=n||look.Exposed(0,128,250)!=(n==1||n==3)||look.Exposed(0,90,250)!=(n>=2)||look.Exposed(3,128,380))
                throw new Exception("Factory finish and number");
        }
        var seen=new HashSet<string>();
        var samples=new Random(81);
        for(int i=0;i<10000;i++){
            int c=i==0?Design.Count-1:samples.Next(Design.Count);
            var design=Design.Decode(c);
            if(design.carbon!=c/Design.Legacy||design.kit>2)throw new Exception("carbon id");
            if(Design.Decode(c).Code!=c)throw new Exception("design codec");
        }
        for(int n=0;n<100;n++){
            var d=new Design{number=n};
            var a=new char[64*50];
            for(int y=362;y<412;y++)for(int x=96;x<160;x++)
                a[(y-362)*64+x-96]=(char)d.InkAt(x,y);
            if(!seen.Add(new string(a)))throw new Exception("duplicate race number");
        }
        for(int i=0;i<6;i++){
            var d=new Design{pattern=i};
            int[] histogram=new int[4];
            for(int y=0;y<512;y++)for(int x=0;x<256;x++)histogram[d.InkAt(x,y)]++;
            if(histogram[3]==0||i>0&&histogram[1]==0)throw new Exception("missing ink");
        }
        Console.WriteLine("100 numbers, 6 patterns and 10000 design round trips passed.");
    }
}

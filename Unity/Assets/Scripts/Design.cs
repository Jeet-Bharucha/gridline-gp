namespace Gridline {
// Mixed-radix encoding keeps the clan packet to one integer per car.
public struct Design {
    public int body,trim,pattern,finish,rims,number,helmet,suit,kit,carbon;
    public const int Legacy=12*12*6*3*4*100*6*6*3;
    public const int Count=Legacy*4;
    public int Code => carbon*Legacy+body+12*(trim+12*(pattern+6*(finish+3*(rims+4*(number+100*(helmet+6*(suit+6*kit)))))));
    public static Design Decode(int value){
        if(value<0||value>=Count)throw new System.ArgumentOutOfRangeException();
        int Take(int radix){int v=value%radix;value/=radix;return v;}
        return new Design{body=Take(12),trim=Take(12),pattern=Take(6),finish=Take(3),rims=Take(4),
            number=Take(100),helmet=Take(6),suit=Take(6),kit=Take(3),carbon=Take(4)};
    }
    public void CycleCarbon(){carbon=(carbon+3)%4;}
    public bool Exposed(int ink,int x,int y){
        if(ink==3||y>=362&&y<412&&System.Math.Abs(2*x-255)<32)return false;
        if(carbon==3)return true;
        // Keep a visible spine in factory paint even without a stripe decal.
        bool accent=ink==1||pattern==0&&System.Math.Abs(2*x-255)<12;
        return carbon==1?accent:carbon==2&&ink==0&&!accent;
    }
    // A longitudinal texture projected over the nose, cowl and flanks.
    static readonly string[] glyphs={"75557","26227","71747","71717","55711","74717","74757","71111","75757","75717"};
    public int StudioTeam => body==6&&trim==7&&pattern==3?0:body==0&&trim==5&&pattern==1?1:body==2&&trim==6&&pattern==2?2:-1;
    public static Design TeamLook(int id,Design current){
        if(id<0||id>2)throw new System.ArgumentOutOfRangeException();
        current.body=id==0?6:id==1?0:2;
        current.trim=id==0?7:id==1?5:6;
        current.pattern=id==0?3:id;
        current.helmet=current.suit=id==0?1:id==1?0:2;
        current.carbon=0;current.rims=0;current.finish=id==0?1:0;
        return current;
    }
    public int InkAt(int x,int y){
        int u=System.Math.Abs(2*x-255);
        if(y>=362&&y<412&&u<32){
            int row=(y-362)/10;
            int px=127-x+14+(row-2);
            if(px>=0&&px<28&&px%16<12){
                int digit=px<16?number/10:number%10;
                if(((glyphs[digit][row]-'0')&(4>>(px%16/4)))!=0)return 3;
            }
            return 2;
        }
        if(StudioTeam==0){
            if(y>422||y>410&&u<12)return 1;
            int slash=(y+u*2)%151;
            return slash<10||slash>125&&u>110?1:0;
        }
        if(StudioTeam==1)return u>6&&u<15||u>123&&u<138?1:0;
        if(StudioTeam==2)return u>64&&((y+u)%164)<82?1:0;
        int sweep=u+(y-240)*3/5;
        switch(pattern){
            case 1:return u<13||u>=144&&u<178?1:u<20||u>=178&&u<184?2:0;
            case 2:return sweep>165?2:sweep>112||u<8?1:0;
            case 3:return (u+y*2)%92<16?1:(u+y*2)%92<43?2:0;
            case 4:
                int v=(int)(u+wave[y]+wave[(y+u)%512]*.52f+100);
                return v%83<7||v%83>74?2:v%83<42?1:0;
            case 5:return u<18?1:((u/28+y/22)%2==0&&u>95&&y>110&&y<292)?1:u>79?2:0;
            default:return 0;
        }
    }
    static readonly int[] wave=Wave();
    static int[] Wave(){
        var a=new int[512];
        for(int i=0;i<a.Length;i++)a[i]=(int)(27*System.Math.Sin(i*.049)+9*System.Math.Cos(i*.11));
        return a;
    }
}
}

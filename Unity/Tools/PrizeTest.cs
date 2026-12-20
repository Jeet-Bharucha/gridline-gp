using System;
using Gridline;
class PrizeTest {
    static void Main(){
        int[] podium={1500,1000,650},parts={5,3,2};
        for(int i=0;i<3;i++){
            int[] finish={0,1,2,3,4,5};
            finish[0]=i;finish[i]=0;
            var player=new Career();
            int before=player.credits,bp=player.prints;
            Console.WriteLine("P"+(i+1)+" "+player.Reward(finish,true));
            if(player.credits!=before+podium[i]||player.prints!=bp+parts[i]||player.round!=1||player.starts!=1)throw new Exception("Incorrect podium award");
            var guest=new Career();guest.Award(i+1);
            if(guest.round!=0||guest.credits!=player.credits||guest.prints!=player.prints)throw new Exception("Multiplayer award");
        }
        for(int i=2;i<=12;i++)if(Career.Cash(i)>Career.Cash(i-1)||Career.Parts(i)>Career.Parts(i-1))throw new Exception("Prize order");
    }
}

using System;

namespace BayBay
{
    // One branch has nine ordinary increments and a shared promotion every ten levels.
    public readonly struct WorkshopStats
    {
        public readonly float speed,turn,hp,damage,support;

        public static int Level(PlayerAircraftDTO record,int i)
        {
            var u=record?.upgrades;
            return Math.Max(1,(i==0?u?.engine:i==1?u?.armor:u?.weapon)??1);
        }

        public WorkshopStats(PlayerAircraftDTO record,int next=-1)
        {
            int promotions=Math.Max(1,record?.star??1)-1;
            int e=Level(record,0)-1-promotions+(next==0?1:0);
            int a=Level(record,1)-1-promotions+(next==1?1:0);
            int w=Level(record,2)-1-promotions+(next==2?1:0);
            if(next==3) promotions++;
            speed=1+e*.004f/3+promotions*.005f;
            turn=1+e*.002f+promotions*.0075f;
            hp=1+a*.004f+promotions*.02f;
            damage=1+w*.01f/3+promotions*.015f;
            support=1+(damage-1)*.5f;
        }
    }
}

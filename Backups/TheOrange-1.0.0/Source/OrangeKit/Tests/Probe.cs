using System;
using System.Collections.Generic;
using System.Globalization;
using NightOrchard;

class Probe
{
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        if(args.Length>0 && args[0]=="plan")return PlanShot.Select(args);
        if(args.Length==0 || args[0]=="shots")
        {
            int scale=args.Length>1?int.Parse(args[1]):1;
            for(int i=-15*scale;i<=15*scale;i++)
            {
                var o=new Orchard();var s=o.S;
                int first=-1;
                o.Feedback=p=>{if(p.Kind==Pulse.Hit && first<0)first=p.Count;};
                var preview=new PathNode[8];
                double rad=i*Math.PI/36/scale;
                float dx=(float)Math.Sin(rad),dy=-(float)Math.Cos(rad);
                int n=o.Predict(dx,dy,preview);
                if(!o.Shoot(dx,dy))throw new Exception("No fire");
                int steps=Finish(o);
                int expected=preview[n-1].brick;
                if(expected!=(first==-1?0:first))throw new Exception("Preview mismatch "+i+" "+first+" "+expected);
                Console.WriteLine("{0,3}°  {1:F2}s  hits {2,2} bricks {3} merge {4} seeds {5} score {6} aim {7,4:F0} head {8:F0}  {9}",i*5.0/scale,steps/90f,s.hitCount,s.broken,s.merges,o.P.seeds,s.score,s.aim,o.Headroom,s.reason);
            }
            return 0;
        }
        int runs=args.Length>1?int.Parse(args[1]):5;
        bool print=args[0]=="detail";
        int cap=args.Length>2?int.Parse(args[2]):80;
        bool compare=args[0]=="compare";
        for(int p=0;p<(compare?6:3);p++)
        for(int i=0;i<runs;i++)Trial(p,8128+i,cap,print,compare);
        return 0;
    }

    static int Finish(Orchard o)
    {
        int steps=0;
        while(o.Busy&&steps<1600){o.Step();steps++;}
        if(o.Busy)throw new Exception("stalled");
        return steps;
    }
    static Orchard Trial(int policy,int seed,int maxTurns,bool print,bool compare)
    {
        bool usePress=compare ? policy>=3 : policy==2;
        int style=policy%3;
        var rng=new Random(seed);
        var o=new Orchard(seed);var s=o.S;int ticks=0,firstMerge=0,firstUpgrade=0;
        int turn=0;int solitary=0;int presses=0;int hits=0,empty=0;
        for(;turn<maxTurns && s.phase==Phase.Ready;turn++)
        {
            if(o.CanPress && s.fruit.Count>0 && usePress)
            {
                Fruit target=null; float best=-9999;
                foreach(var f in s.fruit)
                {
                    float rank=f.tier<0?2000:300-f.y-f.tier*21;
                    if(rank>best){target=f;best=rank;}
                }
                if(target!=null && (target.tier<0||o.Headroom<149))
                {
                    if(o.Press(target.id))presses++;
                    ticks+=Finish(o);
                    if(s.phase!=Phase.Ready)break;
                }
            }
            foreach(Upgrade u in new []{Upgrade.Power,Upgrade.Volley,Upgrade.Depth})
                if(o.Buy(u)){if(firstUpgrade==0)firstUpgrade=turn;break;}
            float angle=style==0?0:rng.Next(-740,741)/10f;
            if(style==2)
            {
                double most=-1e6;
                for(int j=-5;j<=5;j++)
                {
                    float proposed=j*13+rng.Next(-34,35)/10f;
                    var sim=new Orchard(s.Copy()); Shoot(sim,proposed);Finish(sim);
                    var t=sim.S;
                    double rank=(t.merges-s.merges)*16+(t.oranges-s.oranges)*90+(t.broken-s.broken)*3+sim.Headroom*.065+(t.extra-s.extra)*8+t.hitCount*.2;
                    if(t.phase==Phase.Over)rank-=9999;
                    if(rank>most){most=rank;angle=proposed;}
                }
            }
            int old=s.merges;
            Shoot(o,angle);
            int cost=Finish(o);
            ticks+=cost;hits+=s.hitCount;if(s.hitCount==0)empty++;
            if(s.merges>old&&firstMerge==0)firstMerge=turn+1;
            if(s.merges==old)solitary++;
            if(print)Console.WriteLine("P{0} T{1} {2,5:F1}° {3,4:F2}s {4} hits, {5} fruit +{6} merge. lv{7} top {8} room {9:F1} {10}",policy,turn+1,angle,cost/90f,s.hitCount,s.fruit.Count,s.merges-old,o.P.power,s.bestTier,o.Headroom,s.reason);
        }
        Console.WriteLine("{0},{1},{2},{3:F2},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13},{14},{15},{16},{17},{18},{19},{20}",policy,seed,turn,ticks/90f,s.score,s.broken,s.merges,s.bestCombo,s.bestTier,s.firstOrange,s.oranges,s.reason,firstMerge,firstUpgrade,presses,hits,empty,solitary,o.P.volley,o.P.power,o.P.depth);
        return o;
    }
    static void Shoot(Orchard o,float angle)
    {
        double r=angle*Math.PI/180;
        if(!o.Shoot((float)Math.Sin(r),-(float)Math.Cos(r)))throw new InvalidOperationException();
    }
}

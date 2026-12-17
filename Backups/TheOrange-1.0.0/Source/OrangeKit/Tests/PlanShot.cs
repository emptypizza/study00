using System;
using System.IO;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using NightOrchard;

// Offline QA helper. Reads an exported test save and proposes a relative swipe.
// It never modifies the app or save. Different floating point hardware can diverge.
static class PlanShot
{
    static void Finish(Orchard g)
    {
        for(int t=0;t<1800 && g.Busy;t++)g.Step();
        if(g.Busy)throw new Exception("Turn stalled");
    }
    public static int Select(string[] args)
    {
        var ser=new JavaScriptSerializer();
        if(args[1]=="demo")
        {
            var g=new Orchard();g.Shoot(0,-1);Finish(g);
            Console.WriteLine(ser.Serialize(new{json=ser.Serialize(g.S)}));return 0;
        }
        var raw=ser.Deserialize<Dictionary<string,string>>(File.ReadAllText(args[1]));
        var s=ser.Deserialize<Grove>(raw["json"]);
        var game=new Orchard(s);
        int radius=args.Length>2?int.Parse(args[2]):345;
        int samples=args.Length>3?int.Parse(args[3]):27;
        if(game.Busy || s.phase!=Phase.Ready)return 4;
        var options=new List<object>();
        for(int i=0;i<samples;i++)
        {
            double angle=(-74+148*i/(double)(samples-1))*Math.PI/180;
            int x=(int)Math.Round(Math.Sin(angle)*radius),y=-(int)Math.Round(Math.Cos(angle)*radius);
            var g=new Orchard(s.Copy());
            g.Shoot(x,y);Finish(g);
            var v=g.S;
            var rating=(v.merges-s.merges)*17+(v.oranges-s.oranges)*300+(v.broken-s.broken)*2+
                g.Headroom*.075+(v.extra-s.extra)*12+v.hitCount*.09+(v.bestTier-s.bestTier)*10;
            int stones=0;
            foreach(var f in v.fruit)if(f.tier==Orchard.Stone)stones++;
            rating-=stones*14;
            if(v.phase==Phase.Over)rating-=9999;
            options.Add(new{x,y,rating,v.score,broken=v.broken-s.broken,merged=v.merges-s.merges,
                orange=v.oranges-s.oranges,combo=v.combo,hits=v.hitCount,room=(int)g.Headroom,stones,lose=(int)v.reason});
        }
        var cost=new[]{game.Price(Upgrade.Volley),game.Price(Upgrade.Power),game.Price(Upgrade.Depth)};
        Console.WriteLine(ser.Serialize(new{options,cost}));
        return 0;
    }
}

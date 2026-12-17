using System;
using System.Collections.Generic;

namespace NightOrchard
{
    public enum Phase { Ready, Firing, Settling, Over }
    public enum Ending { None, Full, Recoil }
    public enum Upgrade { Volley, Power, Depth }
    public enum Pulse { Fire, Wall, Hit, Pop, Extra, Land, Merge, Orange, Press, Clear, Buy, Return, End, Ready, Warning, Harvest }

    public struct Signal
    {
        public Pulse Kind;
        public float X,Y;
        public int Tier,Count;
        public Signal(Pulse kind,float x,float y,int tier=0,int count=0)
        {Kind=kind; X=x; Y=y; Tier=tier; Count=count;}
    }

    [Serializable] public sealed class OrchardProfile
    {
        public int seeds,volley,power,depth,best,oranges,highest,lifetimeMerges,runs=1;
        public bool quiet,calm,seenHelp;
        public OrchardProfile Copy() => (OrchardProfile)MemberwiseClone();
    }

    [Serializable] public sealed class Brick
    {
        public int id,col,row,tier,hp,max;
        public float X => col*100+50;
        public float Y => row*82+48;
        public bool Sun => tier==Orchard.Sun;
        public Brick Copy() => (Brick)MemberwiseClone();
    }
    [Serializable] public sealed class Fruit
    {
        public int id,tier;
        public float x,y,vx,vy,tilt,spin,age,contact,recoil;
        public float R => Orchard.Radius(tier);
        public Fruit Copy() => (Fruit)MemberwiseClone();
    }
    [Serializable] public sealed class Fall
    {
        public int tier;
        public float x,y,left,duration;
        public Fall Copy() => (Fall)MemberwiseClone();
    }
    [Serializable] public sealed class Pip
    {
        public float x,y,dx,dy,age;
        public int hits;
        public Pip Copy() => (Pip)MemberwiseClone();
    }

    [Serializable] public sealed class Grove
    {
        public int version=1,seed,nextId=1,turn=1,score,hitCount,broken,merges,oranges,bestTier,firstOrange;
        public int combo,bestCombo,extra,energy,juice,launched,pending,falls,fallsTotal,sentToBox;
        public int lostId,bonusShots;
        public float aim=350,nextAim=-1,elapsed,clock,quiet,delay,stagger,chainLeft,kickLeft;
        public float lastDx,lastDy=-1;
        public bool droppedRow;
        public Phase phase;
        public Ending reason;
        public OrchardProfile profile=new OrchardProfile();
        public List<Brick> bricks=new List<Brick>(42);
        public List<Fruit> fruit=new List<Fruit>(54);
        public List<Pip> pips=new List<Pip>(20);
        public List<Fall> falling=new List<Fall>(24);

        public Grove Copy()
        {
            var c=(Grove)MemberwiseClone();
            c.profile=profile.Copy();
            c.bricks=bricks.ConvertAll(b=>b.Copy());
            c.fruit=fruit.ConvertAll(b=>b.Copy());
            c.pips=pips.ConvertAll(b=>b.Copy());
            c.falling=falling.ConvertAll(b=>b.Copy());
            return c;
        }
    }

    // Local coordinates run downward. The playfield and fruit basket share their x axis.
    // Every step is 1/90 second and all random decisions come from the run and row.
    public sealed partial class Orchard
    {
        public const int Sun=8,Orange=7,Stone=-1,Width=700,Rail=556,MaxRow=5,Charge=6;
        public const float Dt=1f/90f;
        public static readonly int[] Radii={27,33,40,49,60,73,90,112};
        public static readonly string[] Names={"체리","딸기","라임","자두","복숭아","배","사과","오렌지"};
        static readonly int[][] Costs={
            new[]{5,21,54,120,245,465,810},
            new[]{13,48,135,320,690},
            new[]{9,33,78,158,330}
        };
        public Grove S {get;private set;}
        public OrchardProfile P => S.profile;
        public int Balls => 3+P.volley+S.extra+S.bonusShots;
        public int Power => 1+P.power;
        public int Bottom => 411+P.depth*17;
        public bool Busy => S.phase==Phase.Firing || S.phase==Phase.Settling;
        public bool CanPress => S.phase==Phase.Ready && S.energy==Charge;
        public Action<Signal> Feedback;
        public static float Radius(int tier) => tier==Stone?40:Radii[tier];
        public static float Clamp(float v,float lo,float hi) => v<lo?lo:v>hi?hi:v;
        public static float Root(float n) => (float)Math.Sqrt(n);
        public static int Sum(int a,int b) => (int)Math.Min(999999999,(long)a+b);
        public static int Mix(int seed,int n)
        {
            unchecked
            {
                uint h=(uint)seed+0x9e3779b9u*(uint)(n+1);
                h=(h^(h>>16))*0x7feb352du;
                h=(h^(h>>15))*0x846ca68bu;
                return (int)((h^(h>>16))&0x7fffffff);
            }
        }
        public Orchard(int seed=8128,OrchardProfile profile=null)
        {
            S=new Grove{seed=seed,profile=profile??new OrchardProfile()};
            // The starting pair depends on an actual first impact and falling distance.
            Plant(2,92); Plant(3,215); Plant(0,350); Plant(1,413); Plant(2,555); Plant(0,655);
            int[] board={2,0,-2,3,-2,0,2, 1,-2,1,2,1,-2,1, -2,Sun,-2,0,-2,2,-2, -2,-2,0,-2,0,-2,-2};
            for(int i=0;i<board.Length;i++)
                if(board[i]!=-2) AddBrick(i%7,i/7,board[i],board[i]==Sun?1:i/7==0?3:i/7==1?2:1);
        }
        public Orchard(Grove saved){S=saved;}
        void Plant(int tier,float x)
        {
            S.fruit.Add(new Fruit{id=S.nextId++,tier=tier,x=x,y=Bottom-Radius(tier),age=3});
        }
        public int Level(Upgrade kind)=>kind==Upgrade.Volley?P.volley:kind==Upgrade.Power?P.power:P.depth;
        public int Price(Upgrade kind)
        {
            int i=Level(kind);
            return i>=Costs[(int)kind].Length?0:Costs[(int)kind][i];
        }
        public bool Buy(Upgrade kind)
        {
            if((uint)kind>2||S.phase!=Phase.Ready) return false;
            int p=Price(kind);
            if(p==0 || p>P.seeds)return false;
            P.seeds-=p;
            if(kind==Upgrade.Volley) P.volley++;
            else if(kind==Upgrade.Power) P.power++;
            else
            {
                int former=Bottom;
                P.depth++;
                foreach(var f in S.fruit) f.y+=Bottom-former;
            }
            Emit(Pulse.Buy,0,0,(int)kind,Level(kind));
            return true;
        }

        public void Restart(bool sameLayout)
        {
            if(S.phase!=Phase.Over)return;
            var p=P;
            p.runs=Sum(p.runs,1);
            int seed=sameLayout?S.seed:Mix(S.seed,p.runs);
            S=new Orchard(seed,p).S;
        }
        public void Emit(Pulse kind,float x,float y,int tier=0,int count=0)
        { if(Feedback!=null)Feedback(new Signal(kind,x,y,tier,count)); }

        void Give(int points,int seeds)
        {
            S.score=Sum(S.score,points);
            P.seeds=Sum(P.seeds,seeds);
            P.best=Math.Max(P.best,S.score);
        }

        void AddBrick(int col,int row,int tier,int hp)
        {
            S.bricks.Add(new Brick{id=S.nextId++,col=col,row=row,tier=tier,hp=hp,max=hp});
        }
        void NewRow()
        {
            for(int i=S.bricks.Count-1;i>=0;i--)
            {
                var b=S.bricks[i];
                if(++b.row<=MaxRow) continue;
                S.bricks.RemoveAt(i);
                if(!b.Sun) Drop(Stone,b.X,Rail-48);
            }
            int n=S.turn+1, hash=Mix(S.seed,n);
            int count=3+hash%2+(n>=12 && n%3==0?1:0);
            int mask=0;
            for(int i=0;i<count;i++)
            {
                int h=Mix(hash,i);
                int c=h%7;
                while((mask & 1<<c)!=0)c=(c+1)%7;
                mask|=1<<c;
                int t=h/7%100;
                int tier=t<40?0:t<72?1:t<91?2:3;
                if(i==0 && n%4==0 && S.extra<6) tier=Sun;
                int hp=tier==Sun?1:1+(int)(.40f*n)+h/700%Math.Max(1,2+n/8);
                AddBrick(c,0,tier,hp);
            }
        }
        public bool Shoot(float vx,float vy)
        {
            if(S.phase!=Phase.Ready || !Direction(ref vx,ref vy))return false;
            S.lastDx=vx; S.lastDy=vy;
            S.phase=Phase.Firing; S.elapsed=S.clock=S.quiet=S.delay=0;
            S.launched=0; S.pending=Balls; S.bonusShots=0; S.nextAim=-1;
            S.hitCount=S.combo=0; S.droppedRow=false; S.chainLeft=0;
            Emit(Pulse.Fire,S.aim,Rail,0,S.pending);
            return true;
        }
        public static bool Direction(ref float vx,ref float vy)
        {
            float d=Root(vx*vx+vy*vy);
            if(!(d>.00001f && d<1000000))return false;
            vx/=d;
            vy=-Math.Abs(vy/d);
            if(vy>-.235f){vy=-.235f;vx=(vx>=0?1:-1)*Root(1-vy*vy);}
            return true;
        }
        // Swipe horizontally during flight. Steering stops the moment the finger lifts.
        public void Step(float tilt=0)
        {
            if(!Busy)return;
            S.clock+=Dt;S.elapsed+=Dt;
            S.stagger=Math.Max(0,S.stagger-Dt);
            S.chainLeft=Math.Max(0,S.chainLeft-Dt);
            S.kickLeft=Math.Max(0,S.kickLeft-Dt);
            if(S.phase==Phase.Firing)
            {
                S.delay-=Dt;
                if(S.pending>0 && S.delay<=0)
                {
                    S.pips.Add(new Pip{x=S.aim,y=Rail-1,dx=S.lastDx,dy=S.lastDy});
                    S.pending--;S.launched++;S.delay+=.078f;
                }
                for(int i=S.pips.Count-1;i>=0;i--)
                {
                    var p=S.pips[i];
                    if(Travel(p))continue;
                    if(S.nextAim<0) S.nextAim=Clamp(p.x,38,Width-38);
                    S.pips.RemoveAt(i);
                }
                if(S.pending==0 && S.pips.Count==0)
                {
                    S.phase=Phase.Settling;
                    S.aim=S.nextAim>0?S.nextAim:S.aim;
                    Emit(Pulse.Return,S.aim,Rail);
                    S.droppedRow=true;
                    NewRow();
                    S.elapsed=S.quiet=0;
                }
            }
            UpdateFalls();
            if(S.phase==Phase.Over)return;
            SimulateBasket(Clamp(tilt,-1,1));
            if(S.phase!=Phase.Settling || S.falling.Count>0)return;
            if(S.quiet<.12f && S.elapsed<1.60f)return;
            foreach(var f in S.fruit){ f.vx=f.vy=f.spin=0; }
            if(S.droppedRow) S.turn++;
            S.phase=Phase.Ready; S.nextAim=-1;
            Emit(Pulse.Ready,S.aim,Rail);
        }
        void Over(Fruit f,bool recoil)
        {
            if(S.phase==Phase.Over)return;
            S.reason=recoil?Ending.Recoil:Ending.Full;
            S.phase=Phase.Over; S.lostId=f.id;
            Emit(Pulse.End,f.x,f.y,f.tier,(int)S.reason);
        }
    }
}

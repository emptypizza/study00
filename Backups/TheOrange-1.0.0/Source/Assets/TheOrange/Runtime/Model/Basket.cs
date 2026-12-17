using System;
namespace NightOrchard
{
    public sealed partial class Orchard
    {
        public float Headroom
        {
            get
            {
                float head=Bottom;
                foreach(var f in S.fruit)head=Math.Min(head,f.y-f.R);
                return head;
            }
        }
        void Drop(int tier,float x,float y)
        {
            float flight=.19f+.00036f*(Rail-y);
            // Keep emissions in destruction order. Two crates in the same lane
            // cannot occupy the entry point on the same frame.
            S.stagger=Math.Max(flight,S.stagger);
            S.falling.Add(new Fall{tier=tier,x=x,y=y,left=S.stagger,duration=S.stagger});
            S.stagger+=.155f;S.fallsTotal++;
        }
        void UpdateFalls()
        {
            for(int i=S.falling.Count-1;i>=0;i--)
            {
                var drop=S.falling[i];
                if((drop.left-=Dt)>0)continue;
                S.falling.RemoveAt(i);
                S.falls++;
                float r=Radius(drop.tier);
                var f=new Fruit{id=S.nextId++,tier=drop.tier,x=Clamp(drop.x,r,Width-r),y=r+1,
                    vy=530,spin=Mix(S.seed,S.nextId)%21-10};
                S.fruit.Add(f);S.quiet=0;
                Emit(Pulse.Land,f.x,f.y,f.tier,0);
            }
        }
        public Fruit FruitAt(float x,float y)
        {
            Fruit found=null;
            float distance=99999;
            foreach(var f in S.fruit)
            {
                float dx=x-f.x,dy=y-f.y,d=dx*dx+dy*dy;
                if(d>(f.R+8)*(f.R+8)||d>=distance)continue;
                found=f; distance=d;
            }
            return found;
        }

        // Harvest one chosen body. Its position matters since the remaining
        // stack is immediately released. The next shot gets two bonus pips.
        public bool Press(int id)
        {
            if(!CanPress)return false;
            for(int i=0;i<S.fruit.Count;i++)
            {
                var f=S.fruit[i];
                if(f.id!=id)continue;
                S.fruit.RemoveAt(i);
                S.energy=0; S.juice++;S.bonusShots=Math.Min(4,S.bonusShots+2);
                S.elapsed=S.clock=S.quiet=S.chainLeft=S.kickLeft=0;
                S.combo=0;S.droppedRow=false;S.phase=Phase.Settling;
                Give(f.tier<0?30:20<<f.tier,1);
                Emit(Pulse.Press,f.x,f.y,f.tier,2);
                return true;
            }
            return false;
        }
        void Fuse(int i,int j)
        {
            var fruit=S.fruit;
            var a=fruit[i];var b=fruit[j];
            float x=(a.x+b.x)*.5f,y=(a.y+b.y)*.5f;
            int next=a.tier+1;
            fruit.RemoveAt(j);
            fruit.RemoveAt(i);
            S.merges++;P.lifetimeMerges=Sum(P.lifetimeMerges,1);
            S.combo=S.chainLeft>0?S.combo+1:1;
            S.bestCombo=Math.Max(S.bestCombo,S.combo);
            S.chainLeft=.76f; S.kickLeft=.60f;S.quiet=0;
            S.energy=Math.Min(Charge,S.energy+1);
            Give((8<<next)*Math.Min(S.combo,5),1+next/3);
            float r=Radius(Math.Min(next,Orange));
            bool harvest=next>Orange;
            for(int k=fruit.Count-1;k>=0;k--)
            {
                var f=fruit[k];
                float dx=f.x-x,dy=f.y-y;
                float reach=f.R+r+(harvest?245:47);
                if(Math.Abs(dx)>reach||Math.Abs(dy)>reach)continue;
                float d=Root(dx*dx+dy*dy);
                if(d>reach)continue;
                if(f.tier==Stone)
                {
                    fruit.RemoveAt(k);
                    Emit(Pulse.Clear,f.x,f.y,Stone,1);
                    Give(45,1);
                    continue;
                }
                float force=(172+next*18)*Clamp((reach-d)/54,.12f,1);
                f.vx+=dx/Math.Max(1,d)*force;
                f.vy+=Math.Min(.22f,dy/Math.Max(1,d))*force-69;
                f.spin+=dx*.005f;
                if(f.vy<0) f.recoil=.4f;
            }
            if(harvest)
            {
                S.energy=Charge;
                Emit(Pulse.Harvest,x,y,Orange,2);
                return;
            }
            S.bestTier=Math.Max(S.bestTier,next);
            P.highest=Math.Max(P.highest,next);
            var merged=new Fruit{id=S.nextId++,tier=next,x=Clamp(x,r,Width-r),y=Math.Min(Bottom-r,y),
                vx=Clamp((a.vx+b.vx)*.25f,-210,210),recoil=.38f,vy=-175-11*next,tilt=(a.tilt+b.tilt)*.35f,
                spin=Clamp((a.vx-b.vx)*.008f,-2,2)};
            fruit.Add(merged);
            if(next==Orange)
            {
                S.oranges++;P.oranges=Sum(P.oranges,1);
                if(S.firstOrange==0)S.firstOrange=S.turn;
                Give(2500,10);S.energy=Charge;
            }
            Emit(next==Orange?Pulse.Orange:Pulse.Merge,merged.x,merged.y,next,S.combo);
            if(merged.y<r)Over(merged,true);
        }

        void SimulateBasket(float tilt)
        {
            var list=S.fruit;
            for(int i=0;i<list.Count;i++)
            {
                var f=list[i];
                f.age+=Dt;f.recoil=Math.Max(0,f.recoil-Dt);
                f.contact=Math.Max(0,f.contact-Dt);
                f.vy+=2010*Dt;
                f.vx=(f.vx+tilt*Dt*(f.age<.66f?1580:870))*.994f;
                f.vx=Clamp(f.vx,-570,570);
                f.tilt=Clamp(f.tilt+f.spin*Dt,-.63f,.63f);
                f.spin=(f.spin-9*f.tilt*Dt)*.928f;
                f.x+=f.vx*Dt; f.y+=f.vy*Dt;
                if(f.y<f.R){Over(f,f.recoil>0);return;}
            }
            // Position correction is split by inverse area. Inelastic contacts
            // and floor friction settle piles without discarding merge impulses.
            for(int pass=0;pass<6;pass++)
            {
                for(int i=0;i<list.Count;i++)
                {
                    var a=list[i];
                    float r=a.R;
                    if(a.x<r || a.x>Width-r)
                    {
                        a.x=Clamp(a.x,r,Width-r);
                        if((a.x==r)==(a.vx<0))a.vx*=-.29f;
                    }
                    if(a.y>Bottom-r)
                    {
                        a.y=Bottom-r;
                        if(a.vy>0)
                        {
                            if(a.vy>260 && a.contact<=0)
                            {
                                Emit(Pulse.Land,a.x,Bottom,a.tier,1);a.contact=.17f;
                            }
                            a.vy=a.vy>140?-.17f*a.vy:0;
                            a.vx*=Math.Abs(tilt)>.12f?.95f:.87f;
                            a.spin=a.vx*.004f;
                        }
                    }
                    if(a.y<r-.02f){Over(a,a.recoil>0);return;}
                    bool combined=false;
                    for(int j=i+1;j<list.Count;j++)
                    {
                        var b=list[j];float rr=r+b.R;
                        float dx=b.x-a.x,dy=b.y-a.y;
                        if(Math.Abs(dx)>=rr||Math.Abs(dy)>=rr)continue;
                        float sq=dx*dx+dy*dy;
                        if(sq>=rr*rr)continue;
                        if(a.tier==b.tier && a.tier!=Stone)
                        {
                            Fuse(i,j);
                            if(S.phase==Phase.Over)return;
                            combined=true;break;
                        }
                        float d=Root(sq);
                        float nx=d<.0001f?1:dx/d,ny=d<.0001f?0:dy/d;
                        float share=b.R*b.R/(r*r+b.R*b.R);
                        float penetration=(rr-d)*.95f;
                        a.x-=nx*penetration*share; a.y-=ny*penetration*share;
                        b.x+=nx*penetration*(1-share); b.y+=ny*penetration*(1-share);
                        if(a.y<r-.02f){Over(a,a.recoil>0);return;}
                        if(b.y<b.R-.02f){Over(b,b.recoil>0);return;}
                        float rel=(b.vx-a.vx)*nx+(b.vy-a.vy)*ny;
                        if(rel < -120 && (a.recoil>0 || b.recoil>0))
                            a.recoil=b.recoil=Math.Max(a.recoil,b.recoil);
                        if(rel>=0)continue;
                        float push=-rel*(rel< -130?1.12f:1f);
                        float slide=Clamp((b.vx-a.vx)*ny-(b.vy-a.vy)*nx,-push*.22f,push*.22f);
                        float fx=nx*push-ny*slide,fy=ny*push+nx*slide;
                        a.vx-=fx*share;a.vy-=fy*share;
                        b.vx+=fx*(1-share);b.vy+=fy*(1-share);
                        if(rel< -245 && a.contact<=0 && b.contact<=0)
                        {
                            a.contact=b.contact=.144f;
                            Emit(Pulse.Land,a.x+r*nx,a.y+r*ny,a.tier,2);
                        }
                    }
                    if(combined)i--;
                }
            }
            float speed=0;
            foreach(var f in list)
            {
                f.x=Clamp(f.x,f.R,Width-f.R);
                f.y=Math.Min(f.y,Bottom-f.R);
                speed=Math.Max(speed,f.vx*f.vx+f.vy*f.vy);
            }
            S.quiet=speed<440?S.quiet+Dt:0;
        }
    }
}

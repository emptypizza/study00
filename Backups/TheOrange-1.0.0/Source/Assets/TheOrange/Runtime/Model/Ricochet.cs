using System;

namespace NightOrchard
{
    public struct PathNode
    {
        public float x,y;
        public int brick;
    }

    public sealed partial class Orchard
    {
        public const float SeedR=10, HalfW=45, HalfH=36, Corner=14,Speed=1170;
        struct Impact
        {
            public float t,nx,ny;
            public int index;
            public void Offer(float d,float x,float y,int b)
            {
                if(d<-.0005f || d>=t) return;
                t=Math.Max(0,d);nx=x;ny=y;index=b;
            }
        }
        // Ray against an inflated rounded rectangle. A ball that clips a corner
        // bounces on its radial normal. The guide uses this exact cast.
        static void CastBrick(float x,float y,float dx,float dy,int i,ref Impact best)
        {
            const float X=HalfW-Corner, Y=HalfH-Corner, R=Corner+SeedR;
            if(Math.Abs(x)>HalfW+SeedR+Math.Abs(dx)*best.t ||
               Math.Abs(y)>HalfH+SeedR+Math.Abs(dy)*best.t)return;
            if(Math.Abs(dx)>.00001f)
            {
                float n=dx>0?-1:1;
                float t=(n*(X+R)-x)/dx;
                if(Math.Abs(y+dy*t)<=Y)best.Offer(t,n,0,i);
            }
            if(Math.Abs(dy)>.00001f)
            {
                float n=dy>0?-1:1;
                float t=(n*(Y+R)-y)/dy;
                if(Math.Abs(x+dx*t)<=X)best.Offer(t,0,n,i);
            }
            for(int a=-1;a<=1;a+=2)
            for(int b=-1;b<=1;b+=2)
            {
                float u=x-X*a,v=y-Y*b;
                float projection=-(u*dx+v*dy);
                if(projection<0 || projection-R>best.t) continue;
                float dist=u*dy-v*dx;
                float h2=R*R-dist*dist;
                if(h2<=0) continue;
                float t=projection-Root(h2);
                if(t<-.0005f || t>=best.t)continue;
                float nx=u+t*dx,ny=v+t*dy;
                if(nx*a<-.001f || ny*b<-.001f)continue;
                float r=1/Root(nx*nx+ny*ny);
                best.Offer(t,nx*r,ny*r,i);
            }
        }

        Impact Cast(float x,float y,float dx,float dy,float range)
        {
            var hit=new Impact{t=range+.0001f,index=-3};
            if(dx<-.00001f)hit.Offer((SeedR-x)/dx,1,0,-1);
            if(dx>.00001f)hit.Offer((Width-SeedR-x)/dx,-1,0,-1);
            if(dy<-.00001f)hit.Offer((SeedR-y)/dy,0,1,-1);
            if(dy>.00001f)hit.Offer((Rail-y)/dy,0,-1,-2);
            for(int i=0;i<S.bricks.Count;i++)
            {
                var b=S.bricks[i];
                CastBrick(x-b.X,y-b.Y,dx,dy,i,ref hit);
            }
            return hit;
        }
        static void Reflect(ref float dx,ref float dy,Impact hit)
        {
            float projection=2*(dx*hit.nx+dy*hit.ny);
            dx-=projection*hit.nx;dy-=projection*hit.ny;
            float d=1/Root(dx*dx+dy*dy);
            dx*=d;dy*=d;
        }

        public int Predict(float dx,float dy,PathNode[] path)
        {
            if(path.Length==0 || !Direction(ref dx,ref dy))return 0;
            float x=S.aim,y=Rail-1;
            int n=0;
            for(;n<path.Length;)
            {
                var h=Cast(x,y,dx,dy,1500);
                if(h.index==-3)break;
                x+=h.t*dx;y+=h.t*dy;
                path[n++]=new PathNode{x=x,y=y,brick=h.index<0?0:S.bricks[h.index].id};
                if(h.index!=-1)break;
                Reflect(ref dx,ref dy,h);
                x+=h.nx*.01f;y+=h.ny*.01f;
            }
            return n;
        }

        bool Travel(Pip p)
        {
            p.age+=Dt;
            float remaining=Speed*Dt;
            for(int segment=0;segment<6 && remaining>0;segment++)
            {
                var h=Cast(p.x,p.y,p.dx,p.dy,remaining);
                if(h.index==-3){p.x+=p.dx*remaining;p.y+=p.dy*remaining;break;}
                p.x+=p.dx*h.t;p.y+=p.dy*h.t;
                if(h.index==-2)return false;
                remaining-=Math.Max(h.t,.001f);
                Reflect(ref p.dx,ref p.dy,h);
                p.x+=h.nx*.01f;p.y+=h.ny*.01f;
                if(h.index<0)
                {
                    Emit(Pulse.Wall,p.x,p.y);
                    continue;
                }
                var b=S.bricks[h.index];
                p.hits++; S.hitCount++;
                b.hp-=Power;
                Give(2*Math.Min(S.hitCount,20),0);
                Emit(Pulse.Hit,p.x,p.y,b.tier,b.id);
                if(b.hp>0)continue;
                S.bricks.RemoveAt(h.index);
                S.broken++;
                int gain=S.hitCount>=8?2:1;
                Give(12+(b.Sun?25:4*b.tier),gain);
                if(b.Sun)
                {
                    S.extra=Math.Min(6,S.extra+1);
                    Emit(Pulse.Extra,b.X,b.Y,Sun,1);
                }
                else
                {
                    Emit(Pulse.Pop,b.X,b.Y,b.tier,gain);
                    Drop(b.tier,b.X,b.Y);
                }
            }
            // Keep a nearly horizontal tunnel from holding the whole turn hostage.
            if(p.age>2.9f || p.hits>=35)
            {
                Emit(Pulse.Return,p.x,p.y);
                return false;
            }
            return true;
        }
    }
}

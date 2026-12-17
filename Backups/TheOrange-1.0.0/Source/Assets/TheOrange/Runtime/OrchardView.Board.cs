using UnityEngine;
using static UnityEngine.Mathf;
namespace NightOrchard
{
    public sealed partial class OrchardView
    {
        readonly PathNode[] preview=new PathNode[8];
        int firstTarget;
        float motion=>P.calm?0:1;
        void World()
        {
            float sw=Space.ScreenW/Space.Scale,sh=Space.ScreenH/Space.Scale;
            float w=Max(sw+3,sh*.455f);
            Pic("orchard",(sw*.5f-Space.X/Space.Scale),(sh*.5f-Space.Y/Space.Scale),w,w*2.235f);
            float top=Space.Top-8,bottom=Space.Pitch+28;
            Back(350,(top+bottom)*.5f,736,bottom-top+14,42,0x774426,.54f);
            Back(350,(top+bottom)*.5f-6,734,bottom-top+10,41,0xe99543);
            Back(350,(top+bottom)*.5f-8,725,bottom-top+1,38,0xffe59d);
            Back(350,(top+bottom)*.5f-6,706,bottom-top-15,27,0x287262);
            Pic("field",350,(top+bottom)*.5f-5,699,bottom-top-21);
            for(int i=1;i<7;i++)
                for(float y=Space.Top+18;y<Space.Pitch-34;y+=23)
                    Disk(100*i,y,4.2f,0x568f81,.32f);
            for(int i=0;i<18;i++)
            {
                float x=(i*211+22)%678+10;
                float y=Space.Top+216+(i*79%284);
                Pic("flare",x,y,6+i%3*4,0,0xffffe5,.44f+motion*Sin(i+time*1.7f)*.27f);
            }
            for(int j=0;j<2;j++)
            {
                float x=j==0?-7:707;
                for(int i=0;i<5;i++)Disk(x,Space.Top+42+116*i,7,0xb57342,.7f);
            }
            Back(350,Space.Pitch+60,728,93+Space.Jar-Space.Pitch-99,24,0x9d552a);
            Back(350,(Space.Pitch+Space.Jar)*.5f+5,719,Space.Jar-Space.Pitch,23,0xffd378);
            Pic("rim",350,Space.Pitch+2,726,35);
        }

        void Board()
        {
            var d=app.Direction;
            bool aim=S.phase==Phase.Ready && !app.Harvesting && app.Menu==Panel.None;
            bool guiding=aim && (app.Aiming||app.KeyAim||S.turn==1||S.turn==2);
            firstTarget=0;
            int n=guiding?game.Predict(d.x,d.y,preview):0;
            if(n>0)firstTarget=preview[n-1].brick;
            float top=Space.Top;
            float push=Clamp01(app.RowPush/.22f);
            foreach(var b in S.bricks)
            {
                float impact=Clamp01(app.Flashes[b.id&255]/.12f);
                float scale=1+.09f*impact;
                float x=b.X;
                float y=top+b.Y-(b.row==0?0:82)*push*push;
                if(b.row==0)scale*=Clamp01(1-push*push);
                if(b.id==firstTarget)
                {
                    Back(x,y,99,84,19,0xffffeb);
                    Back(x,y,96,80,15,0xffbd22);
                }
                Pic(tiles[b.tier],x,y+3,94*scale,77*scale,0x5b5142,.26f);
                Pic(tiles[b.tier],x,y,94*scale,77*scale);
                if(b.Sun)
                {
                    Pic("pip",x-15,y-4,42*scale);
                    Text("+1",x+20,y-3,26,Ink,35);
                }
                else
                {
                    float bw=b.hp>=10?20:23;
                    RenderFruit(b.tier,x-16,y-4,bw*scale,impact*.11f);
                    float wd=b.hp>=10?41:30;
                    Back(x+22,y+4,wd,37,16,0x542d1d,.23f);
                    Back(x+22,y+1,wd,36,16,0xfff9df);
                    Text(Num(b.hp),x+22,y+1,29,Ink,wd-5);
                }
                if(b.hp<b.max && b.hp>0)
                {
                    Back(x,y+24,63,6,3,Ink,.38f);
                    float fill=61*b.hp/(float)b.max;
                    Back(x-30+fill*.5f,y+24,fill,4,2,0xfffadc);
                }
                if(b.row==Orchard.MaxRow)
                {
                    float pulse=.8f+.2f*Sin(time*9)*motion;
                    Back(x,y+33,73,7,3,0xd94c32,pulse);
                }
                if(impact>0)Back(x,y,86,65,18,White,impact*.56f);
            }
            if(guiding)
            {
                float x=S.aim,y=Orchard.Rail-1;
                for(int i=0;i<n;i++)
                {
                    float ex=preview[i].x,ey=preview[i].y;
                    float dist=Orchard.Root((x-ex)*(x-ex)+(y-ey)*(y-ey));
                    for(float t=9+Repeat(time*39*motion,26);t<dist;t+=26)
                    {
                        float px=Lerp(x,ex,t/dist),py=top+Lerp(y,ey,t/dist);
                        Disk(px,py+1.4f,12,0x0c756e,.85f);
                        Disk(px,py,8,0xfffee0);
                    }
                    Disk(ex,ey+top,19,0x0a7d75);
                    Disk(ex,ey+top,12,0xfffee0);
                    x=ex;y=ey;
                }
            }
            if(S.phase==Phase.Ready && !guiding && app.Menu==Panel.None)
            {
                float wave=Sin(time*3)*motion;
                for(int i=0;i<3;i++)Disk(S.aim,Space.Pitch-57-i*20-wave*3,10-i*2,0x277e72,.72f);
            }

            foreach(var p in S.pips)
            {
                for(int j=3;j>0;j--)
                {
                    float x=p.x-p.dx*7*j,y=p.y-p.dy*7*j;
                    if(y>Orchard.Rail||y<0||x<0||x>700)continue;
                    Disk(x,top+y,20-j*2,0xfff5b8,(4-j)*.20f*motion);
                }
                Pic("pip",p.x,p.y+top,25);
            }
            float aimX=S.aim,aimY=Space.Pitch;
            if(S.nextAim>0 && GameFlying())Pic("ring",S.nextAim,aimY-10,27,27,0x208474);
            bool blink=Repeat(time,4.9f)>4.68f&&!P.calm;
            float bounce=motion*(app.Aiming?2:Sin(time*3)*2);
            Pic(blink?"wink":"captain",aimX,aimY-32+bounce,67,55,White,1,app.Aiming?d.x*.18f:0);
            if(S.phase==Phase.Ready || S.phase==Phase.Firing)
            {
                Plate("mint",aimX,aimY+9,77,34,14);
                Pic("pip",aimX-20,aimY+8,24);
                Text("x"+Num(S.phase==Phase.Ready?game.Balls:S.pending+S.pips.Count),aimX+12,aimY+7,23,White,41);
            }
            if(S.hitCount>=3 && GameFlying())
            {
                Back(350,top+30,138,42,20,0x513328,.89f);
                Text(Num(S.hitCount)+" HIT!",350,top+30,29,0xffe665,128);
            }
            if(S.turn==1 && !app.Aiming && aim && !P.calm && P.runs==1)
            {
                float progress=Repeat(time*.65f,1);
                float py=top+453-SmoothStep(0,92,progress);
                Pic("hand",401,py,62,0,White,Clamp01(Min(progress*6,(1-progress)*7)));
            }
        }
        bool GameFlying()=>game.Busy && S.phase==Phase.Firing;

        void Basket()
        {
            float top=Space.Jar,bottom=Space.Base,h=bottom-top,mid=top+h*.5f;
            float shake=Sin(time*99)*app.Shake*14;
            float risk=Clamp01((115-game.Headroom)/115);
            bool red=IsCritical();
            Back(350,mid,732,h+29,25,0x9a592a);
            Back(350,mid,725,h+20,22,0xf9ab3e);
            Back(350,mid,714,h+18,18,0xfff8c5);
            Back(350,mid,702,h+6,11,0xfff2c5);
            Pic("glass",350,mid+1,697,h);
            for(int i=0;i<7;i++)
            {
                if(i%2==1)Fill(50+100*i,mid,100,h,0xfac36f,.11f);
                for(int j=0;j<4;j++)Disk(50+100*i,top+75+j*(h-115)/4,5,0xf3c789,.4f);
            }
            if((app.Aiming||app.KeyAim) && firstTarget>0)
                foreach(var b in S.bricks)
                {
                    if(b.id!=firstTarget||b.Sun)continue;
                    Fill(b.X,mid,82,h-16,ColorOf[b.tier],.16f);
                    RenderFruit(b.tier,b.X,top+45,27,0,0,.53f);
                    break;
                }
            if(red)
            {
                Fill(350,top+28,699,55,0xff6735,.09f+.07f*risk);
                Text("위험",350,top+26,23,0xc9362a);
            }
            for(int i=0;i<22;i++)
                Back(14+i*32,top,21,6,3,red?0xf13931:0xe97851,.85f);
            foreach(var f in S.fruit)
                Oval(f.x,bottom-2,Min(f.R*1.78f,144),12,0xbd6726,.17f*Clamp01(1-(bottom-f.y-f.R)/160));
            foreach(var f in S.fruit)
            {
                float radius=f.R;
                float pulse=motion*Exp(-8*f.age)*Sin(f.age*33);
                float squash=motion*Sin(f.contact*19)*.072f;
                float x=f.x+shake,y=top+f.y;
                if(f.tier==Orchard.Orange)Pic("halo",x,y,radius*3.2f,0,0xffae15,.75f);
                if(app.Harvesting)
                    Pic("ring",x,y,radius*2.21f,0,0x069f87,.7f+.24f*Sin(time*6+f.id)*motion);
                RenderFruit(f.tier,x,y,radius*(1+.08f*pulse),f.tilt*.67f,squash-.045f*pulse);
                if(f.id==S.lostId&&app.IsEnd)
                {
                    Pic("ring",x,y,2.22f*radius,0,0xf43322);
                    Text("!",x,y-6,39,White,45,1,0xb4322d,3);
                }
            }
            for(int i=0;i<S.falling.Count;i++)
            {
                var f=S.falling[i];
                float t=Clamp01(1-f.left/Min(.48f,f.duration)),y=Space.Top+f.y;
                if(t<.001f)continue;
                float r=Orchard.Radius(f.tier);
                float offset=Lerp(y,top+r+1,t*t);
                Pic("halo",f.x,offset,r*3.2f,0,0xfff6c1,.66f);
                RenderFruit(f.tier,f.x,offset,Lerp(17,r,t),t*.34f);
            }
            for(int i=0;i<2;i++)
            {
                float x=i==0?-4:704;
                Back(x,mid,18,h+14,9,0xffeca5,.88f);
                Back(x-2,mid,5,h-4,3,White,.85f);
                Disk(x,top,22,red?0xf83c2e:0xee7651);
                Disk(x-3,top-2,7,0xfff5d1);
            }
            Pic("rim",350,bottom+13,737,35);
            if(Abs(app.Tilt)>.12f)
                for(int i=0;i<3;i++)
                {
                    float t=Repeat(time*2+i*.31f,1);
                    Pic("hint",350+app.Tilt*(48+128*t),top+55,38,25,0x328a78,1-t,app.Tilt<0?PI:0);
                }
        }
        bool IsCritical()=>game.Headroom<95||app.IsEnd;
    }
}

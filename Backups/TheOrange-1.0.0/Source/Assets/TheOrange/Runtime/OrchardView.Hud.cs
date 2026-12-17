using UnityEngine;
using static UnityEngine.Mathf;

namespace NightOrchard
{
    public sealed partial class OrchardView
    {
        static readonly string[] UpgradeLabels={"공 추가","위력 강화","상자 확장"};
        static readonly string[] Icon={"ballUp","bolt","crate"};
        void Header()
        {
            float y=(Space.Top-140)*.48f;
            Pic("logo",116,y+41,257,52);
            Plate("cream",115,y+97,217,47,21);
            Text(Num(S.turn)+"턴",65,y+95,24,Ink,91);
            Fill(116,y+94,2,21,0xce9353);
            RenderFruit(7,141,y+95,15);
            Text("x "+Num(S.oranges),181,y+95,21,Ink,49);

            Plate("milk",352,y+64,193,109,38);
            Text(Num(S.score),352,y+47,44,0x713217,168,1,White,3);
            Pic("crown",300,y+88,32);
            Text(Num(P.best),372,y+88,24,Brown,110);
            Plate("score",534,y+43,146,58,28);
            Pic("seed",476,y+41,50);
            Text(Num(P.seeds),548,y+40,30,0xfff5b6,96);
            Plate("milk",534,y+98,140,43,16);
            Pic("bolt",489,y+98,28);
            Text("위력 "+Num(game.Power),548,y+98,24,Ink,89,1,Cream,2);
            Pic("pauseMark",662,57,85);
        }
        void Counter()
        {
            float y=(Space.Pitch+Space.Jar)*.5f+11;
            string hint;
            int c=Ink;
            if(app.IsEnd){hint=S.reason==Ending.Recoil?"합체 반동으로 선을 넘었어요":"과일이 선을 넘었어요";c=0xb31e23;}
            else if(app.Harvesting){hint="빼낼 과일이나 돌씨를 눌러요";c=0x02736b;}
            else if(app.NoteTime>0)hint=app.Note;
            else if(game.Busy)
            {
                hint=S.combo>1&&S.chainLeft>.1f?Num(S.combo)+"연쇄!":app.Fast?"빨리 감기":"상자를 좌우로 밀어 보세요";
                if(S.combo>1&&S.chainLeft>.1f)c=0xbb381d;
            }
            else if(app.KeyAim)hint="스페이스를 누르면 발사!";
            else if(app.Aiming)hint="손을 놓으면 발사!";
            else if(S.turn==1)hint="위로 밀어서 쏘세요";
            else if(IsCritical()){hint=game.CanPress?"선을 넘기 전에 수확하세요":"빨간 선을 넘으면 끝나요";c=0xb42721;}
            else if(S.bonusShots>0)hint="이번 발사에 공 "+Num(S.bonusShots)+"개 추가!";
            else if(S.turn==2&&P.volley==0&&P.seeds>=game.Price(Upgrade.Volley))hint="아래에서 공을 늘려 보세요";
            else if(game.CanPress)hint="수확으로 자리를 비워요";
            else if(HasLastRow())hint="끝줄 벽돌은 돌씨로 변해요";
            else hint="같은 과일을 붙여 보세요";
            Text(hint,232,y,29,c,450,1,0xffeca0);
            bool on=game.CanPress;
            Plate(on?"teal":game.Busy?"gold":"cream",589,y,219,67,27);
            if(game.Busy)
            {
                Text(app.Fast?"가속 중":">>  빠르게",589,y-1,25,Brown,185);
            }
            else
            {
                Pic("juice",515,y-1,47);
                Text(app.Harvesting?"취소":on?"수확 +2":"수확 "+S.energy+"/6",615,y-12,23,on?White:Ink,121);
                for(int i=0;i<Orchard.Charge;i++)
                    Disk(567+i*19,y+12,13,i<S.energy?(on?0xffee71:0xffae20):0xd6ba90);
            }
        }
        bool HasLastRow()
        {
            foreach(var b in S.bricks)if(!b.Sun&&b.row>=Orchard.MaxRow)return true;
            return false;
        }
        void Tray()
        {
            float line=Space.Chain;
            Plate("cream",350,line,710,72,31);
            Text("진화",48,line-2,25,Brown,57);
            for(int i=0;i<8;i++)
            {
                float x=108+79*i;
                if(i==7)Pic("halo",x,line,71,0,0xffd149,.8f);
                RenderFruit(i,x,line-1,i==7?24:19+i*.28f);
                if(i<7)Text(">",x+40,line,21,0xbd8147,20);
            }
            for(int i=0;i<3;i++)
            {
                var u=(Upgrade)i;
                int price=game.Price(u);
                bool max=price==0,able=!max&&price<=P.seeds;
                float t=app.Taps[i],pulse=Sin(t*19)*motion;
                float x=Space.Card(i).center.x,y=Space.Shop+(app.DownCard==i?6:0)-t*pulse*13;
                bool focus=!game.Busy && able && S.turn==2 && P.volley==0 && i==0;
                if(focus) Back(x,y,230,158,42,White,.88f);
                Plate("cream",x,y,224,148,39);
                Pic(Icon[i],x-60,y-32,i==1?49:66,0,White,1,.07f*pulse);
                Text(UpgradeLabels[i],x+35,y-49,26,Ink,119);
                int lv=game.Level(u);
                string benefit=i==0?Num(3+P.volley)+" > "+Num(4+P.volley):
                    i==1?Num(game.Power)+" > "+Num(game.Power+1):"깊이 +1";
                Text(max?"최고 단계":benefit,x+34,y-18,22,0xa16036,117);
                Plate(able?"teal":"dim",x,y+33,190,54,23);
                if(!max)Pic("seed",x-48,y+31,35);
                Text(max?"MAX":Num(price),x+(max?0:13),y+30,28,able?White:0x74573b,103,1,able?0x107063:-1);
                if(able && !game.Busy && !P.calm)
                    Pic("flare",x+77,y+20,14+Sin(5*time+i)*5,0,0xfffdc0);
                if(lv>0)
                {
                    Disk(x-85,y-56,33,0x69321a);
                    Text(Num(lv),x-85,y-56,19,White,24);
                }
            }
        }
        void Effects()
        {
            for(int i=0;i<app.Dust.Length;i++)
            {
                var fx=app.Dust[i]; if(fx.life<=0)continue;
                float t=fx.age/fx.life,x=fx.x,y=(fx.basket?Space.Jar:Space.Top)+fx.y;
                float a=Clamp01((1-t)*3);
                if(fx.particle)
                {
                    int c=i%3==0?0xfffdc8:i%3==1?0xffae22:fx.tier>=0&&fx.tier<9?ColorOf[fx.tier]:White;
                    Pic(i%3==0?"flare":"fleck",x,y,fx.size*(2-t),0,c,a,fx.spin*fx.age);
                    continue;
                }
                if(fx.owner==Pulse.Merge||fx.owner==Pulse.Orange||fx.owner==Pulse.Harvest||fx.owner==Pulse.Press)
                {
                    float r=fx.tier>=0&&fx.tier<=7?Orchard.Radius(fx.tier):39;
                    if(!P.calm)Pic("ring",x,y,r*(1.6f+t*2.7f),0,0xffbf2b,Max(0,1-t*2));
                    string msg=fx.owner switch {
                        Pulse.Orange=>"오렌지!",Pulse.Harvest=>"대수확!",Pulse.Press=>"공 +2",
                        _=>fx.value>1?Num(fx.value)+"연쇄!":"합체!"};
                    int size=fx.owner==Pulse.Orange?46:31;
                    Text(msg,Clamp(x,78,622),Max(Space.Jar+25,y-r-20-t*54*motion),size,0x96330e,168,a,0xfff3b2,3);
                }
                else
                {
                    y-=t*55*motion;
                    Back(x,y,71,32,16,0x5b3825,a*.89f);
                    Pic(fx.owner==Pulse.Extra?"pip":"seed",x-18,y,28,0,White,a);
                    Text("+"+Num(fx.value),x+13,y,23,0xfffacb,36,a);
                }
            }
        }
        void Action(int index,string label,string style="cream")
        {
            var r=Space.Choice(index);
            Plate(style,r.center.x,r.center.y,r.width,r.height,32);
            Text(label,r.center.x,r.center.y-3,32,style=="teal"?White:Ink,r.width-39,1,style=="teal"?0x177564:-1);
        }
        void Overlay()
        {
            Curtain(0x341d28,.66f);
            float x=350,y=Space.Pitch;
            Plate("drawer",x,y+22,604,743,73);
            Pic("logo",x,y-288,305);
            if(app.Menu!=Panel.Result)Pic("buttonX",599,y-293,62);
            if(app.Menu==Panel.Result)
            {
                Pic("halo",x,y-174,217,0,0xffce36,.55f);
                RenderFruit(Max(0,S.bestTier),x,y-177,64);
                Text(S.reason==Ending.Recoil?"반동으로 선을 넘었어요":"상자가 가득 찼어요",x,y-81,37,0xb23f1d,520);
                Text(Num(S.score)+"점   /   "+Num(S.turn)+"턴",x,y-25,41,Ink,508);
                Text("합체 "+Num(S.merges)+"회     최고 "+Num(S.bestCombo)+"연쇄     오렌지 "+Num(S.oranges)+"개",x,y+37,25,Brown,503);
                Action(1,"한 판 더","teal");
                Action(2,"같은 배치로 다시","gold");
                Text("씨앗과 강화는 다음 판에도 남아요",x,y+320,24,Brown,478);
            }
            else if(app.Menu==Panel.Pause)
            {
                Pic("captain",350,y-185,143);
                Text("잠깐 쉬어 가요",350,y-90,41,Ink);
                Text("오렌지 "+Num(P.oranges)+"개    누적 합체 "+Num(P.lifetimeMerges)+"회",350,y-32,25,Brown);
                Action(0,"계속하기","teal");Action(1,"게임 방법","gold");
                Action(2,P.quiet?"소리   꺼짐":"소리   켜짐");
                Action(3,P.calm?"움직임   최소":"움직임   기본");
            }
            else
            {
                Text("오렌지를 만드는 법",350,y-215,36,Ink);
                for(int i=0;i<8;i++)RenderFruit(i,115+67*i,y-145,22);
                string[] lines=HelpLines;
                for(int i=0;i<lines.Length;i++)
                {
                    float ty=y-74+i*55;
                    Text(lines[i],350,ty,26,i%2==0?0x136957:Ink,527);
                }
                Text("화면을 누르면 돌아갑니다",350,y+328,22,Brown);
            }
        }
        static readonly string[] HelpLines={
            "위로 밀거나 벽돌을 눌러 공을 쏘세요.",
            "깨진 벽돌의 과일이 그 열로 떨어져요.",
            "공이 날아갈 때 좌우로 쓸어 과일을 움직여요.",
            "같은 과일 둘이 닿으면 다음 과일로 합쳐져요.",
            "끝줄을 넘긴 벽돌은 돌씨가 돼요. 옆에서 합쳐 깨세요.",
            "합체 6번이면 하나를 수확하고 다음 샷에 공이 늘어요.",
            "반동으로라도 점선을 넘으면 즉시 끝나요."
        };
    }
}

using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch=UnityEngine.InputSystem.EnhancedTouch.Touch;
using static UnityEngine.Mathf;

namespace NightOrchard
{
    public enum Panel { None, Pause, Help, Result }

    public sealed class OrangeGame : MonoBehaviour
    {
        public OrchardView view;
        public Camera lens;
        public ChordBox soundBox;
        public Orchard Game{get;private set;}
        public Grove S=>Game.S;
        public Panel Menu{get;private set;}
        public float TimeNow,RowPush,EndTime,ShotTime,Tilt,LastPop,Shake,NoteTime;
        public Vector2 Direction=Vector2.up;
        public bool Aiming,Harvesting,Fast;
        public bool KeyAim{get;private set;}
        public int DownCard=-1;
        public string Note;
        public readonly Bloom[] Dust=new Bloom[220];
        public readonly float[] Flashes=new float[256];
        public readonly float[] Taps=new float[3];

        public struct Bloom
        {
            public Pulse owner;
            public int tier,value;
            public bool basket,particle;
            public float x,y,vx,vy,age,life,size,spin;
        }
        GroveFile storage;
        int nextFx,serial;
        float debt;
        Vector2 start,at;
        int pointer=-1;
        bool canShoot,steer;
        Panel startMenu;
        InputAction mouse,keys;
        static readonly string[] names={"공 추가","위력","상자 확장"};
        bool isolated;
        public bool Isolated=>isolated;
        public bool IsEnd=>S.phase==Phase.Over;
        const int MouseId=5000;

        void Awake()
        {
            Application.targetFrameRate=60;
            QualitySettings.vSyncCount=0;
            #if UNITY_EDITOR
            isolated=Application.isBatchMode||PlayerPrefs.GetInt("OrangeTests",0)==1;
            #endif
            if(!isolated)
            {
                #if UNITY_WEBGL && !UNITY_EDITOR
                storage=new GroveFile("GGHF.TheOrange.v1",true);
                #else
                storage=new GroveFile(Path.Combine(Application.persistentDataPath,"Orange-v1","basket.json"));
                #endif
            }
            var data=storage?.Read();
            SetGame(data==null?new Orchard():new Orchard(data));
            if(storage?.Status!=null)Notify(storage.Status,3);
            if(!isolated && data==null)Save();
        }
        void SetGame(Orchard g)
        {
            if(Game!=null)Game.Feedback=null;
            Game=g;
            g.Feedback=React;
            Menu=IsEnd?Panel.Result:Panel.None;
            soundBox.Mute=S.profile.quiet;
            TimeNow=ShotTime=LastPop=EndTime=RowPush=debt=Shake=NoteTime=0;
            Harvesting=Fast=KeyAim=false;
            Array.Clear(Dust,0,Dust.Length);
            Array.Clear(Flashes,0,Flashes.Length);
            Direction=new Vector2(0,-1);
            Cancel();view.Layout();view.SetVerticesDirty();
        }
        #if UNITY_EDITOR
        public void Isolate(Orchard g)
        {isolated=true;storage=null;SetGame(g);}
        #endif
        void OnEnable()
        {
            EnhancedTouchSupport.Enable();
            Touch.onFingerDown+=Down; Touch.onFingerMove+=Move;Touch.onFingerUp+=Up;
            mouse=new InputAction(name:"Point",type:InputActionType.Button,binding:"<Mouse>/leftButton");
            mouse.performed+=MouseDown;mouse.canceled+=MouseUp;mouse.Enable();
            keys=new InputAction(name:"Hotkeys",type:InputActionType.PassThrough);
            foreach(string key in new[]{"escape","1","2","3","space","enter","h","r"})
                keys.AddBinding("<Keyboard>/"+key);
            keys.performed+=Hotkey;keys.Enable();
        }
        void OnDisable()
        {
            Cancel();
            if(Game!=null)Save();
            Touch.onFingerDown-=Down; Touch.onFingerMove-=Move;Touch.onFingerUp-=Up;
            EnhancedTouchSupport.Disable();
            if(mouse!=null){mouse.performed-=MouseDown;mouse.canceled-=MouseUp;mouse.Dispose();mouse=null;}
            if(keys!=null){keys.performed-=Hotkey;keys.Dispose();keys=null;}
        }
        void OnApplicationPause(bool paused){if(paused){Cancel();Save();}}
        void OnApplicationFocus(bool focus){if(!focus){Cancel();Save();}}
        void OnApplicationQuit(){Save();}
        void Save()
        {
            if(Game!=null&&!isolated&&storage!=null&&!storage.Locked&&!storage.Write(S))
                Notify(storage.Status??"저장할 수 없어요");
        }
        void Down(Finger f)=>PointerDown(f.index,f.currentTouch.screenPosition);
        void Move(Finger f)=>PointerMove(f.index,f.currentTouch.screenPosition);
        void Up(Finger f)=>PointerUp(f.index,f.currentTouch.screenPosition);
        void MouseDown(InputAction.CallbackContext ctx)
        {
            if(ctx.control.device is Mouse m && Touch.activeTouches.Count==0)PointerDown(MouseId,m.position.ReadValue());
        }
        void MouseUp(InputAction.CallbackContext ctx)
        {
            if(ctx.control.device is Mouse m)PointerUp(MouseId,m.position.ReadValue());
        }
        void Hotkey(InputAction.CallbackContext ctx)
        {
            if(Game==null||ctx.ReadValue<float>()<.5f||ctx.control is not UnityEngine.InputSystem.Controls.KeyControl k)return;
            if(k.keyCode==Key.Escape)
            {
                if(Harvesting){Harvesting=false;Cancel();}
                else if(!IsEnd)Open(Menu==Panel.None?Panel.Pause:Menu==Panel.Help?Panel.Pause:Panel.None);
                return;
            }
            if(Menu==Panel.Result && (k.keyCode==Key.Enter||k.keyCode==Key.R)){Again(false);return;}
            if(Menu!=Panel.None||pointer!=-1||IsEnd)return;
            switch(k.keyCode)
            {
                case Key.Digit1: Buy(0);break;
                case Key.Digit2: Buy(1);break;
                case Key.Digit3: Buy(2);break;
                case Key.H: Harvest();break;
                case Key.Space:
                case Key.Enter:
                    if(Game.Busy)Fast=true;
                    else Fire(Direction);
                    break;
            }
        }
        void Cancel(){pointer=-1;canShoot=steer=Aiming=false;DownCard=-1;Tilt=0;}
        void Open(Panel p)
        {
            Cancel();Harvesting=false;Menu=p;NoteTime=0;
            soundBox.Play(Pulse.Ready,0);
            if(p!=Panel.None)Save();
        }
        public void Notify(string note,float duration=1.5f){Note=note;NoteTime=duration;}
        void Again(bool same)
        {
            if(!IsEnd)return;
            Game.Restart(same);
            SetGame(Game);
            Save();soundBox.Play(Pulse.Buy,1);
        }

        public void PointerDown(int id,Vector2 screen)
        {
            if(pointer!=-1||Game==null)return;
            view.Layout();
            var b=view.Space;
            if(b.Scale<=0)return;
            at=start=b.FromScreen(screen);startMenu=Menu;KeyAim=false;
            if(start.x< -22||start.x>722||start.y< -10||start.y>b.Shop+83)return;
            pointer=id;
            if(Menu!=Panel.None||IsEnd)return;
            if(b.Pause.Contains(start)||b.Juice.Contains(start))return;
            for(int i=0;i<3;i++) if(b.Card(i).Contains(start)){DownCard=i;return;}
            if(Harvesting)return;
            if(start.y>=b.Top-22 && start.y<=b.Base+14)
            {
                steer=Game.Busy;
                canShoot=!steer && S.phase==Phase.Ready;
                if(canShoot && start.y<b.Pitch-33)
                {
                    Direction=SafeAim(new Vector2(at.x-S.aim,at.y-b.Pitch));
                    Aiming=true;
                }
            }
        }
        static Vector2 SafeAim(Vector2 q)
        {
            if(q.y>0)q=-q;
            float x=q.x,y=q.y;
            if(!Orchard.Direction(ref x,ref y))return new Vector2(0,-1);
            return new Vector2(x,y);
        }
        public void PointerMove(int id,Vector2 screen)
        {
            if(pointer!=id)return;
            at=view.Space.FromScreen(screen);
            if(Menu!=Panel.None||IsEnd)return;
            var d=at-start;
            if(steer && Game.Busy)Tilt=Clamp(d.x/112,-1,1);
            if(!canShoot||d.sqrMagnitude<225)return;
            Direction=SafeAim(d);
            Aiming=true;
        }
        public void PointerUp(int id,Vector2 screen)
        {
            if(pointer!=id)return;
            PointerMove(id,screen);
            var b=view.Space;
            bool tapped=(at-start).sqrMagnitude<1521;
            bool shot=canShoot&&Aiming;
            int card=DownCard;
            Cancel();
            if(Menu!=startMenu)return;
            if(Menu!=Panel.None)
            {
                if(!tapped)return;
                if(Menu!=Panel.Result && b.Dismiss.Contains(start)) { Open(Menu==Panel.Help?Panel.Pause:Panel.None);return; }
                if(Menu==Panel.Help){Open(Panel.Pause);return;}
                for(int i=0;i<4;i++)if(b.Choice(i).Contains(start)&&b.Choice(i).Contains(at))
                {
                    if(Menu==Panel.Result)
                    {
                        if(i==1)Again(false);
                        if(i==2)Again(true);
                        return;
                    }
                    if(i==0)Open(Panel.None);
                    if(i==1)Open(Panel.Help);
                    if(i==2){S.profile.quiet=!S.profile.quiet;soundBox.Mute=S.profile.quiet;soundBox.Play(Pulse.Extra,0);Save();}
                    if(i==3){S.profile.calm=!S.profile.calm;Save();}
                    return;
                }
                return;
            }
            if(IsEnd)return;
            if(shot){Fire(Direction);return;}
            if(!tapped)return;
            if(b.Pause.Contains(start)){Open(Panel.Pause);return;}
            if(b.Juice.Contains(start)){Harvest();return;}
            if(card>=0 && b.Card(card).Contains(at)){Buy(card);return;}
            if(Harvesting)
            {
                var f=Game.FruitAt(at.x,at.y-b.Jar);
                if(f!=null && Game.Press(f.id)){Harvesting=false;Save();}
                else {Harvesting=false;Notify("수확을 취소했어요");}
            }
            else if(Game.Busy){Fast=true;}
            else if(at.y>b.Base && at.y<b.Shop-78) Open(Panel.Help);
            else Notify("위로 밀고 놓으면 발사해요");
        }

        void Fire(Vector2 q)
        {
            if(Menu!=Panel.None||!Game.Shoot(q.x,q.y))return;
            Harvesting=false;ShotTime=0;Fast=KeyAim=false;NoteTime=0;Save();
        }
        void Harvest()
        {
            if(Game.Busy){Fast=true;return;}
            if(!Game.CanPress){Notify("과일을 "+(Orchard.Charge-S.energy)+"번 더 합치면 수확할 수 있어요");return;}
            Harvesting=!Harvesting;NoteTime=0;
        }
        void Buy(int i)
        {
            if(Harvesting){Harvesting=false;return;}
            Upgrade type=(Upgrade)i;
            if(Game.Busy){Notify("공이 돌아오면 강화할 수 있어요");return;}
            if(!Game.Buy(type))
            {
                int price=Game.Price(type);
                Notify(price==0?"마지막 단계예요":"씨앗 "+Num(price-S.profile.seeds)+"개가 더 필요해요");return;
            }
            Taps[i]=.38f;
            Notify(names[i]+" 성공! 다음 판에도 유지돼요",1.45f);
            Save();view.Layout();
        }
        static string Num(int n)=>OrchardView.Num(n);

        public void Advance(float dt)
        {
            if(Game==null)return;
            if(Menu==Panel.None)
            {
                TimeNow+=dt;
                if(Game.Busy)
                {
                    ShotTime+=dt;
                    float tempo=Fast?3.5f:(S.clock>2.0f?1.65f:1);
                    debt+=Min(.12f,dt)*tempo;
                    bool before=S.droppedRow;
                    while(debt>=Orchard.Dt && Game.Busy)
                    {
                        Game.Step(Tilt);
                        debt-=Orchard.Dt;
                    }
                    if(!before && S.droppedRow)RowPush=Pace(.22f);
                    if(!Game.Busy)
                    {
                        debt=0;Fast=false;
                        if(pointer!=-1&&!view.Space.Pause.Contains(start))Cancel();
                        Save();
                    }
                }
                if(IsEnd && (EndTime+=dt)>.92f)Open(Panel.Result);
                TickFX(dt);
            }
            view.SetVerticesDirty();
        }
        float Pace(float t)=>S.profile.calm?0:t;
        void Update()
        {
            if(Game==null)return;
            if(pointer==MouseId&&Mouse.current!=null)PointerMove(pointer,Mouse.current.position.ReadValue());
            if(Menu==Panel.None && Keyboard.current!=null && pointer==-1)
            {
                var k=Keyboard.current;
                float axis=(k.rightArrowKey.isPressed?1:0)-(k.leftArrowKey.isPressed?1:0);
                if(Game.Busy)Tilt=axis;
                else if(axis!=0 && !Harvesting && !IsEnd)
                {
                    KeyAim=true;
                    float a=Clamp(Atan2(Direction.x,-Direction.y)+axis*Time.unscaledDeltaTime*1.85f,-1.33f,1.33f);
                    Direction=new Vector2(Sin(a),-Cos(a));
                }
            }
            Advance(Min(Time.unscaledDeltaTime,.12f));
        }

        void React(Signal e)
        {
            bool box=e.Kind==Pulse.Merge||e.Kind==Pulse.Orange||e.Kind==Pulse.Land||
                       e.Kind==Pulse.Clear||e.Kind==Pulse.Press||e.Kind==Pulse.Harvest||e.Kind==Pulse.End;
            bool major=e.Kind==Pulse.Orange||e.Kind==Pulse.Harvest;
            if(e.Kind==Pulse.Hit)Flashes[e.Count&255]=.12f;
            if(e.Kind==Pulse.Pop)LastPop=.27f;
            if(e.Kind==Pulse.Merge||major)Shake=Pace(major?.32f:.12f);
            if(e.Kind==Pulse.End){Shake=Pace(.35f);EndTime=0;Cancel();}
            if(e.Kind==Pulse.Orange)Notify("오렌지 완성! 두 개를 모아 대수확에 도전해요",3.2f);
            if(e.Kind==Pulse.Harvest)Notify("대수확! 오렌지 두 개가 햇살이 됐어요",2.3f);
            if(e.Kind==Pulse.Press)Notify("수확 성공! 다음 발사에 공 두 개 추가",1.7f);
            if(e.Kind==Pulse.Ready && Game.CanPress && !S.profile.seenHelp && NoteTime<=0)
            {
                S.profile.seenHelp=true;
                Notify("수확을 누른 뒤 과일이나 돌씨를 골라 보세요",2.4f);
            }
            soundBox.Play(e.Kind,e.Kind==Pulse.Hit?S.hitCount:e.Tier);
            int count=e.Kind switch{
                Pulse.Fire=>6,Pulse.Wall=>2,Pulse.Hit=>3,Pulse.Pop=>10,
                Pulse.Press=>12,Pulse.Extra=>12,Pulse.Merge=>14,Pulse.Orange=>44,
                Pulse.Harvest=>38,Pulse.Clear=>8,Pulse.End=>12,_=>0};
            if(e.Kind==Pulse.Land && e.Count>0)count=2;
            if(S.profile.calm)count=0;
            bool text=e.Kind==Pulse.Merge||major||e.Kind==Pulse.Extra||e.Kind==Pulse.Pop||e.Kind==Pulse.Clear||e.Kind==Pulse.Press;
            if(text)
            {
                // One readable label per burst, including a merge chain in a narrow stack.
                for(int i=0;i<Dust.Length;i++)
                {
                    ref var prev=ref Dust[i];
                    if(prev.life<=0||prev.particle||prev.basket!=box)continue;
                    if(Abs(prev.x-e.X)>119 || Abs(prev.y-e.Y)>97)continue;
                    if(prev.owner==Pulse.Orange && !major){text=false;break;}
                    prev.life=0;
                }
            }
            if(text)Dust[nextFx++%Dust.Length]=new Bloom{owner=e.Kind,tier=e.Tier,value=e.Count,x=e.X,y=e.Y,basket=box,life=major?1.12f:.65f};
            for(int i=0;i<count;i++)
            {
                float a=(serial++*2.39996f)%6.283185f,mag=(i%7)*27+102;
                Dust[nextFx++%Dust.Length]=new Bloom{owner=e.Kind,x=e.X,y=e.Y,vx=Sin(a)*mag,vy=Cos(a)*mag-(major?230:68),
                    spin=Cos(a)*11,basket=box,particle=true,tier=e.Tier,life=major?.95f:.25f+i%5*.045f,size=(i%4+1)*3.2f};
            }
        }
        void TickFX(float dt)
        {
            Shake=Max(0,Shake-dt);RowPush=Max(0,RowPush-dt);
            LastPop=Max(0,LastPop-dt);NoteTime=Max(0,NoteTime-dt);
            for(int i=0;i<Flashes.Length;i++)if(Flashes[i]>0)Flashes[i]-=dt;
            for(int i=0;i<3;i++)Taps[i]=Max(0,Taps[i]-dt);
            for(int i=0;i<Dust.Length;i++)
            {
                ref var q=ref Dust[i];if(q.life<=0)continue;
                if((q.age+=dt)>=q.life)q.life=0;
                if(q.particle){q.vy+=650*dt;q.x+=q.vx*dt;q.y+=q.vy*dt;}
            }
        }
    }
}

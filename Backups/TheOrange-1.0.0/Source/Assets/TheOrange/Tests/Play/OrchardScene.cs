#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NightOrchard.Tests
{
    public partial class OrchardScene
    {
        OrangeGame app;
        BoardSpace B=>app.view.Space;
        Grove S=>app.S;
        Orchard Game=>app.Game;
        [UnitySetUp] public IEnumerator Before()
        {
            PlayerPrefs.SetInt("OrangeTests",1);
            yield return SceneManager.LoadSceneAsync("Orchard");
            app=Object.FindFirstObjectByType<OrangeGame>();
            Assert.IsNotNull(app);
            Assert.IsTrue(app.Isolated);
            app.enabled=false;
            app.Isolate(new Orchard());
            Canvas.ForceUpdateCanvases();
            app.view.Layout();
            Assert.Greater(B.Scale,0);
        }
        [UnityTearDown] public IEnumerator After()
        {
            PlayerPrefs.DeleteKey("OrangeTests");
            if(app)app.view.TestArea=default;
            yield return null;
        }
        Vector2 Point(float x,float y)=>B.ScreenPoint(x,y);
        void Tap(Vector2 pos)
        {
            var s=Point(pos.x,pos.y);
            app.PointerDown(7,s);
            app.PointerUp(7,s);
        }
        void Swipe(float dx,float dy,float x=350,float y=-1)
        {
            if(y<0)y=B.Pitch-8;
            app.PointerDown(4,Point(x,y));
            app.PointerMove(4,Point(x+dx,y+dy));
            app.PointerUp(4,Point(x+dx,y+dy));
        }
        void Tick(int count=1){for(int i=0;i<count;i++)app.Advance(Orchard.Dt);}
        void Settle()
        {
            for(int i=0;i<1500 && Game.Busy;i++)Tick();
            Assert.IsFalse(Game.Busy);
        }
        void Pair(int tier,float y)
        {
            var game=new Orchard();
            var s=game.S;
            s.fruit.Clear();
            float gap=Orchard.Radius(tier)-1;
            s.fruit.Add(new Fruit{id=s.nextId++,tier=tier,x=350-gap,y=y});
            s.fruit.Add(new Fruit{id=s.nextId++,tier=tier,x=350+gap,y=y});
            s.phase=Phase.Settling;
            app.Isolate(game);
        }
    }
}
#endif

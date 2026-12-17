#if UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace NightOrchard.Tests
{
    public partial class OrchardScene
    {
        [UnityTest] public IEnumerator PortraitAndTablet()
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)Assert.Ignore("Requires GPU");
            string dir=Path.GetFullPath(Application.dataPath+"/../Artifacts/Frames");
            Directory.CreateDirectory(dir);
            var cam=app.lens;
            foreach(var size in new[]{new Vector2Int(1080,2400),new Vector2Int(1080,1920),new Vector2Int(1170,2532),new Vector2Int(1536,2048)})
            {
                int w=size.x,h=size.y;
                var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);
                rt.Create();
                cam.targetTexture=rt;
                app.view.TestArea=w==1170?new Rect(0,102,w,h-255):new Rect(0,0,w,h);
                Canvas.ForceUpdateCanvases();
                yield return null;yield return null;
                try
                {
                    foreach(string frame in new[]{"Opening","Guide","Burst","Merge","Upgrade","Pick","Fruit","Orange","Miss","Result","Pause","Help"})
                    {
                        if(w!=1080 && frame!="Opening" && frame!="Fruit" && frame!="Result")continue;
                        app.Isolate(new Orchard());
                        Tick(48);
                        switch(frame)
                        {
                            case "Guide":
                                app.PointerDown(4,Point(350,B.Pitch-20));
                                app.PointerMove(4,Point(615,B.Pitch-162));break;
                            case "Burst":Swipe(-230,-132);Tick(48);break;
                            case "Merge":Swipe(0,-160);Tick(94);break;
                            case "Upgrade":Swipe(0,-180);Settle();Tick(34);break;
                            case "Pick":Swipe(0,-170);Settle();S.energy=Orchard.Charge;Tap(B.Juice.center);break;
                            case "Fruit":
                                S.profile.seeds=150000;
                                for(int i=0;i<5;i++)Game.Buy(Upgrade.Depth);
                                for(int i=0;i<9 && S.phase==Phase.Ready;i++)
                                {Swipe(i%2==0?110:-149,-150);Settle();Game.Buy(Upgrade.Volley);Game.Buy(Upgrade.Power);}
                                Tick(35);break;
                            case "Orange":Pair(6,294);Tick(22);break;
                            case "Miss":Pair(5,81);Tick(25);break;
                            case "Result":Pair(5,81);Tick(140);break;
                            case "Pause":Tap(B.Pause.center);break;
                            case "Help":Tap(B.Pause.center);Tap(B.Choice(1).center);break;
                        }
                        app.view.SetVerticesDirty();
                        Canvas.ForceUpdateCanvases();
                        yield return null;yield return null;
                        var previous=RenderTexture.active;
                        RenderTexture.active=rt;
                        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
                        tex.ReadPixels(new Rect(0,0,w,h),0,0);
                        tex.Apply();
                        RenderTexture.active=previous;
                        File.WriteAllBytes(Path.Combine(dir,$"{frame}-{w}x{h}.png"),tex.EncodeToPNG());
                        Assert.That(tex.GetPixel(10,30),Is.Not.EqualTo(tex.GetPixel(w/2,h/2)),"flat render");
                        Object.Destroy(tex);
                        Assert.That(B.ScreenW,Is.EqualTo(w).Within(1));
                        Assert.That(B.ScreenH,Is.EqualTo(h).Within(1));
                        Assert.GreaterOrEqual(B.ScreenPoint(350,B.Shop+77).y,B.Inside.yMin-.2f);
                        Assert.LessOrEqual(B.ScreenPoint(0,0).y,B.Inside.yMax+.2f);
                        if(frame=="Result")Assert.AreEqual(Panel.Result,app.Menu);
                        if(frame=="Help")Assert.AreEqual(Panel.Help,app.Menu);
                        if(frame=="Orange")Assert.AreEqual(1,S.oranges);
                    }
                }
                finally
                {
                    cam.targetTexture=null;
                    rt.Release();
                    Object.Destroy(rt);
                }
            }
        }
    }
}
#endif

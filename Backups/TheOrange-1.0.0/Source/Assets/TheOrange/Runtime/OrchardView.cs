using System;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace NightOrchard
{
    public readonly struct BoardSpace
    {
        public readonly float Scale,X,Y,Top,Pitch,Jar,Base,Chain,Shop,Height,ScreenW,ScreenH;
        public readonly Rect Inside;
        public BoardSpace(float w,float h,Rect safe,float bottom)
        {
            ScreenW=w;ScreenH=h;
            if(safe.width<=0||safe.height<=0)safe=new Rect(0,0,w,h);
            Inside=safe;
            Height=1069+bottom;
            Scale=Min(safe.width/758f,safe.height/Height);
            float excess=Min(165,safe.height/Scale-Height);
            X=safe.center.x-350*Scale;
            Y=h-safe.center.y-(Height+excess)*.5f*Scale;
            Top=148+excess*.21f;
            Pitch=Top+Orchard.Rail;
            Jar=Pitch+99+excess*.06f;
            Base=Jar+bottom;
            Chain=Base+65+excess*.18f;
            Shop=Chain+111+excess*.25f;
        }
        public Vector2 FromScreen(Vector2 q)=>new((q.x-X)/Scale,(ScreenH-q.y-Y)/Scale);
        public Vector2 ScreenPoint(float x,float y)=>new(X+x*Scale,ScreenH-Y-y*Scale);
        public Rect Card(int i)=>new(2+234*i,Shop-77,228,153);
        public Rect Pause=>new(616,-4,100,106);
        public Rect Juice=>new(475,Pitch+24,228,Jar-Pitch-24);
        public Rect Choice(int i)=>new(108,Pitch+6+92*i,484,81);
        public Rect Dismiss=>new(553,Pitch-332,90,90);
    }

    public sealed partial class OrchardView : MaskableGraphic
    {
        [Serializable] sealed class Piece {public string name; public int x,y,w,h,code; public float advance;}
        [Serializable] sealed class Sheet {public int width,height; public Piece[] items;}
        public Texture2D atlas;
        public TextAsset catalog;
        public OrangeGame app;
        public override Texture mainTexture=>atlas?atlas:Texture2D.whiteTexture;
        public BoardSpace Space {get;private set;}
        public Rect TestArea;
        const int White=0xffffff,Ink=0x542d24,Cream=0xfff8db,Brown=0x713c23,Pale=0xfff1c6;
        static readonly string[] fruits={"fruit0","fruit1","fruit2","fruit3","fruit4","fruit5","fruit6","fruit7"};
        static readonly string[] tiles={"tile0","tile1","tile2","tile3","tile4","tile5","tile6","tile7","tile8"};
        static readonly int[] ColorOf={0xf54474,0xf75c44,0x7abd2a,0xb573dd,0xff9288,0xffc11d,0xf9472a,0xff8911,0x16b599};
        readonly Dictionary<string,Piece> sprites=new();
        readonly Dictionary<int,Piece> glyphs=new();
        static readonly string[] numbers=Array.ConvertAll(new int[1100],v=>"");
        Orchard game=>app.Game;
        Grove S=>game.S;
        OrchardProfile P=>game.P;
        float time=>app.TimeNow;
        VertexHelper mesh;
        float sx,sy,iw,ih;
        static OrchardView(){for(int i=0;i<numbers.Length;i++) numbers[i]=i.ToString();}
        public static string Num(int n)=>n>=0&&n<numbers.Length?numbers[n]:n.ToString("N0",System.Globalization.CultureInfo.InvariantCulture);
        public void Layout()
        {
            var r=rectTransform.rect;
            if(!app||app.Game==null||r.width<1||r.height<1)return;
            Space=new BoardSpace(r.width,r.height,TestArea.width>0?TestArea:Screen.safeArea,game.Bottom);
        }
        void Prepare()
        {
            if(sprites.Count>0)return;
            var list=JsonUtility.FromJson<Sheet>(catalog.text);
            iw=1f/list.width;ih=1f/list.height;
            foreach(var b in list.items)
                if(b.code==0)sprites[b.name]=b;else glyphs[b.code]=b;
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(!app || app.Game==null || !atlas || !catalog)return;
            Prepare();Layout();
            if(Space.Scale<=0)return;
            mesh=vh;
            sx=rectTransform.rect.xMin+Space.X;
            sy=rectTransform.rect.yMax-Space.Y;
            World();
            Board();
            Basket();
            Header();
            Counter();
            Tray();
            Effects();
            if(app.Menu!=Panel.None)Overlay();
            mesh=null;
        }
        static Color32 Tint(int c,float a)=>new((byte)(c>>16),(byte)(c>>8),(byte)c,(byte)RoundToInt(255*Clamp01(a)));
        void Quad(float x,float y,float w,float h,float u,float v,float r,float b,int col,float a,float angle=0)
        {
            if(w<=0||h<=0||a<=0||mesh.currentVertCount>64500)return;
            int n=mesh.currentVertCount;
            float z=Space.Scale,c=Cos(angle),s=Sin(angle);
            float hx=c*w*z*.5f,hy=-s*w*z*.5f,kx=-s*h*z*.5f,ky=-c*h*z*.5f;
            float cx=sx+x*z,cy=sy-y*z;
            var tint=Tint(col,a);
            mesh.AddVert(new Vector3(cx-hx-kx,cy-hy-ky,0),tint,new Vector2(u,v));
            mesh.AddVert(new Vector3(cx+hx-kx,cy+hy-ky,0),tint,new Vector2(r,v));
            mesh.AddVert(new Vector3(cx+hx+kx,cy+hy+ky,0),tint,new Vector2(r,b));
            mesh.AddVert(new Vector3(cx-hx+kx,cy-hy+ky,0),tint,new Vector2(u,b));
            mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
        }
        void Img(Piece p,float x,float y,float w,float h,int col=White,float a=1,float rot=0)
        {
            if(h==0)h=w*p.h/p.w;
            Quad(x,y,w,h,(p.x+.45f)*iw,1-(p.y+.45f)*ih,(p.x+p.w-.45f)*iw,1-(p.y+p.h-.45f)*ih,col,a,rot);
        }
        void Pic(string key,float x,float y,float w,float h=0,int col=White,float a=1,float rot=0)=>Img(sprites[key],x,y,w,h,col,a,rot);
        void Fill(float x,float y,float w,float h,int col,float a=1)=>Pic("white",x,y,w,h,col,a);
        void Disk(float x,float y,float d,int col,float a=1)=>Pic("disc",x,y,d,d,col,a);
        void Oval(float x,float y,float w,float h,int col,float a=1)=>Pic("fleck",x,y,w,h,col,a);
        void Back(float x,float y,float w,float h,float radius,int col,float a=1)=>Plate("round",x,y,w,h,radius,col,a);
        readonly float[] xs=new float[4],ys=new float[4],us=new float[4],vs=new float[4];
        void Plate(string key,float x,float y,float w,float h,float rim=24,int col=White,float a=1)
        {
            var t=sprites[key];
            float src=Min(t.w*.4f,t.h*.47f);
            rim=Min(rim,Min(h*.495f,w*.495f));
            xs[0]=x-w*.5f; xs[1]=xs[0]+rim;xs[3]=x+w*.5f;xs[2]=xs[3]-rim;
            ys[0]=y-h*.5f; ys[1]=ys[0]+rim;ys[3]=y+h*.5f;ys[2]=ys[3]-rim;
            us[0]=(t.x+.5f)*iw;us[1]=(t.x+src)*iw;us[2]=(t.x+t.w-src)*iw;us[3]=(t.x+t.w-.5f)*iw;
            vs[0]=1-(t.y+.5f)*ih;vs[1]=1-(t.y+src)*ih;vs[2]=1-(t.y+t.h-src)*ih;vs[3]=1-(t.y+t.h-.5f)*ih;
            for(int i=0;i<3;i++)for(int j=0;j<3;j++)
                Quad((xs[i]+xs[i+1])*.5f,(ys[j]+ys[j+1])*.5f,xs[i+1]-xs[i],ys[j+1]-ys[j],us[i],vs[j],us[i+1],vs[j+1],col,a);
        }
        float Advance(char ch)=>ch==' '?18:glyphs.TryGetValue(ch,out var p)?p.advance:36;
        public bool ContainsGlyph(char ch){Prepare();return ch==' '||glyphs.ContainsKey(ch);}
        void Text(string str,float x,float y,float size,int color=Ink,float limit=650,float a=1,int shadow=-1,float dy=2)
        {
            if(string.IsNullOrEmpty(str))return;
            float sum=0;
            foreach(char ch in str)sum+=Advance(ch);
            float f=Min(size/72,limit/Max(1,sum)),left=x-sum*f*.5f;
            for(int pass=shadow>=0?0:1;pass<2;pass++)
            {
                float cursor=left;
                foreach(char ch in str)
                {
                    if(ch!=' ' && glyphs.TryGetValue(ch,out var t))
                        Img(t,cursor+(t.w*.5f-7)*f,y+(pass==0?dy:0)+f*1.6f,t.w*f,t.h*f,pass==0?shadow:color,a);
                    cursor+=Advance(ch)*f;
                }
            }
        }
        void RenderFruit(int tier,float x,float y,float radius,float rot=0,float squeeze=0,float a=1)
        {
            float size=2.54f*radius;
            Pic(tier==Orchard.Stone?"stone":fruits[tier],x,y,size*(1+squeeze),size*(1-squeeze),White,a,rot);
        }
        void Curtain(int c,float alpha)=>Fill((Space.ScreenW*.5f-Space.X)/Space.Scale,(Space.ScreenH*.5f-Space.Y)/Space.Scale,
            Space.ScreenW/Space.Scale+2,Space.ScreenH/Space.Scale+2,c,alpha);
    }
}

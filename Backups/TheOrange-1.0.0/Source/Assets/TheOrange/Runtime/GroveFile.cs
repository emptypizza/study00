using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
namespace NightOrchard
{
    public sealed class GroveFile
    {
        [Serializable] sealed class Envelope {public int version=1; public string json,sha;}
        public readonly string PathName;
        public bool Locked{get;private set;}
        public string Status{get;private set;}
        readonly bool web;
        public GroveFile(string file,bool localWeb=false){PathName=file;web=localWeb;}
        static string Hash(string s)
        {
            using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(s)));
        }
        public static bool Valid(Grove s)
        {
            if(s==null||s.version!=1||s.profile==null||s.phase<0||s.phase>Phase.Over||s.turn<1||s.score<0||
               s.fruit==null||s.falling==null||s.pips==null||s.bricks==null||
               s.fruit.Count>150||s.pips.Count>25||s.falling.Count>60||s.bricks.Count>42||
               s.pending<0||s.pending>24||s.energy<0||s.energy>Orchard.Charge||s.aim<0||s.aim>700||
               s.extra<0||s.extra>6||s.bonusShots<0||s.bonusShots>4||s.nextId<1||s.nextId>10000000||
               s.profile.seeds<0||s.profile.best<s.score||s.profile.runs<1||
               (uint)s.profile.volley>7||(uint)s.profile.power>5||(uint)s.profile.depth>5||
               !float.IsFinite(s.aim+s.clock+s.elapsed+s.lastDx+s.lastDy+s.nextAim+s.delay+s.stagger))return false;
            foreach(var f in s.fruit)
                if(f==null||f.tier< -1||f.tier>7||f.id<1||f.id>=s.nextId||
                   !float.IsFinite(f.x+f.y+f.vx+f.vy+f.age+f.tilt+f.spin)||f.x< -80||f.x>780||Math.Abs(f.y)>650)return false;
            foreach(var b in s.bricks)
                if(b==null||(uint)b.tier>8||(uint)b.row>5||(uint)b.col>6||b.hp<1||b.hp>b.max||b.id<1||b.id>=s.nextId)return false;
            foreach(var f in s.falling)
                if(f==null||f.tier< -1||f.tier>7||!float.IsFinite(f.x+f.y+f.left+f.duration)||f.duration<=0||f.left>20)return false;
            foreach(var p in s.pips)
                if(p==null||!float.IsFinite(p.x+p.y+p.dx+p.dy+p.age)||p.x<0||p.x>700||p.y<0||p.y>560)return false;
            return (s.phase==Phase.Over)==(s.reason!=Ending.None);
        }
        public Grove Read()
        {
            foreach(string suffix in new[]{"",".tmp",".bak"})
            {
                string k=PathName+suffix;
                if(!(web?PlayerPrefs.HasKey(k):File.Exists(k)))continue;
                try
                {
                    string text=web?PlayerPrefs.GetString(k):File.ReadAllText(k);
                    var e=JsonUtility.FromJson<Envelope>(text);
                    if(e!=null && e.version>1)return Future();
                    if(e==null||e.version!=1||string.IsNullOrEmpty(e.json)||Hash(e.json)!=e.sha)throw new InvalidDataException();
                    var v=JsonUtility.FromJson<Grove>(e.json);
                    if(v!=null&&v.version>1)return Future();
                    if(!Valid(v))throw new InvalidDataException();
                    if(suffix!="")Status="백업을 불러왔어요";
                    return v;
                }
                catch(Exception ex) when(ex is InvalidDataException || ex is ArgumentException || ex is FormatException)
                {
                    try
                    {
                        string dst=k+".bad-"+DateTime.UtcNow.Ticks;
                        if(web){PlayerPrefs.SetString(dst,PlayerPrefs.GetString(k));PlayerPrefs.DeleteKey(k);}
                        else File.Move(k,dst);
                        Status="저장 기록을 확인해 주세요";
                    }
                    catch(Exception){return Block("저장 공간을 열 수 없어요");}
                }
                catch(Exception){return Block("저장 파일이 잠겨 있어요");}
            }
            return null;
        }
        Grove Block(string message){Locked=true;Status=message;return null;}
        Grove Future()=>Block("최신 버전의 저장 파일을 보호하고 있어요");
        public bool Write(Grove s)
        {
            if(Locked || !Valid(s))return false;
            try
            {
                string json=JsonUtility.ToJson(s);
                string txt=JsonUtility.ToJson(new Envelope{json=json,sha=Hash(json)});
                if(web)
                {
                    if(PlayerPrefs.HasKey(PathName)) PlayerPrefs.SetString(PathName+".bak",PlayerPrefs.GetString(PathName));
                    PlayerPrefs.SetString(PathName,txt);
                    PlayerPrefs.Save();return true;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(PathName));
                string tmp=PathName+".tmp";
                byte[] bytes=Encoding.UTF8.GetBytes(txt);
                using(var file=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None))
                {file.Write(bytes,0,bytes.Length);file.Flush(true);}
                if(File.Exists(PathName))
                {
                    try {File.Replace(tmp,PathName,PathName+".bak");}
                    catch(PlatformNotSupportedException)
                    {File.Copy(PathName,PathName+".bak",true);File.Delete(PathName);File.Move(tmp,PathName);}
                }
                else File.Move(tmp,PathName);
                return true;
            }
            catch(Exception){Status="저장할 공간을 확인해 주세요";return false;}
        }
    }
}

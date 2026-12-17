#if UNITY_ANDROID
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;

namespace NightOrchard.Editor
{
    // The Orange is a local-only game. Unity can infer INTERNET from packages even
    // when the game never opens a network connection.
    public sealed class OfflineAndroid : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder=>1000;
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string source=Path.Combine(path,"src/main/AndroidManifest.xml");
            var doc=XDocument.Load(source);
            XNamespace android="http://schemas.android.com/apk/res/android";
            var matches=doc.Root.Elements("uses-permission")
                .Where(p=>(string)p.Attribute(android+"name")=="android.permission.INTERNET").ToArray();
            foreach(var element in matches) element.Remove();
            if(matches.Length>0) doc.Save(source);
        }
    }
}
#endif

using UnityEngine;
using static UnityEngine.Mathf;

namespace NightOrchard
{
    public sealed class ChordBox : MonoBehaviour
    {
        AudioSource[] voices=new AudioSource[10];
        AudioClip[] set=new AudioClip[11];
        int cursor;
        float ping=-1,thud=-1;
        bool mute;
        public bool Mute
        {
            set {mute=value;if(mute)foreach(var v in voices)if(v)v.Stop();}
        }
        public static float[] Render(float length,float delay,float fall,params float[] notes)
        {
            const int rate=24000;
            var pcm=new float[(int)(rate*length)];
            for(int n=0;n<notes.Length;n++)
            {
                for(int i=(int)(delay*n*rate);i<pcm.Length;i++)
                {
                    float t=i/(float)rate-n*delay;
                    if(t<0)continue;
                    float p=t*2*PI*notes[n];
                    float envelope=Exp(-t*fall)*Min(1,t*645)*Min(1,(pcm.Length-i)*.003f);
                    pcm[i]+=.30f*envelope*(Sin(p+.13f*Sin(p*2))+.24f*Sin(2.005f*p)+.15f*Sin(3.039f*p));
                }
            }
            return pcm;
        }
        void Tone(int i,float length,float delay,float fall,params float[] notes)
        {
            var pcm=Render(length,delay,fall,notes);
            var c=AudioClip.Create("Orchard "+i,pcm.Length,1,24000,false);
            c.SetData(pcm,0);set[i]=c;
        }
        void Awake()
        {
            for(int i=0;i<voices.Length;i++)
            {
                voices[i]=gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake=false;voices[i].spatialBlend=0;voices[i].dopplerLevel=0;
            }
            Tone(0,.14f,.035f,34,330,494);
            Tone(1,.10f,0,44,880);
            Tone(2,.13f,.025f,37,698,1046);
            Tone(3,.24f,.05f,23,659,988,1318);
            Tone(4,.15f,.025f,28,196,294);
            Tone(5,.39f,.069f,17,523,659,784);
            Tone(6,.91f,.092f,12,392,523,659,784,988,1175,1568);
            Tone(7,.46f,.065f,17,784,987,1318,1568);
            Tone(8,.85f,.135f,10,494,415,330,247);
            Tone(9,.085f,0,48,554);
            Tone(10,.27f,.057f,24,440,659,880);
        }
        readonly float[] pitches={1,1.12246f,1.25992f,1.4983f,1.6818f};
        public void Play(Pulse kind,int value)
        {
            if(mute||!voices[0])return;
            int n=kind switch {
                Pulse.Fire=>0,Pulse.Wall=>1,Pulse.Hit=>2,Pulse.Pop=>3,Pulse.Land=>4,
                Pulse.Merge=>5,Pulse.Orange=>6,Pulse.Harvest=>6,Pulse.End=>8,
                Pulse.Press=>7,Pulse.Extra=>7,Pulse.Buy=>10,Pulse.Ready=>9,Pulse.Clear=>7,_=>-1};
            if(n<0)return;
            if(n==1||n==2)
            {
                if(Time.unscaledTime-ping<(n==1?.08f:.046f))return;
                ping=Time.unscaledTime;
            }
            if(n==4)
            {
                if(Time.unscaledTime-thud<.09f)return;
                thud=Time.unscaledTime;
            }
            int slot=n==6||n==8?9:n>=5?6+cursor++%3:cursor++%6;
            var src=voices[slot];src.clip=set[n];
            src.pitch=n==2||n==5?pitches[Max(0,value)%5]:1;
            src.volume=n switch {1=>.10f,2=>.23f,3=>.36f,4=>.24f,_=>.53f};
            src.Play();
        }
        void OnDestroy(){foreach(var clip in set)if(clip)Destroy(clip);}
    }
}

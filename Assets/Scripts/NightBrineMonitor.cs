using UnityEngine;

namespace AfterHours
{
    // A tape holds a picture of the previous shift. It stays intact when the street outside changes.
    internal sealed class NightBrineMonitor : MonoBehaviour
    {
        static readonly int Signal = Shader.PropertyToID("_Signal");
        static readonly int HeadTime = Shader.PropertyToID("_HeadTime");
        static readonly int Luma = Shader.PropertyToID("_Luma");
        static readonly string[] ReelFiles={"Gauge","Photo","Quarters","Well"};
        static readonly int[] TapeCounts={347,385,402,441};
        Material tube;
        readonly Texture2D[] pictures=new Texture2D[4];
        TextMesh timecode;
        Renderer[] tallies;
        Material keyDark,keyLit;
        Transform button, counterReel;
        Light spill;
        AudioSource carriage,idler;
        NightGame game;
        BrineInquiryStep step;
        int current=-1;
        float switchAt=-20;
        internal int Shot => current;

        internal void Attach(NightGame session, Renderer glass, TextMesh counter, Renderer[] pressed,
            Material dark,Material lit,Transform key,Transform reel,Light glow)
        {
            game=session;
            tube=new Material(Resources.Load<Shader>("BrineMonitor"));
            glass.sharedMaterial=tube;
            timecode=counter; tallies=pressed; keyDark=dark; keyLit=lit;
            button=key; counterReel=reel; spill=glow;
            carriage=RecorderSource("磁带穿过导柱","monitor-tape-load",.54f);
            idler=RecorderSource("巡检机主导轴","monitor-tape-idler",.091f);
            idler.loop=true;
            for(int i=0;i<pictures.Length;i++)
                pictures[i]=Resources.Load<Texture2D>("EastTape/"+ReelFiles[i]);
        }

        AudioSource RecorderSource(string label,string take,float gain)
        {
            var speaker=new GameObject(label).AddComponent<AudioSource>();
            speaker.transform.SetParent(transform,false);
            speaker.transform.position=BrineInquiry.Computer+Vector3.back*.15f;
            speaker.playOnAwake=false; speaker.spatialBlend=1; speaker.dopplerLevel=0;
            speaker.rolloffMode=AudioRolloffMode.Linear; speaker.minDistance=.75f; speaker.maxDistance=6.4f;
            speaker.clip=Resources.Load<AudioClip>("Audio/"+take); speaker.volume=gain;
            return speaker;
        }

        void OnDestroy() { if(tube) Destroy(tube); }

        internal void SetRecord(BrineInquiryStep state)
        {
            bool wasPlaying=step==BrineInquiryStep.Online;
            step=state;
            if(step==BrineInquiryStep.Online && !wasPlaying)
                Show(0,false);
            else if(step!=BrineInquiryStep.Online)
            {
                current=-1;
                tube.SetFloat(Signal,step==BrineInquiryStep.BoardSeated ? .5f : 0);
                timecode.text=step==BrineInquiryStep.BoardSeated ? "AV   01" : "";
                SetKeys(-1);
                if(idler.isPlaying) idler.Stop();
                if(carriage.isPlaying) carriage.Stop();
                spill.enabled=false;
                button.localScale=Vector3.one;
            }
        }

        internal void TryLive()
        {
            switchAt=Time.time;
            tube.SetFloat(HeadTime,switchAt);
            tube.SetFloat(Signal,.5f);
            timecode.text="AV   01";
        }

        internal void Roll()
        {
            Show(0,true);
            if(carriage.clip) carriage.Play();
        }
        internal void Next() => Show((current+1)%pictures.Length,true);

        void Show(int index,bool transient)
        {
            current=index;
            switchAt=transient ? Time.time : -20;
            tube.SetFloat(HeadTime,switchAt);
            tube.SetFloat(Signal,1);
            tube.mainTexture=pictures[index] ? pictures[index] : Texture2D.grayTexture;
            timecode.text="PLAY    0"+(index+1)+"          0"+TapeCounts[index];
            SetKeys(index);
            button.localScale=new Vector3(1,1,.55f);
            counterReel.localRotation=Quaternion.Euler(0,0,-(TapeCounts[index]%10)*36);
        }

        void SetKeys(int selected)
        {
            for(int i=0;i<tallies.Length;i++) tallies[i].sharedMaterial=i==selected ? keyLit:keyDark;
        }

        void LateUpdate()
        {
            if(!tube || !game.Player) return;
            bool near=(game.Player.Eyes.position-BrineInquiry.Display).sqrMagnitude<56;
            bool viewing=near && game.ScreenState==NightScreen.Play && current>=0;
            bool inHut=BrineInquiry.Room.Contains(new Vector2(game.Player.Feet.x,game.Player.Feet.z));
            if(viewing && inHut && !idler.isPlaying && idler.clip) idler.Play();
            else if((!viewing || !inHut) && idler.isPlaying) idler.Stop();
            spill.enabled=viewing;
            if(!viewing) return;
            float settle=Mathf.SmoothStep(.63f,1,(Time.time-switchAt)/.32f);
            spill.intensity=.56f*settle;
            tube.SetFloat(Luma,1+.035f*Mathf.Sin(Time.time*1.8f+current));
        }
    }
}

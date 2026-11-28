using UnityEngine;

namespace AfterHours
{
    internal sealed partial class NightGame
    {
        internal void PlayIndoorImpact(Vector3 point, bool metal, float gain) => world.IndoorRattle(point, metal, gain);
        internal void StepOnBrineGlass(Vector3 feet, bool crouched, bool sprinting) => world.BrushShards(feet, crouched, sprinting);
    }

    internal sealed partial class NightWorld
    {
        internal void IndoorRattle(Vector3 point, bool metal, float gain)
        {
            if (blast && blast.isActiveAndEnabled) blast.IndoorRattle(point, metal, gain);
        }

        internal void BrushShards(Vector3 feet, bool crouched, bool sprinting)
        {
            if (blast && blast.isActiveAndEnabled) blast.BrushShards(feet, crouched, sprinting);
        }
    }

    internal sealed partial class NightBrineBlast
    {
        enum DistrictCue { Pane, Shutter, Pipe, Ceiling, Tray, Seep, Crunch }
        static readonly string[] DistrictTakes={"pane","shutter","pipe","ceiling","tray","seep","crunch"};
        static readonly Vector3 BrokenJoint=new(204.4f,2.58f,7.52f);
        static readonly Vector3 PrintWindow=new(241.86f,1.63f,4.64f);
        static readonly Vector3 PartsHatch=new(263.8f,1.85f,-24.7f);
        static readonly Vector3 GalleryLip=new(283.8f,2.3f,-31);
        static float FrontArrival(Vector3 p)
        {
            float dx=p.x-Source.x, dz=p.z-Source.z;
            return Mathf.Max(0,(Mathf.Sqrt(dx*dx+dz*dz)-2)/PressureSpeed);
        }

        sealed class ImpactSite
        {
            internal readonly Vector3 At;
            internal readonly DistrictCue Cue;
            internal readonly float Hit, Gain, Range;
            internal ImpactSite(Vector3 at,DistrictCue cue,float lag,float gain,float range)
            {
                At=at; Cue=cue; Hit=FrontArrival(at)+lag; Gain=gain; Range=range;
            }
        }

        // Order and offsets follow the actual street dress. The pane begins with a frame tick;
        // its falling fragments and the shutter's lower rail are on the same take as the release.
        readonly ImpactSite[] districtHits={
            new(PrintWindow,DistrictCue.Pane,.09f,.81f,39),
            new(PartsHatch,DistrictCue.Shutter,.13f,.63f,34),
            new(BrokenJoint,DistrictCue.Pipe,.24f,.67f,27),
            new(GalleryLip,DistrictCue.Tray,.17f,.28f,21)
        };

        sealed class DistrictVoice
        {
            internal AudioSource Source;
            internal AudioLowPassFilter Filter;
            internal float Gain;
            internal bool Interior;
        }

        readonly AudioClip[] districtBank=new AudioClip[DistrictTakes.Length];
        readonly DistrictVoice[] districtVoices=new DistrictVoice[4];
        DistrictVoice seepVoice;
        float districtMixIn;
        int heardSites;
        uint footPitch=0x19487f;

        Vector3 DistrictEar => game.Watch!=null && game.Watch.Camera
            ? game.Watch.Camera.transform.position : game.Player.Eyes.position;

        void BuildDistrictAudio()
        {
            if (seepVoice!=null) return;
            for (int i=0;i<districtBank.Length;i++)
                districtBank[i]=Resources.Load<AudioClip>("Audio/brine-site-"+DistrictTakes[i]);
            for (int i=0;i<districtVoices.Length;i++) districtVoices[i]=NewDistrictVoice("街区反射声 "+(i+1));
            seepVoice=NewDistrictVoice("水文站 · 断管漏水");
            seepVoice.Source.transform.position=BrokenJoint+new Vector3(0,-.26f,-.15f);
            seepVoice.Source.clip=districtBank[(int)DistrictCue.Seep];
            seepVoice.Source.minDistance=1.4f;
            seepVoice.Source.maxDistance=21;
            seepVoice.Source.loop=true;
            seepVoice.Gain=.21f;
        }

        DistrictVoice NewDistrictVoice(string title)
        {
            var source=Emitter(title,null,1);
            source.priority=128;
            source.minDistance=2.2f;
            source.reverbZoneMix=0;
            var filter=source.gameObject.AddComponent<AudioLowPassFilter>();
            filter.lowpassResonanceQ=1;
            filter.cutoffFrequency=17500;
            return new DistrictVoice { Source=source,Filter=filter };
        }

        void ResetDistrictAudio()
        {
            if (seepVoice==null) return;
            foreach (var voice in districtVoices)
            {
                voice.Source.Stop();
                voice.Source.clip=null;
            }
            seepVoice.Source.Stop();
            districtMixIn=0;
            heardSites=0;
            footPitch=0x19487f;
        }

        void TickDistrictAudio(float previous,float now,float dt)
        {
            if (dt<=0 || seepVoice==null) return;
            var ear=DistrictEar;
            for (int i=0;i<districtHits.Length;i++)
            {
                if ((heardSites&(1<<i))!=0) continue;
                var site=districtHits[i];
                // Loading a devastated district must not replay events that have already happened.
                if (previous>site.Hit+.16f) { heardSites|=1<<i; continue; }
                float distance=Vector3.Distance(ear,site.At);
                float arrival=site.Hit+Mathf.Min(distance,site.Range)/335f;
                if (now<arrival) continue;
                heardSites|=1<<i;
                if (distance<site.Range) PlayDistrictClip(site.Cue,site.At,site.Gain,site.Range,false,1);
            }

            districtMixIn-=dt;
            if (districtMixIn>0) return;
            districtMixIn=.10f;
            foreach (var voice in districtVoices)
                if (voice.Source.isPlaying) MixDistrictVoice(voice,ear);
            var leak=seepVoice.Source;
            float reach=leak.maxDistance+(leak.isPlaying?1:0);
            bool nearJoint=now>=districtHits[2].Hit+.46f && (ear-leak.transform.position).sqrMagnitude<reach*reach;
            if (nearJoint && leak.clip)
            {
                MixDistrictVoice(seepVoice,ear);
                if (!leak.isPlaying)
                {
                    leak.time=Mathf.Repeat(now,leak.clip.length);
                    leak.Play();
                }
            }
            else if (leak.isPlaying) leak.Stop();
        }

        void MixDistrictVoice(DistrictVoice voice,Vector3 ear)
        {
            var from=voice.Source.transform.position;
            var ray=from-ear;
            float range=ray.magnitude;
            const int occluders=~((1<<NightPlayer.PlayerLayer)|(1<<NightPlayer.ViewModelLayer));
            bool blocked=range>.67f && Physics.Raycast(ear,ray/range,range-.35f,occluders,QueryTriggerInteraction.Ignore);
            bool acrossWall=voice.Interior!=world.IsInsideBuilding(ear-Vector3.up*1.45f);
            bool acrossFloor=blocked && Mathf.Abs(ray.y)>2.75f;
            float transmission=acrossFloor?.22f:blocked?.47f:acrossWall?.83f:1;
            float cutoff=acrossFloor?960:blocked?2150:acrossWall?8600:17500;
            // Keep the first warning intelligible while the pressure wave is ringing in the player's ears.
            float duck=string.IsNullOrEmpty(game.PaCaption)?1:.64f;
            if (receptionAge>=0) cutoff=Mathf.Min(cutoff,Mathf.Lerp(2300,17500,Mathf.Clamp01(receptionAge/.83f)));
            voice.Filter.cutoffFrequency=cutoff;
            voice.Source.volume=voice.Gain*transmission*duck;
        }

        internal void IndoorRattle(Vector3 point,bool metal,float gain)
        {
            if (game.ScreenState!=NightScreen.Play && game.ScreenState!=NightScreen.Observer) return;
            PlayDistrictClip(metal?DistrictCue.Tray:DistrictCue.Ceiling,point+Vector3.up*.09f,
                Mathf.Clamp01(gain)*(metal?.54f:.58f),20,true,.96f);
        }

        internal void BrushShards(Vector3 feet,bool crouched,bool sprinting)
        {
            if (game.ScreenState!=NightScreen.Play || age<districtHits[0].Hit+.67f ||
                Mathf.Abs(feet.y)>.46f || feet.x<240.85f || feet.x>242.90f || feet.z<3.25f || feet.z>4.30f) return;
            footPitch=unchecked(1664525u*footPitch+1013904223u);
            float pitch=.86f+(footPitch>>24)/255f*.33f;
            PlayDistrictClip(DistrictCue.Crunch,feet+Vector3.up*.035f,crouched?.18f:sprinting?.47f:.32f,7,false,pitch);
        }

        void PlayDistrictClip(DistrictCue cue,Vector3 point,float gain,float reach,bool interior,float pitch)
        {
            var clip=districtBank[(int)cue];
            var ear=DistrictEar;
            if (!clip || (ear-point).sqrMagnitude>reach*reach) return;
            foreach (var voice in districtVoices)
            {
                if (voice.Source.isPlaying) continue;
                voice.Source.transform.position=point;
                voice.Source.maxDistance=reach;
                voice.Source.pitch=pitch;
                voice.Source.clip=clip;
                voice.Interior=interior;
                voice.Gain=gain;
                MixDistrictVoice(voice,ear);
                voice.Source.Play();
                return;
            }
        }
    }
}

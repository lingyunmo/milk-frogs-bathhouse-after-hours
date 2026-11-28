using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace AfterHours
{
    // Runs only in the isolated QA player: -district-audio-qa -logFile <log>.
    internal sealed class AfterHoursDistrictAudioSmoke : MonoBehaviour
    {
        const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Application.companyName=="AfterHours QA" && Environment.GetCommandLineArgs().Contains("-district-audio-qa"))
                new GameObject("District acoustic checks").AddComponent<AfterHoursDistrictAudioSmoke>();
        }

        IEnumerator Start()
        {
            Application.runInBackground=true;
            yield return null;
            var files=new[]{NightSave.FilePath,NightSave.FilePath+".bak"};
            var backups=files.Select(f=>File.Exists(f)?File.ReadAllBytes(f):null).ToArray();
            int status=0;
            try
            {
                var game=FindFirstObjectByType<NightGame>();
                game.enabled=false;
                Verify(game);
                Debug.Log("DISTRICT AUDIO PASS — local impacts, floor/wall transmission, post-collapse footsteps, restored seep and gate clip.");
            }
            catch (Exception e) { Debug.LogException(e); status=91; }
            finally
            {
                for (int i=0;i<files.Length;i++)
                {
                    if (backups[i]!=null) File.WriteAllBytes(files[i],backups[i]);
                    else File.Delete(files[i]);
                }
            }
            Application.Quit(status);
        }

        static void Check(bool condition,string reason)
        {
            if (!condition) throw new InvalidOperationException("District audio: "+reason);
        }

        static void Verify(NightGame game)
        {
            game.NewNight();
            var world=(NightWorld)typeof(NightGame).GetField("world",Hidden).GetValue(game);
            world.SetBrineBlast(true,true);
            var blast=FindFirstObjectByType<NightBrineBlast>();
            var rack=blast.GetComponentsInChildren<AudioSource>().Where(s=>s.name.StartsWith("街区反射声")).ToArray();
            var seep=blast.transform.Find("水文站 · 断管漏水").GetComponent<AudioSource>();
            var winch=Resources.Load<AudioClip>("Audio/east-gate-winch");
            Check(rack.Length==4 && rack.All(s=>s.spatialBlend==1 && !s.playOnAwake && s.GetComponent<AudioLowPassFilter>()),"spatial pool");
            Check(winch && winch.channels==1 && Mathf.Abs(winch.length-1.4f)<.025f,"gate length or layout");
            foreach (var name in new[]{"pane","shutter","pipe","ceiling","tray","seep","crunch"})
            {
                var take=Resources.Load<AudioClip>("Audio/brine-site-"+name);
                Check(take && take.channels==1 && take.loadState==AudioDataLoadState.Loaded,"missing offline take "+name);
            }

            var advance=typeof(NightBrineBlast).GetMethod("TickDistrictAudio",Hidden);
            void Tick(float last,float now) => advance.Invoke(blast,new object[]{last,now,now-last});
            void Stand(Vector3 feet) { game.Player.ResetPosition(feet,0); Physics.SyncTransforms(); }
            AudioSource Voice(string name) => rack.FirstOrDefault(s=>s.clip && s.clip.name=="brine-site-"+name);
            void EmptyRack() { foreach(var s in rack) { s.Stop(); s.clip=null; } }

            var at=new Vector3(241.86f,1.63f,4.64f);
            var shards=new Vector3(241.86f,.06f,3.76f);
            Stand(shards);
            float hit=(Vector2.Distance(new Vector2(at.x,at.z),new Vector2(NightBrineBlast.Source.x,NightBrineBlast.Source.z))-2)/NightBrineBlast.PressureSpeed+.09f;
            Tick(0,hit-.02f);
            Check(!Voice("pane"),"pane sounded ahead of its front");
            Tick(hit-.02f,hit+.12f);
            var pane=Voice("pane");
            Check(pane && (pane.transform.position-at).sqrMagnitude<.001f && pane.volume>.01f,"positional pane missed its frame");
            Check(!Voice("pipe"),"distant pipe played at the window");
            game.StepOnBrineGlass(shards,false,true);
            Check(!Voice("crunch"),"footsteps in shards before they fell");

            world.SetBrineBlast(false);
            world.SetBrineBlast(true);
            Stand(new Vector3(204.4f,.08f,6.4f));
            Tick(24,24.14f);
            Check(rack.All(s=>s.clip==null),"restored save replayed one-shots");
            Check(seep.clip && seep.loop && seep.volume>.005f && seep.volume<=.211f && (seep.transform.position-game.Player.Eyes.position).sqrMagnitude<6,"restored pipe missing at its own joint");
            Stand(shards);
            game.StepOnBrineGlass(shards+Vector3.right*4,false,true);
            Check(!Voice("crunch"),"crunch outside glass");
            game.StepOnBrineGlass(shards,false,true);
            Check(Voice("crunch"),"glass underfoot was silent");
            EmptyRack();

            // Controlled obstruction with empty air on both ends. Tests the actual emitted source/filter,
            // including an equivalent concrete floor overhead, independently of changing street dress.
            Stand(new Vector3(224,34,-42));
            var ear=game.Player.Eyes.position;
            var point=ear+Vector3.forward*4;
            game.PlayIndoorImpact(point,true,.85f);
            var tray=Voice("tray");
            Check(tray,"missing tray impact");
            float openLevel=tray.volume;
            float openCutoff=tray.GetComponent<AudioLowPassFilter>().cutoffFrequency;
            var wall=new GameObject("Acoustic witness wall").AddComponent<BoxCollider>();
            try
            {
                wall.transform.position=ear+Vector3.forward*2;
                wall.size=new Vector3(3,3,.22f);
                Physics.SyncTransforms();
                EmptyRack();
                game.PlayIndoorImpact(point,true,.85f);
                var muffled=Voice("tray");
                Check(muffled && muffled.volume<openLevel*.8f && muffled.GetComponent<AudioLowPassFilter>().cutoffFrequency<openCutoff*.5f,"wall passes open-air signal");
                float wallLevel=muffled.volume;
                float wallCutoff=muffled.GetComponent<AudioLowPassFilter>().cutoffFrequency;
                wall.transform.position=ear+Vector3.down*2;
                wall.size=new Vector3(4,.22f,4);
                Physics.SyncTransforms();
                EmptyRack();
                game.PlayIndoorImpact(ear+Vector3.down*4,true,.85f);
                var belowFloor=Voice("tray");
                Check(belowFloor && belowFloor.volume<wallLevel*.7f && belowFloor.GetComponent<AudioLowPassFilter>().cutoffFrequency<wallCutoff*.7f,"floor passes the same signal as a partition");
                EmptyRack();
                game.PlayIndoorImpact(ear+Vector3.left,false,.85f);
                Check(Voice("ceiling"),"falling nonmetal object rang like a steel tray");
                wall.transform.position=ear+Vector3.down*2;
                wall.size=new Vector3(4,.24f,4);
                Physics.SyncTransforms();
                EmptyRack();
                game.PlayIndoorImpact(ear+Vector3.down*4,false,.85f);
                var floor=Voice("ceiling");
                Check(floor && floor.volume<wallLevel*.8f && floor.GetComponent<AudioLowPassFilter>().cutoffFrequency<1200,"floor fails to damp overhead knock");
            }
            finally { Destroy(wall.gameObject); }
            world.SetBrineBlast(false);
            Check(!seep.isPlaying && rack.All(s=>!s.isPlaying && !s.clip),"intact reset left damaged acoustics");
        }
    }
}

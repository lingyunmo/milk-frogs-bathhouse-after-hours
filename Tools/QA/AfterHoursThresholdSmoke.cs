using System;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AfterHours
{
    internal static class AfterHoursThresholdSmoke
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        internal static void Verify(NightGame game)
        {
            var h=typeof(NightGame);
            var leaf=GameObject.Find("东闸逃生门扇").transform;
            var bar=leaf.Find("推栓连杆");
            var channel=GameObject.Find("门内的值班人").GetComponent<AudioSource>();
            var clock=h.GetField("shotStarted",Private);
            var frame=h.GetMethod("FrameFalloutShot",Private);
            var eye=game.Player.Eyes;
            void Seek(float time) { clock.SetValue(game,Time.unscaledTime-time); frame.Invoke(game,null); Physics.SyncTransforms(); }
            void Check(bool value,string why){if(!value) throw new InvalidOperationException("东闸收尾: "+why);}
            var sign=System.Array.Find(Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None),t=>t.text=="东堤交接岗");
            var plates=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            var face=System.Array.Find(plates,r=>r.name=="搪瓷牌面" && sign && (r.transform.position-sign.transform.position).sqrMagnitude<.01f);
            Check(sign && face && Mathf.Abs(Vector3.Dot(face.transform.forward,sign.transform.forward))>.99f &&
                sign.GetComponent<Renderer>().bounds.size.z<1.37f,"side-facing sign must fit its backing");
            Check(game.State.brine.stage==BrineStage.Clear && game.State.escaped,"success ticket must be recorded immediately");
            Check(channel.ignoreListenerPause && Resources.Load<AudioClip>("Audio/east-panic-bar") && Resources.Load<AudioClip>("Audio/east-door-answer"),"paused ending cannot play the latch or reply");
            Seek(.09f);
            Check(Quaternion.Angle(Quaternion.identity,bar.localRotation)>15 && eye.position.x<305.95f,"inside handle did not depress");
            Seek(1.6f);
            var ray=new Ray(new Vector3(305.15f,1.3f,-31),Vector3.right);
            Check(Quaternion.Angle(Quaternion.identity,leaf.localRotation)>80 && !Physics.Raycast(ray,1.5f,~(1<<NightPlayer.PlayerLayer),QueryTriggerInteraction.Ignore),"a solid wall still blocks the open doorway");
            Seek(3.12f);
            Check(eye.position.x>306 && Quaternion.Angle(leaf.localRotation,Quaternion.identity)<1 && Physics.Raycast(ray,1.5f,~(1<<NightPlayer.PlayerLayer),QueryTriggerInteraction.Ignore),"door never sealed behind the survivor");
            Check((bool)h.GetField("heardKnocks",Private).GetValue(game) && !(bool)h.GetField("sawSecondFlash",Private).GetValue(game),"sequence of reply and second flash");
            game.RevealFalloutRecord();
            Check((bool)h.GetField("sawSecondFlash",Private).GetValue(game) && eye.position.x>309,"skip must arrive at the exterior record");
            Debug.Log("THRESHOLD PASS opened through real wall, returned against seal, audible response, exterior flash and skip.");
        }
    }
}

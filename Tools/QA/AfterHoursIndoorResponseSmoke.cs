using System;
using System.Reflection;
using System.Linq;
using UnityEngine;

namespace AfterHours
{
    internal static class AfterHoursIndoorResponseSmoke
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Interior response: " + message);
        }

        // A late load must reconstruct the settled shot with no realtime simulation.
        internal static void Verify(NightGame game)
        {
            var world = (NightWorld)typeof(NightGame).GetField("world", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(game);
            var rooms = GameObject.Find("First night runtime").transform.Find("室内余震陈设");
            Check(rooms, "missing district dressing");
            var fittedRooms=rooms.Cast<Transform>().Where(t=>t.Find("滑落物")).ToArray();
            Check(fittedRooms.Length==10 && rooms.GetComponentsInChildren<Light>(true).Length==1, "missing rooms or shared lamp");
            Check(rooms.GetComponentsInChildren<Collider>(true).Length == 0, "dressing changed puzzle or escape collisions");
            var cup = rooms.Find("一楼茶座/滑落物");
            var lamp = rooms.Find("一楼茶座/摆动吊件");
            var tape = rooms.Find("东堤监测哨/滑落物");
            var chips = rooms.Find("东堤监测哨/掉落灰皮");
            Check(cup && lamp && tape && chips, "room markers missing");
            world.PoseIndoorResponse(-1,-1,null);
            var cupStart = cup.position;
            var tapeStart = tape.position;
            var mount = lamp.rotation;
            world.PoseIndoorResponse(5.7f,5.7f,null);
            Check(tapeStart.y - tape.position.y > .65f && chips.gameObject.activeSelf, "nearby hut did not settle");
            Check(cup.position == cupStart && Quaternion.Angle(mount,lamp.rotation) < .01f, "main building reacted too early");

            world.PoseIndoorResponse(13.90f,13.90f,null);
            Check(Quaternion.Angle(mount,lamp.rotation) > 2 && cup.position.y >= cupStart.y - .005f,
                "tea room missed its pressure swing before the cup fell");
            world.PoseIndoorResponse(24,24,null);
            var settled = cup.position;
            Check(cupStart.y - settled.y > .62f && settled.z < cupStart.z - .60f,
                "cup failed to clear the table and land on the floor");
            foreach (Transform room in fittedRooms)
                Check(room.Find("掉落灰皮").gameObject.activeSelf, "missing settled room: " + room.name);
            world.PoseIndoorResponse(-1,-1,null);
            Check(cup.position == cupStart && tape.position == tapeStart && !chips.gameObject.activeSelf,
                "dressing did not reset for the next night");
            for (float t = 0; t < 24; t += .31f) world.PoseIndoorResponse(t,t+.31f,null);
            Check((cup.position-settled).sqrMagnitude < .00001f, "restore and live playback disagree");
            world.PoseIndoorResponse(-1,-1,null);
            Debug.Log("INDOOR RESPONSE PASS 10 rooms, near/far arrival, landing, nonblocking props and restore.");
        }
    }
}

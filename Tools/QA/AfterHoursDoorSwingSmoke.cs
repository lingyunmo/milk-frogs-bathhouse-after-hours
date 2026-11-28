using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace AfterHours
{
    internal static class AfterHoursDoorSwingSmoke
    {
        static void Need(bool ok, string reason)
        {
            if (!ok) throw new Exception("Door swing: " + reason);
        }

        internal static IEnumerator Verify(NightGame game, NightWorld world)
        {
            var locked = world.KeyDoors.First(d => !d.Name.EndsWith("侧门"));
            game.OpenDoorsForHunter(locked.Position);
            Need(locked.Leaf.activeSelf && game.KeyDoorLocked(locked), "hunter bypassed a locked room");

            var door = world.Doors.First(d => !d.Fire && !d.Key.HasValue);
            var panel = door.Panel.transform;
            Vector3 closedCentre = panel.position;
            Vector3 hinge = panel.parent.position;
            Quaternion closedRotation = panel.rotation;
            Transform trim = panel.GetComponentsInChildren<Transform>().First(t => t.name == "门把");
            Vector3 closedTrim = trim.position;
            bool intermediate = false;
            game.ToggleDoor(door);
            float until = Time.realtimeSinceStartup + 3f;
            while (Time.realtimeSinceStartup < until && !door.Panel.GetComponent<Collider>().enabled)
            {
                float angle = Quaternion.Angle(panel.rotation, closedRotation);
                if (angle > 1 && angle < 90) intermediate = true;
                Need(panel.gameObject.activeInHierarchy && panel.parent.position == hinge, "panel vanished or hinge drifted");
                yield return null;
            }
            Need(intermediate && Quaternion.Angle(panel.rotation, closedRotation) > 90 &&
                Vector3.Dot(panel.position - closedCentre, door.Inward) > .50f, "missing inward arc");
            Need(!door.Leaf.activeSelf && door.Panel.GetComponent<Collider>().enabled &&
                door.UseTarget.Label.StartsWith("关门") && Vector3.Distance(door.Position, door.UseTarget.Position) > 1,
                "parked leaf or close handle did not move");
            Need(Vector3.Distance(closedTrim, trim.position) > .6f, "handle detached from opening panel");

            game.ToggleDoor(door);
            Need(door.Leaf.activeSelf && !door.Panel.GetComponent<Collider>().enabled, "closed threshold lacks a blocker");
            until = Time.realtimeSinceStartup + 3f;
            while (Time.realtimeSinceStartup < until && Quaternion.Angle(panel.rotation, closedRotation) > .01f) yield return null;
            Need(Vector3.Distance(panel.position, closedCentre) < .001f, "door failed to return to its frame");

            game.OpenDoorsForHunter(door.Position);
            game.OpenDoorsForHunter(door.Position);
            Need(!door.Leaf.activeSelf && game.State.openDoors.Count(n => n == door.Name) == 1, "hunter reopened an open door");
            NightSave.Write(game.State);
            game.ContinueNight();
            Need(door.Panel.GetComponent<Collider>().enabled && Quaternion.Angle(panel.rotation, closedRotation) > 90,
                "load did not restore the parked leaf immediately");
            game.NewNight();
            Need(door.Leaf.activeSelf && Vector3.Distance(panel.position, closedCentre) < .001f,
                "new run retained an open door");
            Debug.Log("DOOR SWING PASS hinge, trim, collision, keyed hunter, reversal, hand target and save restore.");
        }
    }
}

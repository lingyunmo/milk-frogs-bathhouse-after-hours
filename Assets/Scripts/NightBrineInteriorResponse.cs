using UnityEngine;

namespace AfterHours
{
    internal sealed partial class NightWorld
    {
        enum HangingItem { CagedLamp, PegRail, Loom }
        enum LooseItem { Bucket, Cup, Linen, Cassette, Tools, Parcel }

        sealed class RoomShock
        {
            internal readonly string name;
            internal readonly Vector3 ledge, outward;
            internal readonly float floor, mountingY, edge, delay;
            internal readonly LooseItem loose;
            internal readonly HangingItem hanging;
            internal Transform fitting, objectCentre, fallenPaint, lampFoot;
            internal Vector3 size, origin;
            internal float arrival, airborne, tilt, endAngle;
            internal bool metal;
            internal Renderer lens;
            internal float bulbLevel = 1;

            internal RoomShock(string name, Vector3 surface, float floor, float roof, Vector3 outwards,
                float toEdge, float shelter, HangingItem hanging, LooseItem loose)
            {
                this.name = name;
                ledge = surface;
                this.floor = floor;
                mountingY = roof;
                outward = outwards;
                edge = toEdge;
                delay = shelter;
                this.hanging = hanging;
                this.loose = loose;
            }
        }

        RoomShock[] indoorWave;

        // Heights and edges follow the fitted furniture bounds. All mobile dressing is non-solid.
        void DressIndoorResponse()
        {
            if (indoorWave != null) return;
            var south = Vector3.back;
            var north = Vector3.forward;
            indoorWave = new[] {
                new RoomShock("地下集水间", new(12.54f,-2.76f,22.25f),-3.6f,-.23f,south,.19f,1.12f,HangingItem.CagedLamp,LooseItem.Bucket),
                new RoomShock("一楼茶座", new(-10.18f,.70f,6.60f),0,3.36f,south,.21f,.52f,HangingItem.CagedLamp,LooseItem.Cup),
                new RoomShock("二楼折叠房", new(-12.20f,4.41f,21.10f),3.6f,6.96f,south,.24f,.66f,HangingItem.PegRail,LooseItem.Linen),
                new RoomShock("三楼监控室", new(-13.5f,8.04f,2.43f),7.2f,10.59f,north,.22f,.40f,HangingItem.Loom,LooseItem.Cassette),
                new RoomShock("副楼机修台", new(28.80f,4.432f,5.8f),3.6f,6.74f,north,.20f,.57f,HangingItem.Loom,LooseItem.Tools),
                new RoomShock("东堤监测哨", new(180.38f,.842f,-2.51f),.022f,3.075f,south,.20f,.27f,HangingItem.Loom,LooseItem.Cassette),
                new RoomShock("街尾维修站", new(160.66f,.85f,9.69f),.02f,3.075f,south,.24f,.21f,HangingItem.CagedLamp,LooseItem.Tools),
                new RoomShock("后巷洗衣店", new(35.24f,.84f,38.41f),.02f,3.075f,south,.22f,.32f,HangingItem.PegRail,LooseItem.Linen),
                new RoomShock("冷样保管间", new(270.82f,.845f,15.09f),.025f,3.075f,south,.25f,.64f,HangingItem.CagedLamp,LooseItem.Parcel),
                new RoomShock("守闸员饭桌", new(295.26f,.845f,-5.64f),.025f,3.075f,Vector3.right,.22f,.33f,HangingItem.PegRail,LooseItem.Cup)
            };
            var dressing = IndoorNode(root, "室内余震陈设", Vector3.zero);
            PrepareIndoorFinishes();
            foreach (var room in indoorWave)
            {
                var group = IndoorNode(dressing, room.name, room.ledge);
                var mount = room.ledge + room.outward * .72f;
                mount.y = room.mountingY;
                room.fitting = IndoorNode(group, "摆动吊件", mount);
                DressIndoorHanger(room, group);
                DressIndoorLoose(room, group);
                DressFloorChips(room, group);

                var ray = mount - NightBrineBlast.Source;
                ray.y = 0;
                room.arrival = Mathf.Max(0, (ray.magnitude - 2f) / NightBrineBlast.PressureSpeed) + room.delay;
                room.airborne = Mathf.Sqrt(2 * (room.ledge.y - room.floor) / 9.81f);
                room.tilt = Mathf.Lerp(24, 10, Mathf.Clamp01(ray.magnitude / 270)) / (1 + .21f * room.delay);
            }
            dressing.gameObject.AddComponent<NightBrineInteriorResponsePractical>().Setup(this, PracticalProfile());
        }

        static Transform IndoorNode(Transform parent, string name, Vector3 world)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.position = world;
            return node;
        }

        const float SlideStart = .19f, SlideEnd = .56f, ShakeEnd = 5.4f;

        internal void PoseIndoorResponse(float previous, float age, NightBrineBlast blast)
        {
            if (indoorWave == null) return;
            bool seek = previous == age;
            foreach (var room in indoorWave)
            {
                float t = age - room.arrival;
                float old = previous - room.arrival;
                if (!seek && ((old < 0 && t < 0) || (old >= ShakeEnd && t >= ShakeEnd))) continue;
                float hit = SlideEnd + room.airborne;

                // A crooked hook keeps the last small list after the damped oscillation dies out.
                float swing = 0, roll = 0;
                if (t >= 0)
                {
                    float s = Mathf.Min(t, ShakeEnd);
                    float envelope = Mathf.Exp(-.93f * s) * (1 - Mathf.SmoothStep(0, 1, (s - 4.3f) / 1.1f));
                    swing = room.tilt * envelope * Mathf.Sin(s * 5.6f);
                    roll = room.tilt * .3f * envelope * Mathf.Sin(s * 6.8f);
                    swing += 4.2f * Mathf.SmoothStep(0, 1, s / .43f);
                }
                var direction = room.fitting.position - NightBrineBlast.Source;
                direction.y = 0;
                room.fitting.rotation = Quaternion.AngleAxis(swing, Vector3.Cross(direction.normalized, Vector3.up))
                    * Quaternion.Euler(0, 0, roll);
                // A loose contact dips twice on the initial swing and settles at a slightly lower output.
                float level = t < 0 ? 1 : .86f - .62f * Mathf.Exp(-Mathf.Pow((t - .23f) / .095f, 2))
                    - .42f * Mathf.Exp(-Mathf.Pow((t - .55f) / .09f, 2));
                SetIndoorLens(room, level);
                PoseLooseIndoorItem(room, t, hit);
                room.fallenPaint.gameObject.SetActive(t >= hit);
                if (seek || !blast || !game.Player || age < 0) continue;
                if (old < 0 && t >= 0)
                    IndoorDustIfVisible(blast, room, room.fitting.position + Vector3.down * .08f, false);
                if (old < hit && t >= hit)
                {
                    var contact = room.objectCentre.position;
                    contact.y = room.floor + .035f;
                    IndoorDustIfVisible(blast, room, contact, true);
                    float gain = room.loose == LooseItem.Linen ? .46f : .93f;
                    game.PlayIndoorImpact(contact, room.metal, gain);
                }
            }
        }

        void IndoorDustIfVisible(NightBrineBlast blast, RoomShock room, Vector3 at, bool contact)
        {
            var eye = game.Player.Eyes.position;
            if ((eye - at).sqrMagnitude > 23 * 23 || eye.y < room.floor - .25f || eye.y > room.mountingY + .30f) return;
            if (Physics.Linecast(eye, at, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
            blast.ShedIndoorDust(at, room.outward, contact);
        }

        static void PoseLooseIndoorItem(RoomShock room, float time, float hit)
        {
            var axis = Vector3.Cross(Vector3.up, room.outward);
            float slide = Mathf.Clamp01((time - SlideStart) / (SlideEnd - SlideStart));
            float travel = room.edge * slide * slide;
            var centre = room.origin;
            var angle = 0f;
            if (time > SlideEnd)
            {
                float flight = Mathf.Clamp01((time - SlideEnd) / room.airborne);
                float rest = Mathf.Clamp01((time - hit) / .36f);
                float rebound = room.loose == LooseItem.Linen ? .023f : .105f;
                travel += (room.loose == LooseItem.Linen ? .33f : .52f) * flight;
                travel += (room.loose == LooseItem.Linen ? .03f : .13f) * (1 - (1 - rest) * (1 - rest));
                angle = room.endAngle * flight + Mathf.Sin(rest * Mathf.PI) * (1 - rest) * 16;
                var rotated = Quaternion.AngleAxis(angle, axis);
                var localUp = Quaternion.Inverse(rotated) * Vector3.up;
                float half = .5f * (Mathf.Abs(localUp.x) * room.size.x + Mathf.Abs(localUp.y) * room.size.y + Mathf.Abs(localUp.z) * room.size.z);
                centre.y = Mathf.Lerp(room.origin.y, room.floor + half + .007f, flight * flight)
                    + rebound * 4 * rest * (1 - rest);
            }
            room.objectCentre.SetPositionAndRotation(centre + room.outward * travel, Quaternion.AngleAxis(angle, axis));
        }
    }

    internal sealed partial class NightBrineBlast
    {
        internal void ShedIndoorDust(Vector3 at, Vector3 outward, bool contact)
        {
            if (!particles) return;
            int count = contact ? 5 : 9;
            for (int i = 0; i < count; ++i)
            {
                var scatter = new Vector3(Noise01() - .5f, 0, Noise01() - .5f);
                Vector3 drift = outward * (contact ? .26f : .13f) + scatter * (contact ? .80f : .34f);
                drift.y = contact ? .18f + .32f * Noise01() : -.40f - .35f * Noise01();
                Emit(at + scatter * .25f, drift, new Color(.58f,.52f,.43f,contact ? .30f : .39f),
                    .12f + Noise01() * .21f, .70f + Noise01() * .88f);
            }
        }
    }
}

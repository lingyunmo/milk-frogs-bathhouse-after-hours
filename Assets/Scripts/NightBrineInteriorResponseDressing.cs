using System.Collections.Generic;
using UnityEngine;

namespace AfterHours
{
    internal sealed partial class NightWorld
    {
        void DressIndoorHanger(RoomShock room, Transform fixedRoot)
        {
            Transform pivot = room.fitting;
            var mount = pivot.position;
            var hardware = new DetailMesh(.32f);
            hardware.Box(mount, new(.24f,.072f,.14f));
            foreach (int side in new[] { -1, 1 })
                hardware.Pipe(mount + new Vector3(side * .085f,-.047f,0),
                    mount + new Vector3(side * .085f,-.025f,0), .016f, 8);
            hardware.Box(mount + Vector3.up * .008f,new(.245f,.033f,.13f));
            hardware.Place(fixedRoot, "贴顶螺栓底座", steel);
            var frame = new DetailMesh(.33f);
            var fittings = new DetailMesh(.24f);
            switch (room.hanging)
            {
                case HangingItem.CagedLamp:
                    var foot = mount + new Vector3(.038f,-.51f,.024f);
                    frame.Pipe(mount, mount + new Vector3(.035f,-.24f,.016f),.010f,8);
                    frame.Pipe(mount + new Vector3(.035f,-.24f,.016f), foot + Vector3.up * .245f,.011f,8);
                    fittings.Box(foot + Vector3.up * .241f, new(.063f,.052f,.07f));
                    var lamp = Prop("industrial_wall_sconce","垂挂检修罩灯",foot,new(.17f,.25f,.16f),4,false);
                    lamp.transform.SetParent(pivot,true);
                    break;
                case HangingItem.PegRail:
                    Vector3 bar = mount + new Vector3(0,-.49f,.025f);
                    foreach (int side in new[] { -1, 1 })
                        frame.Pipe(mount + Vector3.right * side * .075f, bar + Vector3.right * side * .31f,.008f,8);
                    frame.Pipe(bar + Vector3.left * .35f,bar + Vector3.right * .35f,.019f,16);
                    for (int i = -1; i <= 1; i++)
                    {
                        var top = bar + Vector3.right * (i * .21f);
                        // S-shaped shift tags hook over the bar, with differently worn/enamelled tips.
                        frame.Pipe(top, top + new Vector3(.013f,-.087f,.008f),.009f,8);
                        frame.Pipe(top + new Vector3(.013f,-.087f,.008f), top + new Vector3(.027f,-.068f,.024f),.009f,8);
                        fittings.Box(top + new Vector3(.012f,-.126f,.023f),new(.073f,.105f - i * .012f,.011f));
                        frame.Box(top + new Vector3(.012f,-.148f,.030f),new(.038f,.006f,.002f));
                    }
                    break;
                case HangingItem.Loom:
                    // Hanging lengths loop back into the same junction. Their sag is sampled in world space.
                    for (int loop = 0; loop < 3; ++loop)
                    {
                        float z = -.042f + .035f * loop;
                        Vector3 from = mount + new Vector3(-.092f,0,z);
                        for (int j = 1; j <= 16; ++j)
                        {
                            float u = j / 16f;
                            float bow = Mathf.Sin(u * Mathf.PI);
                            var to = mount + new Vector3(Mathf.Lerp(-.092f,.092f,u) + .12f * Mathf.Sin(2 * Mathf.PI * u),
                                -bow * (.36f + .086f * loop), z + .056f * bow);
                            frame.Pipe(from,to,.011f + loop * .0015f,8);
                            from = to;
                        }
                        fittings.Box(mount + new Vector3(.09f,-.035f,z),new(.037f,.068f,.033f));
                    }
                    break;
            }
            DressIndoorLens(room, frame);
            frame.Place(pivot,"吊架、挂钩与护线",paintedIron);
            fittings.Place(pivot,"磨亮的扣头",brass);
        }

        void DressIndoorLoose(RoomShock room, Transform group)
        {
            string source = null;
            string label;
            switch (room.loose)
            {
                case LooseItem.Bucket:
                    source = "metal-bucket"; label = "集水记录台的旧量桶";
                    room.size = new(.27f,.27f,.25f); room.metal = true; room.endAngle = 93;
                    break;
                case LooseItem.Cup:
                    label = "掉了釉的搪瓷杯"; room.size = new Vector3(.163f,.117f,.118f) * (room.floor == 0 ? 1.38f : 1f);
                    room.metal = true; room.endAngle = 91;
                    break;
                case LooseItem.Linen:
                    source = "folded-towel-stack"; label = "折好的浴巾";
                    room.size = new(.35f,.17f,.27f); room.endAngle = 177;
                    break;
                case LooseItem.Cassette:
                    label = "值班录音带"; room.size = new(.16f,.024f,.105f);
                    room.endAngle = 180;
                    break;
                case LooseItem.Tools:
                    source = "metal_toolbox"; label = "接线工的便携工具盒";
                    room.size = new(.31f,.15f,.185f); room.endAngle = 90; room.metal = true;
                    break;
                default:
                    source = "cardboard_box_01"; label = "备用封签纸盒";
                    room.size = new(.24f,.17f,.185f); room.endAngle = 92;
                    break;
            }
            room.origin = room.ledge + Vector3.up * (room.size.y * .5f);
            room.objectCentre = IndoorNode(group, "滑落物", room.origin);
            if (source != null)
            {
                var item = Prop(source,label,room.ledge,room.size,0,false);
                item.transform.SetParent(room.objectCentre,true);
            }
            else if (room.loose == LooseItem.Cup)
                MakeIndoorCup(room);
            else
                MakeShiftTape(room);
        }

        void MakeIndoorCup(RoomShock room)
        {
            var cup = IndoorNode(room.objectCentre, "搪瓷杯", room.ledge);
            Transform shell = IndoorNode(cup, "磨损搪瓷杯体", room.ledge + Vector3.left * .017f);
            // Trace the outside, rolled lip, then the inside down to the bottom. The cup is visibly hollow on its side.
            Vector2[] profile = { new(.002f,.002f), new(.042f,.002f), new(.051f,.011f), new(.053f,.088f),
                new(.058f,.106f),new(.059f,.113f),new(.056f,.117f),new(.052f,.113f),
                new(.049f,.105f),new(.045f,.017f),new(.040f,.012f),new(.001f,.012f) };
            const int sides = 28;
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            for (int j = 0; j < profile.Length; j++)
                for (int i = 0; i <= sides; i++)
                {
                    float u = (float)i / sides, angle = u * 2 * Mathf.PI;
                    float r = profile[j].x;
                    points.Add(new(r * Mathf.Cos(angle),profile[j].y,r * Mathf.Sin(angle)));
                    uv.Add(new(u, j / (float)(profile.Length - 1)));
                    if (i == 0 || j == 0) continue;
                    int b = points.Count - 1, a = b - sides - 1;
                    triangles.Add(a - 1); triangles.Add(b - 1); triangles.Add(b);
                    triangles.Add(a - 1); triangles.Add(b); triangles.Add(a);
                }
            PlaceIndoorMesh(shell, "内外釉面",points,uv,triangles,indoorEnamel);
            // Fired cobalt stripes distinguish the staff mug from the porcelain guest service.
            var bands = new DetailMesh(.08f);
            foreach (float h in new[] { .017f, .025f, .114f })
            {
                float r = h > .1f ? .0581f : .0522f;
                Vector3 lastEdge = shell.position + new Vector3(r,h,0);
                for (int i = 1; i <= sides; ++i)
                {
                    float a = i * (2 * Mathf.PI / sides);
                    var p = shell.position + new Vector3(r * Mathf.Cos(a),h,r * Mathf.Sin(a));
                    if (i != 8 || h < .1f) bands.Pipe(lastEdge,p,h > .1f ? .0024f : .0016f,6);
                    lastEdge = p;
                }
            }
            bands.Place(cup, "磕缺的蓝边", indoorBand);
            var handle = new DetailMesh(.16f);
            Vector3 last = shell.position + new Vector3(.048f,.093f,0);
            for (int i = 1; i <= 16; i++)
            {
                float a = i * Mathf.PI / 16;
                var p = shell.position + new Vector3(.048f + .045f * Mathf.Sin(a), .063f + .03f * Mathf.Cos(a), 0);
                handle.Pipe(last,p,.006f,8);
                last = p;
            }
            handle.Place(cup, "卷边杯耳", indoorBand);
            cup.localScale = Vector3.one * (room.size.y / .117f);
        }

        void MakeShiftTape(RoomShock room)
        {
            var p = room.origin;
            var casing = new DetailMesh(.09f);
            var label = new DetailMesh(.12f);
            var reels = new DetailMesh(.04f);
            casing.Box(p,new(.16f,.021f,.105f));
            label.Box(p + Vector3.up * .011f,new(.134f,.002f,.066f));
            casing.Box(p + new Vector3(0,.0124f,0),new(.040f,.001f,.024f));
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 c = p + new Vector3(side * .040f,.0125f,0);
                casing.Box(c,new(.027f,.001f,.028f));
                Vector3 last = c + Vector3.right * .011f;
                for (int i = 1; i <= 16; i++)
                {
                    float a = i * 2 * Mathf.PI / 16;
                    var next = c + new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)) * .011f;
                    reels.Pipe(last,next,.0019f,6);
                    last = next;
                }
            }
            casing.Place(room.objectCentre,"录音带外壳与带窗",paintedIron);
            label.Place(room.objectCentre,"值班标签",linen);
            reels.Place(room.objectCentre,"露出的卷盘",brass);
        }

        void DressFloorChips(RoomShock room, Transform group)
        {
            Vector3 at = room.fitting.position;
            at.y = room.floor + .013f;
            var chips = IndoorNode(group,"掉落灰皮",at);
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            for (int i = 0; i < 6; ++i)
            {
                float a = i * 2.39996f + room.delay * 11;
                var center = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)) * (.10f + .062f * i);
                float r = .026f + .008f * (i % 4);
                int k = v.Count;
                v.Add(center + Vector3.up * .007f);
                uv.Add(new(.5f,.5f));
                for (int j = 0; j < 5; ++j)
                {
                    float h = a + j * (2 * Mathf.PI / 5);
                    var d = new Vector3(Mathf.Cos(h),0,Mathf.Sin(h)) * r * (j % 2 == 0 ? 1 : .74f);
                    d.z *= .64f;
                    v.Add(center + d);
                    uv.Add(new(.5f + d.x * 4,.5f + d.z * 4));
                    tri.Add(k); tri.Add(k + 1 + (j + 1) % 5); tri.Add(k + 1 + j);
                }
            }
            PlaceIndoorMesh(chips,"断面翻卷的漆片",v,uv,tri,plaster);
            chips.gameObject.SetActive(false);
            room.fallenPaint = chips;
        }

        static void PlaceIndoorMesh(Transform parent, string label, List<Vector3> points, List<Vector2> uv,
            List<int> triangles, Material finish)
        {
            var mesh = new Mesh {name = label};
            mesh.SetVertices(points);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.UploadMeshData(true);
            parent.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            parent.gameObject.AddComponent<MeshRenderer>().sharedMaterial = finish;
        }
    }
}

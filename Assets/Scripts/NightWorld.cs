using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AfterHours
{
    internal sealed partial class NightWorld
    {
        internal sealed class Door
        {
            internal string Name;
            // Leaf is the closed passage collider. The dressed panel stays visible on its hinge.
            internal GameObject Leaf;
            internal readonly GameObject Panel;
            readonly Transform hinge;
            readonly Quaternion shutRotation;
            readonly float swing;
            readonly Collider panelCollider;
            readonly NightGame game;
            internal NightTarget UseTarget;
            Vector3 grip;
            Coroutine movement;
            float progress;
            internal Vector3 Position, Inward;
            internal bool Fire;
            internal NightKeyDoors.LockSpec? Key;

            internal Door(NightGame game, GameObject panel, GameObject passage, Transform hinge, float swing)
            {
                this.game = game;
                Panel = panel;
                Leaf = passage;
                this.hinge = hinge;
                this.swing = swing;
                shutRotation = hinge.localRotation;
                panelCollider = panel.GetComponent<Collider>();
                panelCollider.enabled = false;
            }

            internal void BindHandle(NightTarget target, Vector3 handle)
            {
                UseTarget = target;
                grip = hinge.InverseTransformPoint(handle);
                UseTarget.HandPoint = handle;
            }

            internal void SetOpen(bool open, bool snap = false)
            {
                if (!snap && open == !Leaf.activeSelf) return;
                if (movement != null) { game.StopCoroutine(movement); movement = null; }
                Leaf.SetActive(!open);
                if (!Fire && UseTarget != null) UseTarget.Label = (open ? "关门 · " : "推门 · ") + Name;
                panelCollider.enabled = false;
                if (snap)
                {
                    Pose(open ? 1f : 0f);
                    panelCollider.enabled = open;
                }
                else movement = game.StartCoroutine(SwingTo(open));
            }

            System.Collections.IEnumerator SwingTo(bool open)
            {
                float to = open ? 1f : 0f;
                while (progress != to)
                {
                    yield return null;
                    Pose(Mathf.MoveTowards(progress, to, Time.deltaTime / .4f));
                }
                // Moving hardware must not shove an actor through a wall; the parked leaf is solid.
                panelCollider.enabled = open;
                movement = null;
            }

            void Pose(float at)
            {
                progress = at;
                hinge.localRotation = shutRotation * Quaternion.Euler(0, Mathf.SmoothStep(0, swing, at), 0);
                if (UseTarget != null)
                {
                    Vector3 hand = hinge.TransformPoint(grip);
                    UseTarget.HandPoint = hand;
                    UseTarget.Position = at == 0 ? Position + Vector3.up * 1.08f : hand;
                }
            }
        }

        internal static readonly Vector3 FireDoorPosition = new(14, -3.6f, 10);
        internal readonly List<Door> Doors=new();
        internal GameObject Crate, Rescue;
        readonly List<(string id,GameObject model)> pickups=new();
        internal GameObject HeavyPickup(NightItemId? item) => item switch
        {
            NightItemId.BrineSample => sampleBox,
            NightItemId.Counterweight => haulCase,
            _ => null
        };

        readonly List<Bounds> buildingInteriors = new();
        readonly NightGame game;
        readonly Material brass, olive;
        Material wood, red;
        Material ceiling;
        readonly Transform root;
        NightWetReflections water;
        Font signFont;
        Material signInk;
        internal NightWorld(NightGame game)
        {
            this.game=game;
            root=new GameObject("First night runtime").transform;
            brass=Material(new Color(.55f,.36f,.12f));
            olive=Material(new Color(.30f,.43f,.28f));
            signFont=Resources.Load<Font>("Typeface/AfterHours");
            signInk=new Material(Resources.Load<Shader>("DepthLabel"));
            RefreshSignAtlas(signFont);
            Font.textureRebuilt+=RefreshSignAtlas;
        }

        static Material Material(Color color) => new(Shader.Find("Standard")) { color=color };
        GameObject Box(string name,Vector3 p,Vector3 scale,Material surface,Transform parent=null)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name=name;
            go.transform.SetParent(parent?parent:root);
            go.transform.position=p;
            go.transform.localScale=scale;
            go.GetComponent<Renderer>().sharedMaterial=surface;
            return go;
        }

        void RegisterInterior(Rect plan, float floor, float ceilingY)
        {
            // A controller at rest can sit just below the authored floor.
            float bottom = floor - .12f;
            buildingInteriors.Add(new Bounds(new(plan.center.x,(bottom+ceilingY)*.5f,plan.center.y),
                new(plan.width,ceilingY-bottom,plan.height)));
        }

        internal bool IsInsideBuilding(Vector3 feet)
        {
            foreach (var bounds in buildingInteriors)
                if (bounds.Contains(feet)) return true;
            if (!NightAnnexLayout.Ramp.Contains(new Vector2(feet.x,feet.z))) return false;
            float ramp = NightAnnexLayout.RampHeight(feet.z);
            return feet.y >= ramp-.12f && feet.y <= ramp+AnnexCeiling;
        }

        internal void Build()
        {
            float basement = FloorRoutes.LevelHeight(-1);
            float top = NightAnnexLayout.Upper + RingWallHeight;
            RegisterInterior(NightAtlas.Building, basement, top);
            RegisterInterior(NightMainRing.Footprint, basement, top);
            RegisterInterior(NightMainRing.BasementConnector, basement, basement+RingWallHeight);
            RegisterInterior(NightAnnexLayout.Footprint, NightAnnexLayout.Lower, NightAnnexLayout.Upper+AnnexCeiling);
            RegisterInterior(NightAnnexLayout.Bridge, NightAnnexLayout.Lower, NightAnnexLayout.Upper+AnnexCeiling);
            atmosphere = NightAtmosphere.Create(root);
            Lighting();
            CreateSurfaces();
            foreach(Transform floor in GameObject.Find("浴场").transform)
            {
                var serviceStair = floor.Find("西北勤务梯段");
                var lobbyStair = floor.Find("东南前厅梯段");
                FinishStairwell(serviceStair, 1);
                FinishStairwell(lobbyStair, -1);
                var hall=floor.Find("横廊");
                AddCeiling(hall,floor.name.StartsWith("3F"));
                if(hall)CorridorLighting(hall.position.y+.10f);
                foreach(Transform room in floor)
                {
                    Transform slab=room.Find("地坪");
                    if (!slab)continue;
                    var p=slab.position;
                    AddCeiling(slab,floor.name.StartsWith("3F"));
                    float y=p.y+.1f;
                    var entry=new Vector3(p.x,y,p.z>12?14:10);
                    if (!new HashSet<string>{"门厅","茶座","大浴池","更衣室","沙发厅"}.Contains(room.name))
                        AddDoor(room.name,entry);
                    LabelRoom(room.name,entry,p.z>12);
                    InteriorLight(new Vector3(p.x,y+3.16f,p.z),room.name);
                    RoomAir(room.name,slab);
                }
                if(hall)HallAir(hall);
                StairAir(serviceStair);
                StairAir(lobbyStair);
            }
            BuildMainRing();
            DressAnnex();
            SkinArchitecture();
            ExitSigns();
            AddDoor("地下防火门",FireDoorPosition,true);
            foreach (int x in new[]{0,25,52,78,102,129,153,164})
            {
                var p=new Vector3(x == 0 ? 4.15f : x,0,-14);
                Box("路灯杆",p+Vector3.up*2.2f,new Vector3(.13f,4.4f,.13f),wood);
                Box("路灯灯罩",p+new Vector3(0,4.4f,-.28f),new Vector3(.3f,.16f,.8f),brass);
                var lens=Box("路灯灯泡罩",p+new Vector3(0,4.31f,-.38f),new Vector3(.22f,.03f,.5f),StreetLens());
                lens.GetComponent<Collider>().enabled=false;
                Fixture(p+new Vector3(0,4.19f,-.55f),new Vector3(0,-1,-.33f),
                    new Color(.96f,.81f,.62f),2.35f,14,115,.0045f);
            }
            Box("卡座背板",new Vector3(-10,0.55f,5.1f),new Vector3(4,.98f,.2f),wood);
            Box("卡座座面",new Vector3(-10,.37f,4.6f),new Vector3(4,.14f,.86f),wood);
            Box("床单内侧",-Vector3.right*15+new Vector3(0,1.28f,19.5f),new Vector3(3.6f,2.18f,.07f),wood);
            // Guardrails bound the outside balconies. The departure edge stays clear.
            Box("二楼露台护栏",new Vector3(10,4.02f,28.50f),new Vector3(5.4f,.8f,.12f),wood);
            Box("露台左护栏",new Vector3(7.25f,4.02f,26.25f),new Vector3(.12f,.8f,4.4f),wood);
            Box("露台右护栏",new Vector3(12.75f,4.02f,26.25f),new Vector3(.12f,.8f,4.4f),wood);
            Crate=Box("支援补给箱",Vector3.zero,new Vector3(.92f,.54f,.64f),olive);
            Crate.SetActive(false);
            PlaceDeskPhotograph();
            Pickup("receipt",new Vector3(9,.947f,3.74f),new Vector3(.26f,.014f,.22f),brass);
            Pickup("motor",new Vector3(-14,-2.325f,4.46f),new Vector3(.19f,.13f,.18f),brass);
            Pickup("seal",new Vector3(8,4.682f,4.18f),new Vector3(.13f,.10f,.12f),brass);
            Pickup("cell-reception",new Vector3(10,.985f,3.71f),new Vector3(.12f,.09f,.11f),olive);
            Pickup("cell-storage",new Vector3(-2,-2.544f,4.66f),new Vector3(.12f,.10f,.11f),olive);
            Pickup("cell-staff",new Vector3(-9,8.125f,18),new Vector3(.12f,.09f,.11f),olive);
            Pickup("cell-parking",new Vector3(49,.051f,4.8f),new Vector3(.12f,.09f,.11f),olive);
            Rescue=new GameObject("救援车");
            Rescue.transform.SetParent(root);
            Box("车身",new Vector3(160,-.45f,-20)+Vector3.up*1.25f,new Vector3(5,1.48f,2.1f),olive,Rescue.transform);
            Box("车厢",new Vector3(159.7f,1.78f,-20),new Vector3(3.1f,.7f,2.05f),wood,Rescue.transform);
            var rubber = Material(new Color(.095f,.09f,.082f));
            foreach(float x in new[]{158.5f,161.5f})
            foreach(float z in new[]{-19f,-21f})
                Box("轮胎",new Vector3(x,.32f,z),new Vector3(.72f,.64f,.23f),rubber,Rescue.transform);
            Box("车顶警示灯",new Vector3(161.0f,2.22f,-20),new Vector3(.82f,.19f,.3f),red,Rescue.transform);
            Rescue.SetActive(false);
            DressRooms();
            DressDetentionRooms();
            BoundTheStreet();
            DressRoute();
            DressStreetDistrict();
            DressStreetRelay();
            DressStreetRooms();
            DressRiverWard();
            DressShiftTrail();
            DressReturnWing();
            DressBrineStation();
            DressBrineMill();
            DressIndoorResponse();
            DressBrineStreetDamage();
            DressDispatch();
            DressReturnLines();
            DressAnnexEquipment();
            DressNightEvents();
            DressPursuitRoutes();
            DressHideSpots();
            RefinishFurniture();
            FinishTrim();
            game.Player.AttachHeldTorch(HeldFlashlight());
            atmosphere.FollowTorch(game.Player.Eyes,game.Player.Beam);
            Physics.SyncTransforms();
            atmosphere.CaptureLampOcclusion();
            root.gameObject.AddComponent<NightIndirectLight>().Capture(root);
        }

        void AddCeiling(Transform slab,bool topFloor)
        {
            if(!slab)return;
            var dimensions=slab.localScale;
            var width=new Vector3(dimensions.x,.042f,dimensions.z);
            var cover=Box("抹灰顶面",slab.position-Vector3.up*.129f,width,ceiling);
            cover.GetComponent<Collider>().enabled=false;
            Surface(cover,ceiling,2.5f);
            if(topFloor)
            {
                var roof=Box("屋顶",slab.position+Vector3.up*3.51f,width,ceiling);
                Surface(roof,ceiling,2.5f);
            }
        }

        void LabelRoom(string name,Vector3 entry,bool north)
        {
            float side=north?-1:1;
            Vector3 center=entry+new Vector3(0,2.66f,side*.095f);
            var sign=Box("门牌",center,new Vector3(1.04f,.18f,.035f),wood);
            sign.GetComponent<Collider>().enabled=false;
            var caption=new GameObject(name).AddComponent<TextMesh>();
            caption.transform.SetParent(root);
            caption.transform.position=center+Vector3.forward*side*.022f;
            caption.transform.rotation=Quaternion.Euler(0,north?0:180,0);
            caption.anchor=TextAnchor.MiddleCenter;
            caption.alignment=TextAlignment.Center;
            caption.font=signFont;
            caption.fontSize=42;
            caption.characterSize=.095f;
            caption.color=new Color(.82f,.78f,.66f);
            caption.text=name;
            var renderer=caption.GetComponent<Renderer>();
            renderer.sharedMaterial=signInk;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            FitLetters(caption,.85f,.117f);
        }

        void RefreshSignAtlas(Font font)
        {
            if(font==signFont)signInk.mainTexture=font.material.mainTexture;
        }

        internal void Dispose()
        {
            Font.textureRebuilt-=RefreshSignAtlas;
            ReleaseEastGallery();
            ReleaseLanding();
            DisposeBrineStreetDamage();
            if(feedInk) Object.Destroy(feedInk);
            if(gridAmber) Object.Destroy(gridAmber);
            if(gridJade) Object.Destroy(gridJade);
            if (nightSky && RenderSettings.skybox == nightSky) RenderSettings.skybox = null;
            if (nightSky) Object.Destroy(nightSky);
        }

        void AddDoor(string name, Vector3 p, bool fire = false, Vector3? sideInward = null,
            NightKeyDoors.LockSpec? key = null)
        {
            key ??= NightKeyDoors.Find(name, p.y);
            Quaternion rotation = sideInward.HasValue ? Quaternion.Euler(0, 90, 0) : Quaternion.identity;
            var leaf=Box(name+" 门",p+new Vector3(0,1.21f,0),new Vector3(fire?1.91f:1.36f,2.42f,.10f),fire?red:wood);
            leaf.transform.rotation = rotation;
            Surface(leaf,fire?red:wood,1.25f,grainUp:!fire);
            leaf.layer=FloorRoutes.DoorLayer;
            DressDoorPanels(leaf, p, rotation, fire);
            DoorSurround(p,!sideInward.HasValue,fire ? .955f : .68f,2.42f,.128f,fire?steel:wood);
            foreach(float direction in new[]{-1f,1f})
            {
                var handle=Box("门把",p+rotation*new Vector3(.44f,1.10f,.073f*direction),new Vector3(.135f,.055f,.092f),brass);
                handle.transform.rotation = rotation;
                handle.transform.SetParent(leaf.transform,true);
                handle.GetComponent<Collider>().enabled=false;
            }
            var inward = sideInward ?? (p.z > 12 ? Vector3.forward : Vector3.back);
            var hinge = new GameObject(name+" 门铰").transform;
            hinge.SetParent(root, false);
            hinge.SetPositionAndRotation(p + rotation * Vector3.left * (leaf.transform.localScale.x * .5f) + inward * .05f, rotation);
            var passage = new GameObject(name+" 门槛碰撞");
            passage.layer = FloorRoutes.DoorLayer;
            passage.transform.SetParent(root, false);
            passage.transform.SetPositionAndRotation(leaf.transform.position, rotation);
            passage.transform.localScale = leaf.transform.localScale;
            passage.AddComponent<BoxCollider>();
            leaf.transform.SetParent(hinge, true);
            float swing = Vector3.Dot(rotation * Vector3.back, inward) > 0 ? 92f : -92f;
            var door = new Door(game, leaf, passage, hinge, swing) {
                Name=name, Position=p, Fire=fire, Key=key, Inward=inward
            };
            Doors.Add(door);
            Vector3 target = p + Vector3.up * 1.08f;
            var use = game.Target(target,fire?"推开地下防火门":"推门 · "+name,0,()=>game.ToggleDoor(door),
                () => (!fire || !game.State.firstFireDoor) && !NightDetention.Locks(name, game.State) &&
                      !game.KeyDoorLocked(door), motion: NightHandAction.Push);
            door.BindHandle(use, p + rotation * new Vector3(fire ? .63f : .44f, 1.10f, 0) - inward * .11f);
            if (key is not { } spec) return;
            DressKeyDoor(door, spec, target, rotation);
            if (sideInward.HasValue) return;
            DressRoomKey(spec);
            if (spec.SideDoor is { } sideDoor)
                AddDoor(name + "侧门", sideDoor, sideInward: Vector3.right, key: spec);
        }

        void PlaceDeskPhotograph()
        {
            FlatPrint("值班台绿胶板", new(9, .944f, 3.5f), new(2.35f, .75f), 0, "NightDesk", .28f);
            var position = NightGame.LostPhotoPosition;
            var backing = Box("前台招领照", position, new(.32f, .006f, .23f), Material(new Color(.82f, .77f, .62f)));
            backing.GetComponent<Collider>().enabled = false;
            backing.transform.rotation = Quaternion.Euler(0, -12, 0);
            var photo = FlatPrint("小布鞋相纸", position + Vector3.up * .004f, new(.294f, .196f), -12, "Items/LostPair", .37f);
            photo.SetParent(backing.transform, true);
            pickups.Add((NightGame.LostPhotoId, backing));
        }

        Transform FlatPrint(string label, Vector3 at, Vector2 size, float yaw, string texture, float gloss)
        {
            var print = GameObject.CreatePrimitive(PrimitiveType.Quad);
            print.name = label;
            print.GetComponent<Collider>().enabled = false;
            print.transform.SetParent(root, false);
            print.transform.SetPositionAndRotation(at, Quaternion.Euler(90, yaw, 0));
            print.transform.localScale = new(size.x, size.y, 1);
            var finish = Material(Color.white);
            finish.mainTexture = Resources.Load<Texture2D>("Interface/" + texture);
            finish.SetFloat("_Glossiness", gloss);
            var face = print.GetComponent<Renderer>();
            face.sharedMaterial = finish;
            face.shadowCastingMode = ShadowCastingMode.Off;
            return print.transform;
        }

        void Pickup(string id,Vector3 point,Vector3 scale, Material mat)
        {
            var o=Box(id,point,scale,mat);
            o.GetComponent<Collider>().enabled=false;
            pickups.Add((id,o));
        }

        internal void AnimateArrival()
        {
            NightState s=game.State;
            bool descend=!s.dropTaken&&s.dropTime>=0&&s.dropTime<5;
            Crate.SetActive(descend);
            if(descend)Crate.transform.position=DropPoint(s)+Vector3.up*(s.dropTime*1.25f-.22f);
            bool arriving=s.rescueTime>=0&&s.rescueTime<7;
            Rescue.SetActive(arriving);
            if(arriving)
            {
                Rescue.transform.position=Vector3.right*(s.rescueTime*3.0f);
                foreach(var part in Rescue.GetComponentsInChildren<Collider>())part.enabled=s.rescueTime==0;
            }
        }

        NightState doorState;
        internal void Refresh()
        {
            NightState s=game.State;
            bool restored = !ReferenceEquals(doorState, s);
            doorState = s;
            SetNightLighting(s.night);
            foreach (var door in Doors)
            {
                bool open=door.Fire?s.firstFireDoor:s.openDoors.Contains(door.Name);
                bool detained = NightDetention.Locks(door.Name, s);
                door.SetOpen(open && !detained, restored || detained);
            }
            RefreshDispatch();
            RefreshReturnLines();
            RefreshDetentionRooms();
            RefreshNightEvents();
            RefreshAnnexEquipment();
            SetPowerLighting(s.power);
            foreach(var (id,model) in pickups)model.SetActive(id=="torch"?!s.torch:!s.collected.Contains(id) && NightShiftTrail.KeyAvailable(s,id));
            if (seatedRelayFuse) seatedRelayFuse.SetActive(s.collected.Contains(NightStreetRelay.SeatedId));
            RefreshShiftCabinet(s);
            RefreshReturnWing(s);
            RefreshBrineStation(s.brine);
            AnimateArrival();
        }

        internal static Vector3 DropPoint(NightState s) => s.rearDrop?new(-9,.5f,30):new(56,.5f,5.5f);
    }
}

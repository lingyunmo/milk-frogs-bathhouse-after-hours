using UnityEngine;

namespace AfterHours
{
    internal sealed partial class NightWorld
    {
        GameObject sampleBox, seatedSample, floodGate;
        NightBrineDoorMotion coldShutter;
        readonly TextMesh[] brineMarks=new TextMesh[4];
        readonly GameObject[] wheelAlarms = new GameObject[2];
        int litWheel=-1, etchedWheel=-1;

        internal void BriefBrineWheels(int lane)
        {
            if(litWheel==lane) return;
            litWheel=lane;
            for(int i=0;i<wheelAlarms.Length;i++)
                if(wheelAlarms[i]) wheelAlarms[i].SetActive(lane==i*2);
        }

        void DressBrineStation()
        {
            DressBrineInquiry();
            DressBrineFeed();
            for(int i=0;i<brineMarks.Length;i++)
                brineMarks[i]=WallSign(BrineRoute.Rubbing(i,0),BrineRoute.Marks[i].Point,0,new(1.60f,.37f),.14f);
            var room=StreetRoomShell(("冷样保管间",BrineRoute.Room),268,271,false,brick,tiles);
            Box("砌封的旧后门",new(271,1.2f,18),new(1.98f,2.42f,.23f),brick,room);
            BuildColdShutter(room);
            WallSign("旧线　井 → 河",BrineRoute.Dial,0,new(1.20f,.33f),.13f);
            StreetRoomProp(room,"metal_office_desk","取样台",new(270,.025f,15.4f),new(2.4f,.82f,1),0);
            StreetRoomProp(room,"worn_metal_rack","封存架",new(264.4f,.03f,15.6f),new(2.8f,1.85f,.54f),90);
            StreetRoomProp(room,"painted_wooden_chair_02","放着交运簿的木椅",new(268.45f,.03f,15.75f),new(.65f,.90f,.54f),5);
            Box("卷起书角的交运簿",new(268.45f,.58f,15.73f),new(.37f,.045f,.27f),wood,room);
            StreetRoomProp(room,"tool_cart","值守推车",new(272.7f,.025f,13.6f),new(.95f,.84f,.60f),12);
            StreetRoomLight(room,new(269.6f,2.65f,15.9f),new(.05f,-1,-.2f),new(.54f,.86f,.84f),2.5f);
            WallSign("试验核聚变样芯　／　封存",new(270,1.76f,17.81f),0,new(2.18f,.36f),.14f);
            var caseRoot = NightFieldGear.CreateCase(room);
            caseRoot.name = "交运匣与样芯";
            caseRoot.position = BrineRoute.Sample - Vector3.up * .085f;
            caseRoot.localScale = Vector3.one * 2f;
            sampleBox = caseRoot.gameObject;

            var yard=new GameObject("堤岸隔离闸").transform;
            yard.SetParent(root,false);
            DressBackwashDrain(yard);
            StreetRoomSurface(yard,"值守台",new(273,.48f,-30.5f),new(.9f,.96f,.86f),steel,1.1f);
            Box("封样座",BrineRoute.Socket,new(.49f,.10f,.41f),brass,yard);
            seatedSample = NightFieldGear.CreateCase(yard).gameObject;
            seatedSample.transform.localScale = caseRoot.localScale;
            seatedSample.name = "接入底座的交运匣";
            seatedSample.transform.position = BrineRoute.Socket + Vector3.up * .145f;
            seatedSample.SetActive(false);
            WallSign("隔离闸　／　东廊 →",new(274,1.85f,-34.25f),180,new(2.05f,.36f),.15f);
            Box("搪瓷路标柱",new(274,.90f,-34.32f),new(.12f,1.85f,.12f),paintedIron,yard);
            for(int i=0;i<3;i++)
            {
                var at=BrineRoute.Mouth(i);
                Box("来水暗孔",at+new Vector3(-.16f,1.06f,0),new(.24f,2.12f,1.94f),paintedIron,yard);
                var ribs=Trim(at,steel);
                ribs.Pipe(at+new Vector3(0,.06f,-.95f),at+new Vector3(0,2.15f,-.95f),.086f);
                ribs.Pipe(at+new Vector3(0,2.15f,-.95f),at+new Vector3(0,2.15f,.94f),.086f);
            }
            StreetRoomSurface(yard,"湿沥青防滑层",new(261.7f,.001f,-30.8f),new(30,.038f,8.7f),asphalt,2.15f,true);
            for(int lane=0;lane<3;lane++)
            {
                var at=BrineRoute.Mouth(lane);
                var edge=Trim(at,steel);
                for(int j=0;j<8;j++)
                    edge.Box(new(at.x+j*.19f,.047f,at.z),new(.072f,.04f,1.72f));
            }
            StreetRoomProp(yard,"portable_generator","报废的岸电箱",new(245,.025f,-32.6f),new(2.54f,1.65f,1.65f),90);
            StreetRoomProp(yard,"worn_metal_rack","沿堤的旧检修架",new(256,.035f,-35.1f),new(3.9f,1.68f,.55f),0);
            StreetRoomProp(yard,"tool_cart","撤班后留下的推车",new(263,.04f,-26.45f),new(1.1f,.90f,.58f),-16);
            Box("南线搪瓷牌托",new(268.4f,.78f,-35.04f),new(.06f,1.55f,.06f),steel,yard);
            Box("北线搪瓷牌托",new(268.4f,.78f,-26.97f),new(.06f,1.55f,.06f),steel,yard);
            WallSign("南回水",new(268.4f,1.54f,-34.97f),180,new(.76f,.22f),.11f);
            WallSign("北回水",new(268.4f,1.54f,-27.04f),0,new(.76f,.22f),.11f);
            Fixture(new(274.5f,3.4f,-34),new(-1,-.27f,.2f),new(.60f,.85f,.81f),2.2f,22,74,.00010f);
            Fixture(new(248.7f,3.8f,-34.3f),new(1,-.24f,.26f),new(.92f,.51f,.32f),2.1f,18,68,.00012f);
            var amber=Material(new Color(.90f,.38f,.07f));
            amber.EnableKeyword("_EMISSION"); amber.SetColor("_EmissionColor",new Color(1.9f,.62f,.09f));
            for(int side=0;side<2;side++)
            {
                var at=BrineRoute.Handwheel(side);
                var lampAt=at+new Vector3(0,.82f,side==0?-.32f:.32f);
                var cast=Trim(lampAt,paintedIron);
                cast.Box(lampAt-Vector3.up*.10f,new(.20f,.055f,.19f));
                cast.Box(lampAt+Vector3.up*.10f,new(.16f,.025f,.15f));
                for(int rib=0;rib<4;rib++)
                {
                    var corner=Quaternion.Euler(0,45f+90f*rib,0)*Vector3.right*.088f;
                    cast.Pipe(lampAt+corner-Vector3.up*.092f,lampAt+corner+Vector3.up*.096f,.009f);
                }
                var alarm=Shape("回水闸警灯",PrimitiveType.Sphere,lampAt,new(.14f,.17f,.14f),amber,Vector3.zero);
                alarm.GetComponent<Collider>().enabled=false;
                var halo=alarm.AddComponent<Light>(); halo.type=LightType.Point;
                halo.color=new Color(1,.48f,.10f); halo.range=4.4f; halo.intensity=2.4f;
                wheelAlarms[side]=alarm; alarm.SetActive(false);
                var metal=Trim(at,paintedIron);
                metal.Pipe(at-Vector3.up*1.04f,at,.095f);
                // Horizontal red handwheel above the riser, visible against the pale kerb.
                Vector3 rim=at+Vector3.up*.035f;
                for(int i=0;i<8;i++)
                {
                    float a=i*Mathf.PI/4,b=a+Mathf.PI/4;
                    Trim(at,red).Pipe(rim+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*.24f,
                        rim+new Vector3(Mathf.Sin(b),0,Mathf.Cos(b))*.24f,.028f);
                }
                metal.Pipe(rim-Vector3.right*.22f,rim+Vector3.right*.22f,.018f);
            }
            var bounds=BrineRoute.Gallery;
            RegisterInterior(bounds,0,2.7f);
            StreetRoomSurface(yard,"泄洪廊顶",new(295,2.8f,-31),new(22.25f,.24f,6.25f),plaster,2.2f);
            foreach(float z in new[]{-34f,-28f})
                StreetRoomSurface(yard,"混凝土侧墙",new(295,1.35f,z),new(22,2.7f,.24f),brick,2.1f);
            DressEastLanding(yard);
            floodGate=Box("隔离卷闸",new(284,1.34f,-31),new(.17f,2.68f,6),paintedIron,yard);
            BuildEastGallery(yard);
            WallSign("泄洪廊",new(283.85f,2.81f,-31),90,new(1.42f,.3f),.16f);
            for(int i=0;i<3;i++)
            {
                float x=286.5f+i*8;
                StreetRoomLight(yard,new(x,2.24f,-32.9f),new(.18f,-1,.28f),new(.45f,.81f,.70f),1.75f,2.66f);
            }
            WallSign("出口",new(305.79f,2.49f,-31),90,new(.66f,.23f),.13f);
        }

        void BuildColdShutter(Transform room)
        {
            var door = Group("保温闸滑架", room, new(268, 0, 9.76f));
            var leaf = Box("保温闸门", new(268, 1.17f, 9.76f), new(1.96f, 2.30f, .14f), paintedIron, door);
            Surface(leaf, paintedIron, .87f);
            foreach (float y in new[] { .32f, 1.91f })
                Decor("保温门加强筋", new(268, y, 9.676f), new(1.78f, .049f, .048f), steel, door);
            foreach (float y in new[] { .97f, 1.30f })
                Decor("推拉把手座", new(268.66f, y, 9.63f), new(.075f, .055f, .15f), steel, door);
            Decor("推拉把手", new(268.66f, 1.135f, 9.557f), new(.045f, .385f, .048f), brass, door);

            // The left bay stands off the masonry. The handle, ribs and door all travel behind its face.
            var cover = Box("保温闸收门仓", new(265.83f, 1.18f, 9.435f), new(2.25f, 2.34f, .09f), paintedIron, room);
            Surface(cover, paintedIron, .95f);
            Decor("收门仓封边", new(264.68f, 1.18f, 9.67f), new(.07f, 2.36f, .54f), steel, room);
            Decor("收门仓仓顶", new(265.82f, 2.37f, 9.67f), new(2.30f, .06f, .54f), steel, room);
            Decor("上承重滑轨", new(266.90f, 2.365f, 9.76f), new(4.46f, .081f, .14f), steel, room);
            Decor("关位止动块", new(269.10f, 2.29f, 9.76f), new(.055f, .15f, .18f), brass, room);
            coldShutter = door.gameObject.AddComponent<NightBrineDoorMotion>();
            coldShutter.Mount(game, Vector3.left * 2.16f, 0f);
        }

        void RefreshBrineStation(BrineRun run)
        {
            RefreshBrineInquiry(run);
            var emerging=run.echoes.Find(e=>e.fromGrate && e.emergence<1.4f);
            TipBackwashGrate(emerging!=null ? emerging.emergence : run.Committed && !run.arming && (run.released>0 || run.wave>0) ? 2f : -1f);
            ShowBrineFeed(run);
            coldShutter.Restore(run, run.stage != BrineStage.Quiet);
            sampleBox.SetActive(run.stage<=BrineStage.Unsealed && !game.HoldingModel(sampleBox));
            seatedSample.SetActive(run.Committed);
            PoseEastGallery(run.gateReleased || run.stage==BrineStage.Clear ? 1 : run.gateLift,
                run.eastSupply || run.stage is BrineStage.Defence or BrineStage.Flight or BrineStage.Clear);
            if(etchedWheel==run.wheel) return;
            etchedWheel=run.wheel;
            for(int i=0;i<brineMarks.Length;i++)
                brineMarks[i].text=BrineRoute.Rubbing(i,run.wheel);
        }
    }
}

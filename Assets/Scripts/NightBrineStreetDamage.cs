using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AfterHours
{
    internal sealed partial class NightWorld
    {
        static readonly Vector3 GaugeJoint = new(204.4f, 2.58f, 7.52f);
        static readonly Vector3 PhotoCase = new(241.86f, 1.63f, 4.64f);
        static readonly Vector3 GateCounter = new(263.8f, 1.85f, -24.7f);
        readonly List<Object> streetDamageResources = new();
        Transform streetDamage, gaugeCollar, gaugeBucket, leakStream, leakPool, photoClip, shutterHinge;
        Material windowSkin, gateLens, poolSkin;
        Light counterLight;
        BrineBrokenPane shopPane;
        float streetPose = float.NaN;

        internal void DressBrineStreetDamage()
        {
            if (streetDamage) return;
            streetDamage = Group("堤街临水铺面", root, Vector3.zero);
            windowSkin = BrineWetMaterial("照相馆旧玻璃", 0);
            DressGaugeDrain();
            DressPhotoCase();
            DressGateCounter();
            PoseBrineStreetDamage(-1);
        }

        Material BrineWetMaterial(string label, int kind)
        {
            var material = new Material(Resources.Load<Shader>("NightBrineStreetDamage")) { name = label };
            material.SetFloat("_Kind", kind);
            material.SetTexture("_Wear", Resources.Load<Texture2D>("Finishes/Service/SteelColor"));
            streetDamageResources.Add(material);
            return material;
        }

        Transform BankProp(Transform parent, string asset, string label, Vector3 feet, Vector3 size, float yaw = 0)
        {
            var prop = Prop(asset, label, feet, size, yaw, false).transform;
            prop.SetParent(parent, true);
            return prop;
        }

        void DressGaugeDrain()
        {
            var at = GaugeJoint;
            var station = Group("水文站南檐排水口", streetDamage, at);
            var pipes = Trim(at, paintedIron);
            pipes.Pipe(at + new Vector3(0,.62f,.06f), at + new Vector3(0,.06f,.06f), .073f);
            pipes.Pipe(at + new Vector3(0,.06f,.06f), at + new Vector3(0,0,-.07f), .078f);
            var bolts = Trim(at, steel);
            bolts.Pipe(at + new Vector3(0,0,-.045f), at + new Vector3(0,0,-.105f), .126f, 20);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3;
                var end = at + new Vector3(.099f*Mathf.Cos(a),.099f*Mathf.Sin(a),-.126f);
                bolts.Pipe(end, end + Vector3.forward*.04f, .017f, 6);
            }
            gaugeCollar = Group("排污管卡箍", station, at + new Vector3(-.107f,.015f,-.118f));
            var collar = new DetailMesh(.4f);
            collar.Pipe(at + new Vector3(0,0,-.102f), at + new Vector3(0,-.105f,-.170f), .107f);
            collar.Box(at + new Vector3(.083f,-.012f,-.13f),new(.073f,.104f,.12f));
            collar.Place(gaugeCollar, "铰链箍带", brass);
            var cap=Shape("水口盲盖",PrimitiveType.Cylinder,at+new Vector3(0,-.018f,-.151f),
                new(.211f,.017f,.211f),steel,new(90,0,0));
            cap.transform.SetParent(gaugeCollar,true);

            var drain = Group("排水格栅", station, new(at.x+.41f,0,at.z-.82f));
            var grate = Trim(drain.position, steel);
            for (int j=0; j<14; j++)
                grate.Box(drain.position + new Vector3((j-6.5f)*.064f,.019f,0),new(.022f,.018f,.35f));
            for(int j=-1; j<=1; j+=2)
                grate.Box(drain.position+new Vector3(0,.018f,j*.192f),new(.96f,.018f,.032f));
            Decor("排水槽暗口", drain.position + Vector3.up*.007f, new(.94f,.009f,.38f), paintedIron, drain);
            gaugeBucket = Group("接在水口下的桶", station, at + new Vector3(-.20f,-2.50f,-.31f));
            BankProp(gaugeBucket,"metal-bucket","镀锌旧水桶",gaugeBucket.position-Vector3.up*.055f,
                new(.40f,.355f,.40f),-32);
            leakStream = Group("断口漏水", station, at + new Vector3(0,-.053f,-.135f));
            BrineStreetMesh(leakStream, "压力分股水流", BrineWetMaterial("漏水折光",1), BrineStreetWater.MakeJet());
            leakPool = Group("沿坡脚流向地漏的水", station, new(at.x,.035f,at.z-.83f));
            poolSkin=BrineWetMaterial("路缘水膜",2);
            BrineStreetMesh(leakPool, "排水口浅水", poolSkin, BrineStreetWater.MakePool());
            DressPipeStand(station);
        }

        void DressPhotoCase()
        {
            Vector3 at = PhotoCase;
            var store = Group("照相馆街面取件橱窗", streetDamage, at);
            var frame = Trim(at, wood);
            frame.Box(at+Vector3.forward*.21f,new(2.17f,1.36f,.13f));
            for(int side=-1;side<=1;side+=2)
            {
                frame.Box(at+new Vector3(side*1.035f,0,.063f),new(.075f,1.28f,.17f));
                frame.Box(at+new Vector3(0,side*.621f,.063f),new(2.10f,.074f,.17f));
            }
            Trim(at, paintedIron).Box(at+new Vector3(0,-.677f,.078f), new(2.26f,.059f,.31f));
            Trim(at, steel).Box(at+new Vector3(0,.704f,.095f), new(2.32f,.046f,.42f));
            var backing = Decor("橱窗背绒", at+Vector3.forward*.136f, new(2.01f,1.20f,.016f), paintedIron,store);
            Surface(backing, paintedIron, .8f);
            PhotoPrint(store,"橱窗里的值夜合影","Interface/FloodWatch",at+new Vector3(-.38f,.018f,.104f),new(.91f,.71f),.026f);
            photoClip = Group("弹开的相纸夹", store, at+new Vector3(.43f,.339f,.091f));
            PhotoPrint(photoClip,"夹在玻璃后的认领相片","Interface/Items/LostPair",
                photoClip.position+new Vector3(0,-.29f,0),new(.53f,.56f),.043f);
            PhotoCaseHardware(store);
            BankProp(store,"industrial_wall_sconce","冲印店檐灯", at+new Vector3(-1.36f,.35f,.12f),new(.20f,.37f,.22f));
            Fixture(at+new Vector3(-1.18f,.47f,-.32f),new Vector3(.85f,-.34f,.34f),
                new Color(.90f,.72f,.48f),1.36f,3.6f,82,.002f);
            var paneRoot = Group("取件橱窗夹丝玻璃", store, at);
            shopPane = new BrineBrokenPane();
            BrineStreetMesh(paneRoot, "玻璃与落地碎片", windowSkin, shopPane.Mesh);
        }

        void DressGateCounter()
        {
            var at = GateCounter;
            var shop = Group("东闸抢修班备件亭",streetDamage,at);
            var posts=Trim(at,paintedIron);
            var counter=Trim(at,wood);
            for(int end=-1;end<=1;end+=2)
            {
                for(int depth=0;depth<2;depth++)
                    posts.Box(at+new Vector3(end*1.28f,-.59f,depth*.98f+.16f),new(.085f,2.53f,.085f));
                posts.Box(at+new Vector3(end*1.278f,.577f,.65f), new(.086f,.09f,1.17f));
                counter.Box(at+new Vector3(end*1.293f,-.45f,.65f),new(.068f,1.99f,.98f));
            }
            counter.Box(at+new Vector3(0,-.45f,1.14f),new(2.6f,2.0f,.064f));
            counter.Box(at+new Vector3(0,-.879f,.39f),new(2.76f,.084f,.91f));
            counter.Box(at+new Vector3(0,-1.38f,.22f),new(2.54f,.91f,.05f));
            posts.Box(at+new Vector3(0,.662f,.53f),new(2.92f,.063f,1.56f));
            posts.Box(at+new Vector3(0,.61f,-.239f),new(2.92f,.102f,.035f));
            var boothHull=shop.gameObject.AddComponent<BoxCollider>();
            boothHull.center=new Vector3(0,-.60f,.64f);
            boothHull.size=new Vector3(2.58f,2.45f,.98f);
            // The shutter is hung from the right guide; it falls about the surviving hinge.
            shutterHinge=Group("备件亭卷帘吊耳",shop,at+new Vector3(1.13f,.42f,.04f));
            var curtain=Group("备件窗咬口钢帘",shutterHinge,at+new Vector3(0,.503f,-.061f));
            var blade=new Material(steel) {name="淋雨褪色的橄榄钢板",color=new Color(.31f,.37f,.32f)};
            var edge=new Material(steel) {name="磨蚀的卷边",color=new Color(.49f,.46f,.40f)};
            streetDamageResources.Add(blade);
            streetDamageResources.Add(edge);
            BrineStreetMesh(curtain,"东闸卷帘叶片",blade,BrineRolledShutter.Make());
            var curtainSkin=curtain.GetComponent<MeshRenderer>();
            curtainSkin.sharedMaterials=new[]{blade,edge};
            curtainSkin.receiveShadows=true;
            curtainSkin.shadowCastingMode=ShadowCastingMode.TwoSided;
            var head=Trim(at,steel);
            head.Pipe(at+new Vector3(-1.25f,.557f,-.028f),at+new Vector3(1.25f,.557f,-.028f),.075f,16);
            for(int rail=-1;rail<=1;rail+=2)
                head.Box(at+new Vector3(rail*1.233f,-.032f,.002f),new(.048f,1.16f,.069f));
            var hem=new DetailMesh(.42f);
            hem.Pipe(curtain.position+new Vector3(-.65f,-.904f,-.015f),
                curtain.position+new Vector3(1.21f,-.904f,-.015f),.021f,9);
            hem.Pipe(curtain.position+new Vector3(-1.20f,-.90f,-.015f),
                curtain.position+new Vector3(-.99f,-.91f,-.05f),.021f,9);
            hem.Place(curtain,"脱扣的底梁",edge);
            BankProp(shop,"metal_toolbox","借还口工具箱",at+new Vector3(.74f,-.834f,.42f),new(.43f,.22f,.25f),-12);
            BankProp(shop,"industrial_wall_sconce","抢修班值守灯",at+new Vector3(-1.23f,.27f,.036f),
                new(.21f,.29f,.24f));
            Vector3 lampPos=at+new Vector3(-1.23f,.392f,-.086f);
            gateLens=Material(new Color(.72f,.66f,.43f));
            gateLens.EnableKeyword("_EMISSION");
            streetDamageResources.Add(gateLens);
            Decor("值守灯磨砂灯罩",lampPos,new(.089f,.114f,.045f),gateLens,shop);
            counterLight=Group("抢修班应急照明",shop,lampPos+new Vector3(.17f,-.08f,-.28f)).gameObject.AddComponent<Light>();
            counterLight.range=3.8f;
            counterLight.shadows=LightShadows.None;
        }

        void BrineStreetMesh(Transform node,string label,Material surface,Mesh mesh)
        {
            mesh.name=label;
            node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=node.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=surface;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            streetDamageResources.Add(mesh);
        }

        static float BrineStreetArrival(Vector3 site)
        {
            Vector3 delta=site-NightBrineBlast.Source;
            return (new Vector2(delta.x,delta.z).magnitude-2f)/NightBrineBlast.PressureSpeed;
        }

        internal void PoseBrineStreetDamage(float incidentAge)
        {
            if (!streetDamage) return;
            float age=Mathf.Clamp(incidentAge,-1,12);
            if(age==streetPose) return;
            streetPose=age;
            float gauge=age-BrineStreetArrival(GaugeJoint);
            float leak=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,.58f,gauge));
            float tail=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.8f,4.4f,gauge));
            gaugeCollar.localRotation=Quaternion.Euler(5f*leak,91f*leak,-9f*leak);
            float bucket = Mathf.Clamp01((gauge-.53f)/.86f);
            gaugeBucket.localRotation=Quaternion.Euler(0,0,Mathf.Sin(bucket*Mathf.PI)*-28f+bucket*4f);
            gaugeBucket.position=GaugeJoint+new Vector3(-.20f-.19f*bucket,-2.50f+(Mathf.Sin(bucket*Mathf.PI)*.035f),-.31f-.095f*bucket);
            leakStream.gameObject.SetActive(leak>0);
            leakStream.localScale=new Vector3(1-.32f*tail,leak,leak*(1-.28f*tail));
            leakPool.gameObject.SetActive(leak>0);
            float flood=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,3.2f,gauge));
            leakPool.localScale=new Vector3(flood,1,flood);
            bool striking=leak>.996f;
            splashFoot.gameObject.SetActive(striking);
            var landing=leakStream.TransformPoint(BrineStreetWater.JetLanding);
            splashFoot.position=new(landing.x,.039f,landing.z);
            jointPaving.SetVector("_WetSourceA",new Vector4(landing.x,landing.z,1.27f*flood,.66f*flood));
            if(flood>.025f)
            {
                var point=leakPool.InverseTransformPoint(landing);
                poolSkin.SetVector("_ImpactUV",new Vector4(point.x,point.z,0,0));
            }

            float photo=age-BrineStreetArrival(PhotoCase);
            float fracture=Mathf.InverseLerp(.09f,.14f,photo);
            windowSkin.SetFloat("_Cracked",fracture);
            shopPane.Pose(photo);
            float loose=Mathf.Max(0,photo-.27f);
            photoClip.localRotation=Quaternion.Euler(0,0,loose>0?13*(1-Mathf.Exp(-4*loose))+26*Mathf.Sin(7*loose)*Mathf.Exp(-1.9f*loose):0);

            float gate=age-BrineStreetArrival(GateCounter);
            float drop=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.28f,.76f,gate));
            float impact=Mathf.Max(0,gate-.76f);
            float rebound=impact>0?Mathf.Sin(17*impact)*Mathf.Exp(-5*impact):0;
            float shake=(gate>.13f&&gate<.52f)?Mathf.Sin((gate-.13f)*54)*(1-drop):0;
            shutterHinge.localRotation=Quaternion.Euler(-5.5f*drop+3f*rebound,0,13.5f*drop+1.1f*shake-3.8f*rebound);
            bool emergency=gate>.19f;
            float power=!emergency?1:(gate<.46f||gate>.54f&&gate<.72f?.02f:.83f);
            counterLight.color=emergency?new Color(1,.31f,.075f):new Color(.96f,.81f,.60f);
            counterLight.intensity=1.07f*power;
            gateLens.SetColor("_EmissionColor",counterLight.color*(power*1.42f));
        }

        internal void DisposeBrineStreetDamage()
        {
            foreach(Object asset in streetDamageResources) if(asset) Object.Destroy(asset);
            streetDamageResources.Clear();
        }
    }
}

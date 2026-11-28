using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AfterHours
{
    internal sealed partial class NightWorld
    {
        internal static readonly Vector3 HatchHinge = new(305.92f,.032f,-31.82f);
        static readonly Vector3 CrewPrint = new(306.21f,1.53f,-32.67f);
        Transform eastLeaf, panicBar;
        BoxCollider eastSeal;
        AudioSource eastThresholdVoice, quayAir;
        AudioClip latchTake, knockTake;
        Material crewPaper;
        Mesh capCrown,capPeak;
        float lastHatch=-1, lastBar=-1;

        void DressEastLanding(Transform yard)
        {
            DressEastForeshore(yard);
            DressRollCallPost(yard);
            // The gallery ends at an actual opening in the cross wall.
            foreach(float side in new[]{-1f,1f})
                StreetRoomSurface(yard,"闸口墙垛",new(306,1.35f,-31+side*1.96f),new(.28f,2.70f,2.08f),brick,1.9f);
            StreetRoomSurface(yard,"过梁",new(306,2.52f,-31),new(.34f,.36f,2.04f),plaster,1.5f);
            var frame=Trim(HatchHinge,steel);
            foreach(float z in new[]{-31.88f,-30.12f})
                frame.Box(new(305.95f,1.18f,z),new(.21f,2.36f,.077f));
            frame.Box(new(305.95f,2.315f,-31),new(.23f,.09f,1.82f));
            eastLeaf=Group("东闸逃生门扇",yard,HatchHinge);
            var shell=new DetailMesh(.83f);
            void Skin(float y,float z,float h,float w) =>
                shell.Box(HatchHinge+new Vector3(0,y,z),new(.089f,h,w));
            // Four plates around an open wired light. The opposite room is visible through it.
            Skin(.69f,.82f,1.38f,1.64f); Skin(2.042f,.82f,.449f,1.64f);
            Skin(1.598f,.3275f,.438f,.655f); Skin(1.598f,1.4025f,.438f,.475f);
            shell.Place(eastLeaf,"带观察孔的压花钢板",paintedIron);
            var edge=new DetailMesh(.42f);
            foreach(float side in new[]{-.058f,.058f})
            {
                foreach(float z in new[]{.651f,1.17f})
                    edge.Box(HatchHinge+new Vector3(side,1.60f,z),new(.044f,.49f,.036f));
                foreach(float y in new[]{1.375f,1.835f})
                    edge.Box(HatchHinge+new Vector3(side,y,.91f),new(.044f,.037f,.552f));
            }
            for(int i=0;i<7;i++)
            {
                float z=.69f+i*.073f;
                edge.Pipe(HatchHinge+new Vector3(.006f,1.403f,z),HatchHinge+new Vector3(.006f,1.805f,z),.0028f,5);
            }
            for(int i=0;i<5;i++)
            {
                float y=1.443f+i*.078f;
                edge.Pipe(HatchHinge+new Vector3(.011f,y,.674f),HatchHinge+new Vector3(.011f,y,1.145f),.0028f,5);
            }
            foreach(float y in new[]{.24f,1.10f,1.97f})
            {
                var baseAt=HatchHinge+new Vector3(.062f,y,0);
                edge.Pipe(baseAt,baseAt+Vector3.up*.20f,.028f,12);
                edge.Box(baseAt+new Vector3(-.028f,.065f,.065f),new(.018f,.115f,.13f));
            }
            edge.Place(eastLeaf,"咬边、格栅与合页",steel);
            eastSeal=eastLeaf.gameObject.AddComponent<BoxCollider>();
            eastSeal.center=new(0,1.135f,.82f); eastSeal.size=new(.09f,2.27f,1.63f);
            panicBar=Group("推栓连杆",eastLeaf,HatchHinge+new Vector3(-.082f,.99f,.82f));
            var bar=new DetailMesh(.36f);
            foreach(float z in new[]{-.51f,.51f})
            {
                var arm=panicBar.position+Vector3.forward*z;
                bar.Pipe(arm,arm+new Vector3(-.090f,.118f,0),.020f,10);
            }
            bar.Pipe(panicBar.position+new Vector3(-.09f,.118f,-.56f),panicBar.position+new Vector3(-.09f,.118f,.56f),.032f);
            bar.Place(panicBar,"磨亮的横推杆",brass);
            // A seated attendant once watched the gate from the lee of this wall.
            var landing=Group("堤外点名岗",yard,new(308,0,-32));
            StreetRoomSurface(landing,"防滑落脚台",new(308.1f,-.045f,-32.04f),new(4.2f,.132f,4.98f),terrazzo,2.0f,true);
            var trim=Trim(CrewPrint,steel);
            trim.Box(new(307.5f,2.61f,-32.0f),new(3.0f,.10f,4.1f));
            trim.Box(new(308.99f,2.55f,-32),new(.076f,.14f,4.14f));
            foreach(float z in new[]{-34.0f,-30.0f})
            {
                var at=new Vector3(308.91f,.023f,z);
                trim.Pipe(at,at+Vector3.up*2.57f,.041f);
                trim.Pipe(at+Vector3.up*2.12f,at+new Vector3(-.57f,2.56f,0),.023f);
            }
            var back=Trim(CrewPrint,wood);
            back.Box(CrewPrint-Vector3.right*.036f,new(.053f,.512f,.773f));
            crewPaper=new Material(Shader.Find("Standard")){name="塑封前的夜班留影",
                mainTexture=Resources.Load<Texture2D>("Surfaces/EastShiftCrew"),color=new(.93f,.91f,.83f)};
            crewPaper.SetFloat("_Glossiness",.22f);
            var print=GameObject.CreatePrimitive(PrimitiveType.Quad);
            print.name="东闸夜班合影"; print.transform.SetParent(landing,false);
            print.transform.SetPositionAndRotation(CrewPrint,Quaternion.Euler(0,-90,0));
            print.transform.localScale=new(.73f,.487f,1);
            print.GetComponent<Collider>().enabled=false;
            print.GetComponent<MeshRenderer>().sharedMaterial=crewPaper;
            StreetRoomProp(landing,"painted_wooden_chair_02","合影里的第四把椅子",new(306.60f,.025f,-32.72f),new(.51f,.88f,.50f),75);
            DressShiftCap(landing,new(306.62f,.470f,-32.70f));
            StreetRoomLight(landing,new(306.65f,2.32f,-33.15f),new(-.32f,-.73f,.45f),new(.94f,.75f,.47f),2.25f,2.57f);
            eastThresholdVoice=new GameObject("门内的值班人").AddComponent<AudioSource>();
            eastThresholdVoice.transform.SetParent(yard,false); eastThresholdVoice.transform.position=HatchHinge+new Vector3(0,1.04f,.9f);
            eastThresholdVoice.playOnAwake=false; eastThresholdVoice.ignoreListenerPause=true; eastThresholdVoice.spatialBlend=.82f;
            eastThresholdVoice.dopplerLevel=0; eastThresholdVoice.minDistance=2; eastThresholdVoice.maxDistance=18;
            latchTake=Resources.Load<AudioClip>("Audio/east-panic-bar"); knockTake=Resources.Load<AudioClip>("Audio/east-door-answer");
            quayAir=new GameObject("堤脚回水").AddComponent<AudioSource>();
            quayAir.transform.SetParent(landing,false); quayAir.transform.position=new(308,-.65f,-35.9f);
            quayAir.playOnAwake=false; quayAir.ignoreListenerPause=true; quayAir.spatialBlend=.75f;
            quayAir.minDistance=3; quayAir.maxDistance=15; quayAir.dopplerLevel=0; quayAir.volume=.23f;
            quayAir.clip=Resources.Load<AudioClip>("Audio/east-quay-air");
            PoseHatch(0,0);
        }

        void DressRollCallPost(Transform yard)
        {
            // The watch desk across from the escape door gives the eye somewhere to go as the latch clears.
            var centre=new Vector3(315.3f,0,-32.02f);
            var post=Group("东堤交接岗",yard,centre);
            StreetRoomSurface(post,"高出滩面的防滑台",centre+Vector3.down*.012f,new(3.1f,.13f,4.6f),terrazzo,1.9f,true);
            StreetRoomSurface(post,"旧岗亭背墙",centre+new Vector3(1.26f,1.29f,0),new(.19f,2.49f,4.50f),brick,2.3f);
            StreetRoomSurface(post,"挡住河风的半墙",centre+new Vector3(.05f,.52f,-2.14f),new(2.62f,.93f,.17f),plaster,1.55f);
            var iron=Trim(centre,paintedIron);
            foreach(float z in new[]{-2.15f,2.15f})
            {
                var toe=centre+new Vector3(-1.28f,.054f,z);
                iron.Box(toe+Vector3.up*.032f,new(.18f,.065f,.18f));
                iron.Pipe(toe,toe+Vector3.up*2.78f,.043f,10);
                iron.Pipe(toe+Vector3.up*2.11f,toe+new Vector3(.62f,2.65f,0),.028f,8);
                iron.Pipe(toe+Vector3.up*2.73f,toe+new Vector3(2.65f,2.53f,0),.041f,8);
            }
            var roof=Decor("压边雨棚",centre+new Vector3(.015f,2.70f,0),new(3.22f,.080f,4.82f),paintedIron,post);
            roof.transform.rotation=Quaternion.Euler(0,0,-4.35f);
            for(int i=0;i<23;i++)
            {
                float z=-2.35f+i*.213f;
                iron.Pipe(centre+new Vector3(-1.57f,2.86f,z),centre+new Vector3(1.59f,2.62f,z),.018f,6);
            }
            StreetRoomProp(post,"metal_office_desk","交接登记台",centre+new Vector3(.56f,.056f,.11f),new(1.83f,.82f,.78f),90);
            StreetRoomProp(post,"vintage_radio_transceiver","登记台短波机",centre+new Vector3(.57f,.876f,.49f),new(.46f,.25f,.32f),90,false);
            StreetRoomProp(post,"painted_wooden_bench","候班长凳",centre+new Vector3(-.17f,.056f,-1.62f),new(1.61f,.50f,.49f),0);
            StreetRoomProp(post,"vintage_suitcase","留下的值夜包",centre+new Vector3(-.32f,.556f,-1.62f),new(.41f,.27f,.28f),-11,false);
            WallSign("东堤交接岗",centre+new Vector3(1.15f,1.88f,.1f),90,new(1.37f,.29f),.115f);
            StreetRoomLight(post,centre+new Vector3(.0f,2.33f,.17f),new(.62f,-.77f,.06f),new(.91f,.76f,.54f),3.05f,2.65f);
        }

        void DressShiftCap(Transform landing,Vector3 seat)
        {
            var cap=Group("褪色的值夜工作帽",landing,seat);
            cap.localRotation=Quaternion.Euler(0,54,0);
            Mesh Cloth(string label,List<Vector3> points,List<Vector2> uv,List<int> faces,Color dye)
            {
                var mesh=new Mesh{name=label}; mesh.SetVertices(points); mesh.SetUVs(0,uv); mesh.SetTriangles(faces,0);
                mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
                var go=new GameObject(label); go.transform.SetParent(cap,false);
                go.AddComponent<MeshFilter>().sharedMesh=mesh; go.AddComponent<MeshRenderer>().sharedMaterial=linen;
                var props=new MaterialPropertyBlock(); props.SetColor("_Color",dye); go.GetComponent<MeshRenderer>().SetPropertyBlock(props);
                return mesh;
            }
            const int n=36;
            var v=new List<Vector3>(); var uv=new List<Vector2>(); var ix=new List<int>();
            float[] heights={0,.016f,.043f,.068f,.079f,.087f}, sizes={.93f,1,1.08f,1.04f,.80f,.015f};
            for(int row=0;row<heights.Length;row++)
            for(int i=0;i<=n;i++)
            {
                float a=i*2*Mathf.PI/n;
                float pleat=1+.032f*Mathf.Sin(5*a+.4f*row)*Mathf.Sin(row*.60f);
                v.Add(new Vector3(Mathf.Cos(a)*.103f*sizes[row]*pleat,heights[row]+(.006f*Mathf.Sin(2*a)-.008f*Mathf.Cos(a))*Mathf.Sin(row*.65f),
                    Mathf.Sin(a)*.114f*sizes[row]*pleat-.005f*row)); uv.Add(new((float)i/n,row/5f));
                if(row==0||i==0) continue;
                int k=v.Count-1;ix.AddRange(new[]{k-n-2,k-1,k,k-n-2,k,k-n-1});
            }
            capCrown=Cloth("塌软布冠",v,uv,ix,new(.30f,.34f,.29f));
            var seams=new DetailMesh(.05f);
            for(int i=0;i<n;i+=6)
            for(int row=1;row<heights.Length-1;row++)
            {
                int cursor=row*(n+1)+i;
                var start=cap.TransformPoint(v[cursor]+Vector3.up*.0009f);
                var end=cap.TransformPoint(v[cursor+n+1]+Vector3.up*.0009f);
                seams.Pipe(start,end,.0015f,5);
            }
            seams.Place(cap,"布冠六条压线",linen);
            v.Clear();uv.Clear();ix.Clear();
            for(int i=0;i<=20;i++)
            {
                float a=Mathf.PI*i/20, x=Mathf.Cos(a);
                v.Add(new(.090f*x,.012f-.01f*x*x,.047f+.049f*Mathf.Sin(a)));uv.Add(new(i/20f,0));
                v.Add(new(.099f*x,.010f-.023f*x*x,.057f+.110f*Mathf.Sin(a)));uv.Add(new(i/20f,1));
                if(i>0){int k=i*2; ix.AddRange(new[]{k-2,k,k-1,k,k+1,k-1});}
            }
            capPeak=Cloth("旧帽檐",v,uv,ix,new(.13f,.17f,.16f));
        }

        internal void PoseHatch(float open,float pressed)
        {
            if(open!=lastHatch) { eastLeaf.localRotation=Quaternion.Euler(0,101*open,0); lastHatch=open; }
            if(pressed!=lastBar) { panicBar.localRotation=Quaternion.Euler(0,0,-31*pressed); lastBar=pressed; }
        }

        internal void PlayThresholdCue(bool knocks)
        {
            var take=knocks?knockTake:latchTake;
            if(take) eastThresholdVoice.PlayOneShot(take,knocks?.91f:.78f);
            if(!knocks && quayAir.clip) quayAir.Play();
        }

        internal void ResetThreshold(){ if(eastThresholdVoice) eastThresholdVoice.Stop(); if(quayAir) quayAir.Stop(); PoseHatch(0,0); }

        void ReleaseLanding()
        {
            ReleaseEastForeshore();
            if(crewPaper) Object.Destroy(crewPaper);
            if(capCrown) Object.Destroy(capCrown);
            if(capPeak) Object.Destroy(capPeak);
        }
    }
}

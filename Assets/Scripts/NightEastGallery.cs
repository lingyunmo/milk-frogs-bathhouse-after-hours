using UnityEngine;
using UnityEngine.Rendering;

namespace AfterHours
{
    internal sealed partial class NightWorld
    {
        internal const float EastGateLiftTime=1.45f;
        const int GateSlats=19;
        const float GateHeight=2.69f;
        static readonly float[] GateRib={0,.09f,.21f,.72f,.88f,1};
        static readonly float[] GateDepth={-.017f,-.041f,-.019f,.009f,.020f,-.017f};
        static readonly Vector3 GateFoot=new(284,.012f,-31);
        Mesh gateSheet;
        Vector3[] gateVertices,gateNormals;
        BoxCollider gateBarrier;
        AudioSource windingGear;
        Transform drumWitness;
        readonly Transform[] pullChains=new Transform[2];
        readonly Light[] eastPools=new Light[4];
        readonly Renderer[] eastGuides=new Renderer[4];
        Material guideDark,guideGreen;
        float lastLift=-1;
        int guideMask=-1;

        void BuildEastGallery(Transform yard)
        {
            gateBarrier=floodGate.GetComponent<BoxCollider>();
            floodGate.GetComponent<MeshRenderer>().enabled=false;
            var roll=new GameObject("东闸 · 咬合帘片");
            roll.transform.SetParent(yard,false); roll.transform.position=GateFoot;
            gateSheet=new Mesh{name="东闸压型钢帘"}; gateSheet.MarkDynamic();
            int rows=GateSlats*GateRib.Length;
            gateVertices=new Vector3[rows*2]; gateNormals=new Vector3[rows*2];
            var uv=new Vector2[rows*2];
            var triangles=new int[GateSlats*(GateRib.Length-1)*12];
            int index=0;
            for(int row=0;row<rows;row++)
            {
                int r=row%GateRib.Length;
                float height=(row/GateRib.Length+GateRib[r])*GateHeight/GateSlats;
                int v=row*2;
                uv[v]=new(0,height*.76f); uv[v+1]=new(4.31f,height*.76f);
                if(r==GateRib.Length-1) continue;
                // Separate rolled lips, with the same sheet visible from either bank.
                triangles[index++]=v; triangles[index++]=v+1; triangles[index++]=v+2;
                triangles[index++]=v+1; triangles[index++]=v+3; triangles[index++]=v+2;
                triangles[index++]=v+2; triangles[index++]=v+1; triangles[index++]=v;
                triangles[index++]=v+2; triangles[index++]=v+3; triangles[index++]=v+1;
            }
            gateSheet.vertices=gateVertices; gateSheet.uv=uv; gateSheet.triangles=triangles;
            roll.AddComponent<MeshFilter>().sharedMesh=gateSheet;
            var skin=roll.AddComponent<MeshRenderer>(); skin.sharedMaterial=paintedIron;
            skin.shadowCastingMode=ShadowCastingMode.TwoSided;
            var surround=Trim(GateFoot,steel);
            surround.Pipe(GateFoot+new Vector3(.26f,2.7f,-3.05f),GateFoot+new Vector3(.26f,2.7f,3.05f),.19f);
            foreach(float side in new[]{-1f,1f})
            {
                var baseAt=GateFoot+Vector3.forward*(2.94f*side);
                surround.Box(baseAt+new Vector3(.01f,1.34f,0),new(.19f,2.68f,.094f));
                surround.Box(baseAt+new Vector3(-.094f,1.34f,-side*.032f),new(.05f,2.68f,.13f));
                for(int i=0;i<6;i++)
                {
                    var at=baseAt+new Vector3(-.115f,.16f+.43f*i,.017f*side);
                    surround.Pipe(at,at-Vector3.right*.028f,.024f);
                }
            }
            drumWitness=new GameObject("端盖与传动轮").transform;
            var axle=GateFoot+new Vector3(-.24f,2.39f,-1.38f);
            surround.Pipe(axle+Vector3.back*1.49f,axle+Vector3.forward*.1f,.048f);
            surround.Box(axle+new Vector3(.16f,.08f,-.16f),new(.39f,.21f,.14f));
            drumWitness.SetParent(yard,false); drumWitness.position=axle;
            var spokes=new DetailMesh(.62f);
            for(int i=0;i<12;i++)
            {
                var v=Quaternion.AngleAxis(i*30,Vector3.forward)*Vector3.up*.225f;
                var v2=Quaternion.AngleAxis((i+1)*30,Vector3.forward)*Vector3.up*.225f;
                spokes.Pipe(axle+v,axle+v2,.026f);
                if(i%3==0) spokes.Pipe(axle,axle+v,.019f);
            }
            spokes.Place(drumWitness,"开槽链轮",brass);
            // Two strands travel in opposite directions through the ratchet housing.
            for(int side=0;side<2;side++)
            {
                var top=axle+Vector3.right*(side==0?-.208f:.208f);
                var strand=new GameObject("绞盘手链").transform;
                strand.SetParent(yard,false); strand.position=top; pullChains[side]=strand;
                var links=new DetailMesh(.28f);
                for(int link=0;link<28;link++)
                {
                    var mid=top+Vector3.down*(link*.056f+.035f);
                    var cross=link%2==0 ? Vector3.right : Vector3.forward;
                    Vector3 previous=mid+cross*.021f;
                    for(int seg=1;seg<=8;seg++)
                    {
                        float phase=seg*Mathf.PI*.25f;
                        var next=mid+cross*(.021f*Mathf.Cos(phase))+Vector3.down*(.041f*Mathf.Sin(phase));
                        links.Pipe(previous,next,.0065f,5); previous=next;
                    }
                }
                links.Place(strand,"咬合短环",steel);
            }
            var lower=axle+Vector3.down*1.61f;
            surround.Pipe(lower+Vector3.left*.21f,lower+Vector3.right*.21f,.034f);
            windingGear=roll.AddComponent<AudioSource>(); windingGear.playOnAwake=false;
            windingGear.spatialBlend=.90f; windingGear.dopplerLevel=0; windingGear.minDistance=5;
            windingGear.maxDistance=31; windingGear.clip=Resources.Load<AudioClip>("Audio/east-gate-winch");
            // A collector gutter and caged low-level lamps keep the dry walking line legible in smoke.
            var duct=Trim(new(293,1,-33.8f),steel);
            duct.Pipe(new(284.6f,2.34f,-33.68f),new(305.2f,2.34f,-33.68f),.085f);
            duct.Pipe(new(285,.71f,-33.74f),new(305,.71f,-33.74f),.024f);
            for(int i=0;i<9;i++)
            {
                var at=new Vector3(285+i*2.4f,2.34f,-33.68f);
                duct.Pipe(at-Vector3.right*.034f,at+Vector3.right*.034f,.105f);
                duct.Box(at+new Vector3(0,.115f,-.05f),new(.062f,.14f,.16f));
                var pit=new Vector3(at.x,.039f,-33.45f);
                duct.Box(pit,new(.62f,.035f,.26f));
                for(int slit=0;slit<8;slit++)
                    Trim(pit,paintedIron).Box(pit+new Vector3(-.25f+slit*.071f,.025f,0),new(.031f,.018f,.22f));
            }
            for(int bay=0;bay<6;bay++)
            {
                float x=285.83f+3.62f*bay;
                var slab=Box("泄洪廊防滑预制板",new(x,.012f,-31),new(3.605f,.028f,5.64f),terrazzo,yard);
                slab.GetComponent<Collider>().enabled=false;
                Surface(slab,terrazzo,2.1f,floor:true);
                foreach(float z in new[]{-33.85f,-28.15f})
                    duct.Box(new(x,1.33f,z),new(.091f,2.64f,.069f));
                duct.Box(new(x,2.61f,-31),new(.091f,.09f,5.71f));
            }
            guideDark=Material(new(.14f,.19f,.16f));
            guideGreen=Material(new(.36f,.69f,.52f)); guideGreen.EnableKeyword("_EMISSION");
            guideGreen.SetColor("_EmissionColor",new Color(.23f,1.4f,.77f));
            for(int i=0;i<eastGuides.Length;i++)
            {
                var at=new Vector3(285.65f+5.95f*i,.73f,-33.75f);
                duct.Box(at+Vector3.back*.047f,new(.46f,.22f,.11f));
                duct.Box(at+Vector3.up*.12f,new(.5f,.035f,.19f));
                var glass=Box("东廊地脚航标",at+Vector3.forward*.025f,new(.35f,.084f,.035f),guideDark,yard);
                glass.GetComponent<Collider>().enabled=false;
                eastGuides[i]=glass.GetComponent<MeshRenderer>();
                var pool=new GameObject("航标向下投光").AddComponent<Light>();
                pool.transform.SetParent(yard,false);
                pool.transform.SetPositionAndRotation(at+Vector3.forward*.12f,
                    Quaternion.LookRotation(new Vector3(.61f,-.57f,.60f)));
                pool.type=LightType.Spot; pool.range=4.4f; pool.spotAngle=103; pool.innerSpotAngle=49;
                pool.intensity=2.4f; pool.color=new Color(.52f,.89f,.68f);
                pool.shadows=LightShadows.None; pool.cullingMask=~(1<<NightPlayer.ViewModelLayer);
                eastPools[i]=pool;
                for(int rib=0;rib<3;rib++) duct.Box(at+new Vector3(-.14f+.14f*rib,.004f,.055f),new(.011f,.13f,.025f));
            }
            PoseEastGallery(0,false);
        }

        internal void PoseEastGallery(float lift,bool supplied)
        {
            int lit=supplied ? 1+Mathf.FloorToInt(Mathf.Clamp01(lift)*3.01f) : 0;
            if(lit!=guideMask)
            {
                for(int i=0;i<eastGuides.Length;i++)
                {
                    eastGuides[i].sharedMaterial=i<lit?guideGreen:guideDark;
                    eastPools[i].enabled=i<lit;
                }
                guideMask=lit;
            }
            if(lastLift==lift) return;
            lastLift=lift;
            float rise=Mathf.SmoothStep(0,1,lift)*GateHeight;
            for(int row=0;row<gateVertices.Length/2;row++)
            {
                int rib=row%GateRib.Length;
                float height=(row/GateRib.Length+GateRib[rib])*GateHeight/GateSlats+rise;
                float wrapped=Mathf.Max(0,height-GateHeight);
                float angle=wrapped/.285f, radius=.285f-.0031f*angle;
                float x=.285f-Mathf.Cos(angle)*radius, y=Mathf.Min(height,GateHeight)+Mathf.Sin(angle)*radius;
                var face=new Vector3(-Mathf.Cos(angle),Mathf.Sin(angle),0);
                // Rolled edges catch a raking light before their neighbours disappear onto the drum.
                var tangent=new Vector3(Mathf.Sin(angle),Mathf.Cos(angle),0);
                float bevel=rib switch {0=>-.46f,1=>-.18f,2=>.35f,4=>.62f,5=>-.46f,_=>.1f};
                var normal=(face+tangent*bevel).normalized;
                var middle=new Vector3(x,y,0)+face*GateDepth[rib];
                int v=row*2;
                gateVertices[v]=middle+Vector3.back*2.91f; gateVertices[v+1]=middle+Vector3.forward*2.91f;
                gateNormals[v]=gateNormals[v+1]=normal;
            }
            gateSheet.vertices=gateVertices; gateSheet.normals=gateNormals; gateSheet.RecalculateTangents();
            gateSheet.bounds=new Bounds(new(.2f,1.5f,0),new(1,3.6f,6));
            drumWitness.localRotation=Quaternion.AngleAxis(rise*205f,Vector3.forward);
            float pass=Mathf.Repeat(rise,.112f);
            for(int i=0;i<2;i++) pullChains[i].localPosition=drumWitness.localPosition+new Vector3(i==0?-.208f:.208f,i==0?-pass:pass,0);
            // Collision follows the bottom seal. The roof drum sits above the path when completely open.
            float remains=Mathf.Max(.012f,GateHeight-rise);
            gateBarrier.transform.position=GateFoot+Vector3.up*(rise+remains*.5f);
            gateBarrier.transform.localScale=new Vector3(.145f,remains,5.89f);
            gateBarrier.enabled=lift<.999f;
        }

        internal void StartEastWinch(float progress)
        {
            if(progress<0) { windingGear.Stop(); return; }
            if(!windingGear.clip) return;
            windingGear.time=Mathf.Clamp(progress,0,.99f)*windingGear.clip.length;
            windingGear.volume=.80f; windingGear.Play();
        }

        void ReleaseEastGallery()
        {
            if(gateSheet) Object.Destroy(gateSheet);
            if(guideDark) Object.Destroy(guideDark);
            if(guideGreen) Object.Destroy(guideGreen);
        }
    }
}

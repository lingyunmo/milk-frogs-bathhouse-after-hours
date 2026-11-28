using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AfterHours
{
    internal sealed partial class NightWorld
    {
        Transform splashFoot;
        Material jointPaving;

        void DressPipeStand(Transform station)
        {
            Vector3 at=GaugeJoint;
            float wallZ=7.894f;
            var fixings=Trim(at,steel);
            var iron=Trim(at,paintedIron);
            // The wall saddles support the drop from the existing overhead header.
            foreach(float y in new[]{2.79f,3.06f})
            {
                var pipe=new Vector3(at.x,y,at.z+.06f);
                iron.Box(new Vector3(at.x,y,wallZ-.021f),new(.31f,.10f,.032f));
                foreach(float side in new[]{-1f,1f})
                {
                    var anchor=new Vector3(at.x+side*.122f,y,wallZ-.052f);
                    fixings.Pipe(anchor,anchor+Vector3.back*.021f,.019f,6);
                    iron.Pipe(anchor,pipe+Vector3.right*(side*.083f),.018f,8);
                }
                Vector3 last=pipe+Vector3.right*.087f;
                for(int seg=1;seg<=8;seg++)
                {
                    float phi=seg*Mathf.PI/8;
                    var next=pipe+.087f*new Vector3(Mathf.Cos(phi),0,-Mathf.Sin(phi));
                    fixings.Pipe(last,next,.016f,8);last=next;
                }
            }

            // The scale covers the upper tide line. Deposits remain visible on the masonry below it.
            Material patina=BrineWetMaterial("砖缝里的铁锈和水碱",4);
            patina.SetTexture("_Wear",Resources.Load<Texture2D>("Finishes/Night/CementColor"));
            void Runoff(string name,Vector3 point,Vector2 size)
            {
                var patch=GameObject.CreatePrimitive(PrimitiveType.Quad);
                patch.name=name;patch.transform.SetParent(station,false);patch.transform.position=point;
                patch.transform.localScale=new(size.x,size.y,1);
                patch.GetComponent<Collider>().enabled=false;
                var skin=patch.GetComponent<MeshRenderer>();skin.sharedMaterial=patina;
                skin.shadowCastingMode=ShadowCastingMode.Off;skin.receiveShadows=false;
            }
            Runoff("测尺下沿的矿物潮痕",new(at.x+.075f,.62f,wallZ),new(1.12f,1.24f));
            Runoff("旧箍下褪色的渗痕",new(at.x+.035f,2.47f,wallZ),new(.49f,1.05f));

            var apron=Group("测站泄水石坪",station,new(204.5f,0,6.78f));
            jointPaving=new Material(plaster){name="凿毛排水石 · 湿缘"};
            jointPaving.color=new(.63f,.66f,.62f);
            jointPaving.SetVector("_Wear",new Vector4(.49f,0,.45f,.62f));
            jointPaving.SetFloat("_WallDepth",0);
            jointPaving.DisableKeyword("WALL_RELIEF");
            streetDamageResources.Add(jointPaving);
            var mesh=BrineStreetDetails.Setts(7.65f,2.10f,apron.position,
                Rect.MinMaxRect(at.x-.10f,at.z-1.03f,at.x+.92f,at.z-.61f));
            BrineStreetMesh(apron,"凿边检修石及嵌沟",jointPaving,mesh);
            apron.GetComponent<MeshRenderer>().receiveShadows=true;
            // Drain frame seats below the paving lips; the grate remains the low point.
            var drain=new Vector3(at.x+.41f,.024f,at.z-.82f);
            foreach(float side in new[]{-1f,1f})
            {
                iron.Box(drain+Vector3.right*(.493f*side),new(.028f,.025f,.419f));
                iron.Box(drain+Vector3.forward*(.200f*side),new(.986f,.025f,.019f));
                for(int j=0;j<2;j++)
                {
                    var bolt=drain+new Vector3(side*.457f,.019f,j==0?-.18f:.18f);
                    fixings.Pipe(bolt,bolt+Vector3.up*.007f,.011f,6);
                }
            }
            splashFoot=Group("水打在箅齿上",station,drain);
            BrineStreetMesh(splashFoot,"溅起的短水珠",BrineWetMaterial("冲落的水珠",3),BrineStreetDetails.Spray());
        }

        void PhotoPrint(Transform parent, string name, string resource, Vector3 at, Vector2 size,float looseCorner)
        {
            var mount=Group(name,parent,at);
            var print=Pbr(name,resource,null,null,new(.94f,.91f,.84f),.24f);
            streetDamageResources.Add(print);
            var paper=new Material(linen){name="纤维相纸底",color=new(.84f,.80f,.68f)};
            streetDamageResources.Add(paper);
            var sheet=BrineStreetDetails.Print(size,looseCorner);
            BrineStreetMesh(mount,name,print,sheet);
            var skin=mount.GetComponent<MeshRenderer>();
            skin.sharedMaterials=new[]{print,paper};skin.shadowCastingMode=ShadowCastingMode.TwoSided;skin.receiveShadows=true;
        }

        void PhotoCaseHardware(Transform store)
        {
            var at=PhotoCase;
            var holder=Trim(at,paintedIron);
            var trim=Trim(at,brass);
            var bright=Trim(at,steel);
            foreach(float side in new[]{-1f,1f})
            {
                // Separate beading from the timber rails. The chipped glass hangs inside this groove.
                holder.Moulding(at+new Vector3(side*.997f,-.582f,.012f),at+new Vector3(side*.997f,.582f,.012f),Vector3.back,.028f,.008f);
                holder.Moulding(at+new Vector3(-.99f,side*.584f,.012f),at+new Vector3(.99f,side*.584f,.012f),Vector3.back,.028f,.008f);
                var left=at+new Vector3(-1.043f,side*.43f,-.039f);
                trim.Box(left,new(.082f,.156f,.013f));
                bright.Pipe(left+new Vector3(-.006f,-.081f,-.009f),left+new Vector3(-.006f,.081f,-.009f),.014f,12);
                var cardCorner=at+new Vector3(-.38f+side*.448f,.356f,.097f);
                holder.Moulding(cardCorner-Vector3.right*side*.074f,cardCorner-Vector3.up*.051f,Vector3.back,.024f,.005f);
            }
            var clasp=at+new Vector3(.999f,-.19f,-.032f);
            bright.Box(clasp,new(.038f,.091f,.018f));
            trim.Box(clasp+new Vector3(.021f,.011f,-.022f),new(.066f,.021f,.036f));
            // The folded spring and its wire handles belong to the same pivot as the swinging print.
            var clip=new DetailMesh(.22f);
            var pivot=photoClip.position;
            clip.Box(pivot+new Vector3(0,-.014f,-.007f),new(.074f,.031f,.015f));
            clip.Pipe(pivot+new Vector3(-.035f,-.026f,-.016f),pivot+new Vector3(.035f,-.026f,-.016f),.005f,7);
            var wire=new DetailMesh(.19f);
            var head=pivot+new Vector3(0,.050f,-.019f);
            foreach(float side in new[]{-1f,1f})
                wire.Pipe(pivot+new Vector3(.024f*side,-.016f,-.018f),head+Vector3.right*(side*.012f),.0028f,6);
            wire.Pipe(head+Vector3.left*.012f,head+Vector3.right*.012f,.003f,6);
            clip.Place(photoClip,"弹簧夹折边",paintedIron);wire.Place(photoClip,"翻折夹耳",steel);

            var sill=Group("取件窗脚石",store,new(at.x,.001f,at.z-.43f));
            var slab=BrineStreetDetails.Setts(3.18f,1.28f,sill.position,default);
            BrineStreetMesh(sill,"取件窗前旧石板",plaster,slab);
            sill.GetComponent<MeshRenderer>().receiveShadows=true;
        }
    }
}

using System;
using System.Reflection;
using UnityEngine;

namespace AfterHours
{
    internal static class AfterHoursStreetDamageSmoke
    {
        internal static void Verify(NightGame game)
        {
            var world=(NightWorld)typeof(NightGame).GetField("world",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(game);
            var street=GameObject.Find("堤街临水铺面").transform;
            var stream=street.Find("水文站南檐排水口/断口漏水");
            var puddle=street.Find("水文站南檐排水口/沿坡脚流向地漏的水");
            var glass=street.Find("照相馆街面取件橱窗/取件橱窗夹丝玻璃");
            var hinge=street.Find("东闸抢修班备件亭/备件亭卷帘吊耳");
            var lamp=street.Find("东闸抢修班备件亭/抢修班应急照明").GetComponent<Light>();
            var pane=glass.GetComponent<MeshFilter>().sharedMesh;
            var skin=glass.GetComponent<MeshRenderer>().sharedMaterial;
            void Require(bool ok,string why)
            {
                if(!ok) throw new InvalidOperationException("堤岸铺面: "+why);
            }
            var shutter=hinge.Find("备件窗咬口钢帘").GetComponent<MeshFilter>().sharedMesh;
            Require(shutter.subMeshCount==2&&shutter.bounds.size.z>.08f&&shutter.bounds.size.x>2.35f,
                "卷帘缺少连续钢叶、弯折与卷边");
            var jet=stream.GetComponent<MeshFilter>().sharedMesh;
            Require(jet.colors32.Length==jet.vertexCount,"水束缺少沿下落方向的分股数据");
            bool Near(Vector3 a,Vector3 b)=> (a-b).sqrMagnitude<.00001f;
            float Arrival(Transform item)
            {
                Vector3 d=item.position-NightBrineBlast.Source;
                return (new Vector2(d.x,d.z).magnitude-2)/NightBrineBlast.PressureSpeed;
            }
            world.PoseBrineStreetDamage(-1);
            Vector3[] whole=pane.vertices;
            Color normal=lamp.color;
            Require(!stream.gameObject.activeSelf&&!puddle.gameObject.activeSelf,"水在冲击前已流出");
            Require(Quaternion.Angle(hinge.localRotation,Quaternion.identity)<.01f,"卷帘初始姿态");

            world.PoseBrineStreetDamage(Arrival(glass)+.20f);
            Require(skin.GetFloat("_Cracked")>.99f,"展示柜应先开裂");
            Vector3[] cracked=pane.vertices;
            for(int i=0;i<whole.Length;i++) Require(Near(whole[i],cracked[i]),"出现裂纹时玻璃已经落地");
            world.PoseBrineStreetDamage(Arrival(glass)+.85f);
            Vector3[] falling=pane.vertices;
            bool airborne=false;
            for(int i=0;i<falling.Length;i++)
                if(falling[i].z<-.15f && falling[i].y> -1.35f) {airborne=true;break;}
            Require(airborne,"没有向路面脱落的玻璃");

            world.PoseBrineStreetDamage(24);
            Require(stream.gameObject.activeSelf&&puddle.gameObject.activeSelf&&puddle.localScale.x>.95f,"积水没有流到排沟");
            Vector4 center=puddle.GetComponent<MeshRenderer>().sharedMaterial.GetVector("_ImpactUV");
            Vector3 ripple=puddle.TransformPoint(new Vector3(center.x,0,center.y));
            Vector3 landed=stream.TransformPoint(BrineStreetWater.JetLanding);
            Require((new Vector2(ripple.x,ripple.z)-new Vector2(landed.x,landed.z)).sqrMagnitude<.0009f,"水纹偏离水束着地点");
            Require(Quaternion.Angle(hinge.localRotation,Quaternion.identity)>12&&lamp.color.g<normal.g*.6f,"卷帘与应急灯无余波");
            Require(!glass.GetComponent<Collider>()&&!stream.GetComponent<Collider>()&&!puddle.GetComponent<Collider>(),"装饰挡住街面通行");
            Vector3[] settled=pane.vertices;
            int down=0,pinned=0;
            for(int i=0;i<settled.Length;i++)
            {
                if(settled[i].y< -1.55f) down++;
                if(Near(whole[i],settled[i])) pinned++;
            }
            Require(down>whole.Length/2&&pinned>10,"缺少落地碎片或窗框残牙");
            world.PoseBrineStreetDamage(-1);
            Vector3[] reset=pane.vertices;
            for(int i=0;i<whole.Length;i++) Require(Near(whole[i],reset[i]),"开新局残留碎玻璃");
            Require(!stream.gameObject.activeSelf&&lamp.color==normal,"重置残留水柱或应急灯");
            world.PoseBrineStreetDamage(24);
            Vector3[] restored=pane.vertices;
            for(int i=0;i<whole.Length;i++) Require(Near(restored[i],settled[i]),"直接读余波与连续播放的落点不一致");
            world.PoseBrineStreetDamage(-1);
        }
    }
}

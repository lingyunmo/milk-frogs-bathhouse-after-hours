using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace AfterHours
{
    internal static class AfterHoursDrifterRigSmoke
    {
        static void Need(bool pass,string problem)
        {
            if(!pass) throw new InvalidOperationException("Night attendant: "+problem);
        }

        internal static void Verify(NightGame game)
        {
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var spawn=typeof(NightGame).GetMethod("SpawnVisual",flags);
            var remove=typeof(NightGame).GetMethod("RemoveEcho",flags);
            var echo=new BrineEcho{lane=0,life=2,feet=new(256,.04f,-32)};
            var actor=game.transform.GetComponentsInChildren<BrineDrifterRig>(true).ToHashSet();
            var baked=new Mesh();
            spawn.Invoke(game,new object[]{echo});
            try
            {
                var rig=game.transform.GetComponentsInChildren<BrineDrifterRig>(true).Single(x=>!actor.Contains(x));
                var skin=rig.GetComponent<SkinnedMeshRenderer>();
                Need(skin && skin.bones.Length==15 && skin.sharedMesh.bounds.size.z>.41f
                    && skin.sharedMesh.vertexCount>2000 && !rig.GetComponent<Collider>(),"body depth, joints or collision");
                var still=rig.transform.rotation;
                for(int i=0;i<12;i++) rig.Pose(echo,.05f);
                Need(Quaternion.Angle(still,rig.transform.rotation)<.01f,"stationary NPC turned to the camera");
                var first=skin.bones[(int)BrineWorkerMesh.Joint.RShin].localRotation;
                bool lifted=false;
                float floor=float.PositiveInfinity;
                for(int i=0;i<18;i++)
                {
                    echo.feet+=Vector3.forward*.072f;
                    rig.Pose(echo,.045f);
                    skin.BakeMesh(baked);
                    float lowest=float.PositiveInfinity;
                    foreach(var v in baked.vertices) lowest=Mathf.Min(lowest,rig.transform.TransformPoint(v).y-echo.feet.y);
                    floor=Mathf.Min(floor,lowest);
                    lifted|=Quaternion.Angle(first,skin.bones[(int)BrineWorkerMesh.Joint.RShin].localRotation)>15;
                    Need(lowest<.055f,"both boots floated during stride");
                }
                Need(floor>-.12f && lifted && Vector3.Dot(rig.transform.forward,Vector3.forward)>.99f,
                    "travel direction, sole or knee articulation");
                var chest=skin.bones[(int)BrineWorkerMesh.Joint.Chest];
                var prior=chest.localRotation; rig.Hit();rig.Pose(echo,.08f);
                Need(Quaternion.Angle(prior,chest.localRotation)>5,"hit did not reach shoulders");
                Debug.Log("DRIFTER RIG PASS 15 joints, closed mesh, camera-independent facing, grounded stride and recoil");
            }
            finally {remove.Invoke(game,new object[]{echo});UnityEngine.Object.Destroy(baked);}
        }
    }
}

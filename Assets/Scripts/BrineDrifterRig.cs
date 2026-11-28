using UnityEngine;
using UnityEngine.Rendering;
using Joint=AfterHours.BrineWorkerMesh.Joint;

namespace AfterHours
{
    internal sealed class BrineDrifterRig : MonoBehaviour
    {
        Transform[] joints;
        Vector3 lastFeet;
        float scale,cycle,maxStep,idle,flinch=-1,thrust=-1,turnSpeed;
        float gait;
        DrifterKind kind;

        internal Renderer Bind(BrineWorkerMesh outline,Material cloth,BrineEcho echo,float height)
        {
            kind=echo.kind; scale=height/(2*BrineWorkerMesh.Middle);
            float girth=kind==DrifterKind.Dredger?1.14f:kind==DrifterKind.Runner?.92f:1;
            transform.localScale=new Vector3(scale*girth,scale,scale*girth);
            turnSpeed=kind==DrifterKind.Runner?310:kind==DrifterKind.Dredger?140:204;
            maxStep=kind==DrifterKind.Dredger?1.12f:kind==DrifterKind.Runner?1.22f:.96f;
            lastFeet=echo.feet;
            cycle=Mathf.Repeat(echo.stride*.16f,1);
            idle=Mathf.Repeat(echo.stride*1.37f,2*Mathf.PI);
            float yaw=echo.lane<3?90 : Mathf.Repeat(echo.lane*137.5f-10,360);
            transform.rotation=Quaternion.Euler(0,yaw,0);

            joints=new Transform[BrineWorkerMesh.Rest.Length];
            for(int i=0;i<joints.Length;i++)
            {
                var bone=new GameObject(((Joint)i).ToString()).transform;
                int up=BrineWorkerMesh.Parent[i];
                bone.SetParent(up<0?transform:joints[up],false);
                bone.localPosition=BrineWorkerMesh.Rest[i]-(up<0 ? Vector3.up*BrineWorkerMesh.Middle : BrineWorkerMesh.Rest[up]);
                joints[i]=bone;
            }
            var coat=gameObject.AddComponent<SkinnedMeshRenderer>();
            coat.sharedMesh=outline.Skin; coat.sharedMaterial=cloth;
            coat.rootBone=joints[0]; coat.bones=joints; coat.quality=SkinQuality.Bone2;
            // Keep the shoulders and outstretched hand inside the culling box during a turn or emergence.
            coat.localBounds=new Bounds(Vector3.zero,new Vector3(1.48f,2.34f,1.76f));
            coat.shadowCastingMode=ShadowCastingMode.On;
            coat.receiveShadows=true;
            return coat;
        }

        internal void Hit() => flinch=0;
        internal void Reach() => thrust=0;

        internal void Pose(BrineEcho echo,float seconds)
        {
            float dt=Mathf.Clamp(seconds,0,.12f);
            Vector3 step=echo.feet-lastFeet; step.y=0;
            float distance=step.magnitude;
            lastFeet=echo.feet;
            bool moving=distance>.00005f && distance<=.58f && dt>0;
            if(moving)
            {
                transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(step),turnSpeed*dt);
                cycle=Mathf.Repeat(cycle+distance/(maxStep*scale),1);
            }
            idle+=dt;
            gait=Mathf.MoveTowards(gait,moving?1:0,dt*5);
            float pace=gait;
            float stride=Mathf.Sin(cycle*2*Mathf.PI);
            float breathe=Mathf.Sin(idle*(kind==DrifterKind.Runner?3.4f:1.73f));
            float impact=Pulse(ref flinch,dt,.31f), reach=Pulse(ref thrust,dt,.52f);
            float emerging=echo.fromGrate ? 1-Mathf.SmoothStep(0,1,(echo.emergence-.24f)/1.18f) : 0;
            transform.position=echo.feet+Vector3.up*(scale*BrineWorkerMesh.Middle-.032f-1.44f*emerging);
            float down=.038f-.009f*pace*Mathf.Cos(cycle*4*Mathf.PI)+.13f*emerging;
            float roll=pace*stride;
            var hips=joints[(int)Joint.Hips];
            hips.localPosition=BrineWorkerMesh.Rest[0]-Vector3.up*(BrineWorkerMesh.Middle+down)+Vector3.right*(roll*.0095f);
            hips.localRotation=Quaternion.Euler(0,0,0);
            // Head counters the shoulder before a reach. The feet keep their position through the recoil.
            Angle(Joint.Chest,14+1.7f*breathe+16*emerging-15*impact+12*reach,5*roll-11*impact,2*roll+5*impact);
            Angle(Joint.Head,-8+2.3f*breathe-7*impact,Mathf.Sin(idle*.67f)*7-3*roll,3.4f*Mathf.Sin(idle*.93f));
            Angle(Joint.RUpper,-32-19*roll-38*reach+13*impact,3,-5-4*breathe);
            Angle(Joint.LUpper,1+22*roll-13*reach,0,5+4*impact);
            Angle(Joint.RElbow,-27-9*breathe+12*reach,0,-4);
            Angle(Joint.LElbow,-12+7*roll-11*impact,3,0);
            Angle(Joint.RHand,10+4*breathe,-5,4);
            Angle(Joint.LHand,5-4*roll,0,-5);
            PlantLeg(true,cycle,down,gait);
            PlantLeg(false,Mathf.Repeat(cycle+.5f,1),down,gait);
        }

        static float Pulse(ref float clock,float dt,float length)
        {
            if(clock<0)return 0;
            clock+=dt;
            if(clock>=length){clock=-1;return 0;}
            return Mathf.Sin(Mathf.Pow(clock/length,.64f)*Mathf.PI);
        }

        void PlantLeg(bool right,float t,float down,float walk)
        {
            float lift=0,forward=0, toe=0;
            if(walk>0)
            {
                const float stance=.54f;
                float halfStep=maxStep*stance*.5f;
                if(t<stance) forward=Mathf.Lerp(halfStep,-halfStep,t/stance);
                else
                {
                    float air=(t-stance)/(1-stance);
                    forward=Mathf.Lerp(-halfStep,halfStep,Mathf.SmoothStep(0,1,air));
                    lift=Mathf.Sin(air*Mathf.PI)*(kind==DrifterKind.Runner?.155f:.094f);
                    toe=10*Mathf.Sin(air*2*Mathf.PI);
                }
            }
            forward=Mathf.Lerp(right?.055f:-.06f,forward,walk); lift*=walk; toe*=walk;
            float vertical=.81f-down-lift;
            float span=Mathf.Min(.809f,Mathf.Sqrt(forward*forward+vertical*vertical));
            float knee=Mathf.Acos(span/.81f)*Mathf.Rad2Deg;
            float thigh=-Mathf.Atan2(forward,vertical)*Mathf.Rad2Deg-knee;
            Angle(right?Joint.RThigh:Joint.LThigh,thigh,0,0);
            Angle(right?Joint.RShin:Joint.LShin,2*knee,0,0);
            Angle(right?Joint.RBoot:Joint.LBoot,-thigh-2*knee+toe,0,0);
        }

        void Angle(Joint bone,float x,float y,float z) => joints[(int)bone].localRotation=Quaternion.Euler(x,y,z);
    }
}

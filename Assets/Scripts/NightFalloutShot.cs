using UnityEngine;

namespace AfterHours
{
    internal sealed partial class NightGame
    {
        internal const float EastRecordAt=7.4f;
        const float ThresholdCut=2.14f, DoorShut=2.49f, KnockAt=3.02f, SkylineCut=5.26f;
        Camera falloutShotCamera;
        Vector3 previousEye, entryEye;
        Quaternion previousLook,entryLook;
        float previousFov, previousFar, shotStarted;
        bool heardKnocks, sawSecondFlash, recordRevealed;
        internal bool FalloutRecordDue => falloutShotCamera && Time.unscaledTime-shotStarted >=
            (State.brine.stage==BrineStage.Clear ? EastRecordAt : 3.1f);

        void StartFalloutShot()
        {
            falloutShotCamera=Player.Eyes.GetComponent<Camera>();
            previousEye=Player.Eyes.localPosition;
            previousLook=Player.Eyes.localRotation;
            previousFov=falloutShotCamera.fieldOfView;
            previousFar=falloutShotCamera.farClipPlane;
            falloutShotCamera.farClipPlane=Mathf.Max(165f,previousFar);
            entryEye=Player.Eyes.position;
            entryLook=Player.Eyes.rotation;
            // Reopening a settled incident can put the ordinary camera far from the escape latch.
            if((entryEye-BrineRoute.Exit).sqrMagnitude>12)
            {
                entryEye=new(304.35f,1.57f,-31.13f);
                entryLook=Quaternion.LookRotation(new Vector3(305.9f,1.28f,-31)-entryEye);
            }
            heardKnocks=sawSecondFlash=recordRevealed=false;
            shotStarted=Time.unscaledTime;
            if(State.brine.stage==BrineStage.Clear) world.PlayThresholdCue(false);
            FrameFalloutShot();
        }

        void FrameFalloutShot()
        {
            float age=Time.unscaledTime-shotStarted;
            float motion=Preferences.CameraMotion;
            if(State.brine.stage!=BrineStage.Clear)
            {
                float t=Mathf.SmoothStep(0,1,age/5.8f)*motion;
                var cameraAt=Vector3.Lerp(new(271,2.4f,-33),new(272,1.85f,-34),t);
                Player.Eyes.SetPositionAndRotation(cameraAt,Quaternion.LookRotation(new Vector3(244,9,-40)-cameraAt));
                falloutShotCamera.fieldOfView=68-3*t;
                return;
            }

            if(recordRevealed) age=Mathf.Max(EastRecordAt,age);
            float opening=Mathf.SmoothStep(0,1,(age-.12f)/1.08f)*(1-Mathf.SmoothStep(0,1,(age-ThresholdCut)/(DoorShut-ThresholdCut)));
            world.PoseHatch(opening,1-Mathf.SmoothStep(0,1,(age-.2f)/.55f));
            if(age>=KnockAt && !heardKnocks)
            {
                heardKnocks=true;
                if(!recordRevealed) world.PlayThresholdCue(true);
            }
            if(age>=SkylineCut && !sawSecondFlash)
            {
                sawSecondFlash=true;
                world.FlareBrineBlast();
            }

            Vector3 at;
            Quaternion look;
            if(age<ThresholdCut)
            {
                // Leave from the player's own approach. The door clears the threshold before the eye crosses it.
                var centre=new Vector3(305.44f,1.54f,-30.95f);
                float approach=Mathf.SmoothStep(0,1,age/1.02f);
                float cross=Mathf.SmoothStep(0,1,(age-.99f)/(ThresholdCut-1.0f));
                at=Vector3.Lerp(Vector3.Lerp(entryEye,centre,approach),new(307.42f,1.55f,-30.99f),cross);
                if(motion<.01f) at=entryEye;
                look=Quaternion.Slerp(entryLook,Quaternion.LookRotation(new Vector3(310.0f,1.55f,-31.1f)-at),approach);
                if(motion<.01f) look=entryLook;
                falloutShotCamera.fieldOfView=previousFov;
            }
            else if(age<SkylineCut)
            {
                float settle=Mathf.SmoothStep(0,1,(age-ThresholdCut)/1.85f)*motion;
                at=Vector3.Lerp(new(308.38f,1.57f,-30.92f),new(308.26f,1.55f,-31.07f),settle);
                var focus=Vector3.Lerp(new(305.95f,1.43f,-31.46f),new(306.16f,1.39f,-32.52f),settle);
                look=Quaternion.LookRotation(focus-at);
                falloutShotCamera.fieldOfView=59;
            }
            else
            {
                // Ground-level reverse angle clears the south wall; the gate stays in the right of frame.
                float breathe=Mathf.SmoothStep(0,1,(age-SkylineCut)/3.6f)*motion;
                at=Vector3.Lerp(new(310.6f,1.64f,-35.35f),new(310.82f,1.69f,-35.51f),breathe);
                look=Quaternion.LookRotation(new Vector3(244,10.8f,-45)-at);
                falloutShotCamera.fieldOfView=59-1.5f*breathe;
            }
            Player.Eyes.SetPositionAndRotation(at,look);
        }

        internal void RevealFalloutRecord()
        {
            if(!falloutShotCamera || State.brine.stage!=BrineStage.Clear || recordRevealed) return;
            bool skipped=Time.unscaledTime-shotStarted<SkylineCut;
            recordRevealed=true;
            if(skipped) world.ResetThreshold();
            FrameFalloutShot();
        }

        void LeaveFalloutShot()
        {
            if(!falloutShotCamera) return;
            world.ResetThreshold();
            Player.Eyes.localPosition=previousEye;
            Player.Eyes.localRotation=previousLook;
            falloutShotCamera.fieldOfView=previousFov;
            falloutShotCamera.farClipPlane=previousFar;
            falloutShotCamera=null;
        }
    }
}

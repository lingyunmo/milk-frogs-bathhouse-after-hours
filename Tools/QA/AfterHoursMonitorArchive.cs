using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

// Rephotograph the four archived exteriors from the intact district in the isolated QA player.
// Launch with -monitor-archive <directory>. A desktop player never installs this fixture.
namespace AfterHours
{
    internal sealed class AfterHoursMonitorArchive:MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if(Application.companyName=="AfterHours QA" && Environment.GetCommandLineArgs().Contains("-monitor-archive"))
                new GameObject("巡堤底片洗印").AddComponent<AfterHoursMonitorArchive>();
        }
        IEnumerator Start()
        {
            Application.runInBackground=true;
            yield return null;
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,"-monitor-archive");
            if(i<0 || i+1>=args.Length) { Application.Quit(41); yield break; }
            var game=FindFirstObjectByType<NightGame>();
            game.enabled=false;
            var files=new[]{NightSave.FilePath,NightSave.FilePath+".bak"};
            var backups=files.Select(p=>File.Exists(p)?File.ReadAllBytes(p):null).ToArray();
            int status=0;
            try
            {
                game.NewNight();
                var frames=new[]{
                    ("Gauge",new Vector3(191.9f,2.64f,-4.5f),new Vector3(196.4f,1.39f,8.02f)),
                    ("Photo",new Vector3(245.6f,2.48f,-6.64f),new Vector3(249.9f,1.32f,5.0f)),
                    ("Quarters",new Vector3(288.8f,2.51f,-19.6f),new Vector3(290.55f,1.49f,-10.07f)),
                    ("Well",new Vector3(305.6f,2.76f,2.49f),new Vector3(310.11f,1.48f,12.04f)) };
                var camera=new GameObject("巡堤组外景机").AddComponent<Camera>();
                camera.enabled=false; camera.fieldOfView=50;camera.nearClipPlane=.15f;camera.farClipPlane=52;
                camera.cullingMask=~((1<<NightPlayer.PlayerLayer)|(1<<NightPlayer.ViewModelLayer));
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.34f,.39f,.40f);
                var key=new GameObject("旧巡检车顶灯").AddComponent<Light>();
                key.type=LightType.Spot;key.range=32;key.spotAngle=99;key.innerSpotAngle=50;key.intensity=6.8f;
                key.renderMode=LightRenderMode.ForcePixel;key.shadows=LightShadows.Soft;key.color=new Color(.97f,.92f,.83f);
                var fill=new GameObject("存档天光").AddComponent<Light>();fill.type=LightType.Directional;
                fill.transform.rotation=Quaternion.Euler(34,24,-9);fill.intensity=.84f;fill.color=new Color(.78f,.86f,.91f);
                fill.shadows=LightShadows.Soft;fill.shadowStrength=.69f;
                RenderSettings.fog=false;
                // Current-session wheel numbers must never turn up on an old shift's tape.
                foreach(var mark in BrineRoute.Marks)
                    foreach(var text in FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
                        if((text.transform.position-mark.Point).sqrMagnitude<.12f) text.GetComponent<Renderer>().enabled=false;
                var canvas=new RenderTexture(960,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);canvas.Create();
                var pixel=new Texture2D(canvas.width,canvas.height,TextureFormat.RGB24,false);
                camera.targetTexture=canvas;
                string folder=Path.GetFullPath(args[i+1]);Directory.CreateDirectory(folder);
                foreach(var (name,from,aim) in frames)
                {
                    camera.transform.SetPositionAndRotation(from,Quaternion.LookRotation(aim-from));
                    var lamp=from+new Vector3(-1.2f,1.5f,-.42f);
                    key.transform.SetPositionAndRotation(lamp,Quaternion.LookRotation(aim-lamp));
                    camera.Render();RenderTexture.active=canvas;
                    pixel.ReadPixels(new Rect(0,0,canvas.width,canvas.height),0,0);pixel.Apply(false);
                    File.WriteAllBytes(Path.Combine(folder,name+".jpg"),pixel.EncodeToJPG(95));
                }
                camera.targetTexture=null;RenderTexture.active=null;
                Destroy(pixel);canvas.Release();Destroy(canvas);
                Debug.Log("MONITOR ARCHIVE PASS four intact field reels from the Unity world");
            }
            catch(Exception ex){Debug.LogException(ex);status=42;}
            finally
            {
                for(int n=0;n<files.Length;n++)
                    if(backups[n]!=null) File.WriteAllBytes(files[n],backups[n]); else File.Delete(files[n]);
            }
            Application.Quit(status);
        }
    }
}

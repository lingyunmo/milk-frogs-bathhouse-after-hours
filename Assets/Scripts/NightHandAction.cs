using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AfterHours
{
    internal enum NightHandAction { Touch, Take, Place, Unlock, Turn, Repair, Read, Radio, Haul, Deploy, Push, Insert, Sign }

    internal sealed partial class NightPlayer
    {
        Transform handStage, rightWrist, leftWrist, article, pencil;
        NightFieldGear handGear;
        Transform rightSleeve, leftSleeve;
        Light handBounce;
        LineRenderer autograph;
        SkinnedMeshRenderer rightGlove, leftGlove;
        readonly Dictionary<string, Transform> articles = new();
        readonly List<Renderer> stowedGear = new();
        NightHandAction handAction;
        NightItemId? handItem;
        Vector3 handTarget;
        float handProgress, withdrawal;
        bool handPlaying, handFinishing, handReturning, handCommitted, equipmentRequested;

        internal void BeginHandAction(NightHandAction action, Vector3 worldPoint, NightItemId? item = null)
        {
            if (!handsCamera) return;
            if (!handStage) CreateWorkHands();
            ClearHandAction();
            handAction=action;
            handItem=item;
            handTarget=worldPoint;
            handProgress=withdrawal=0;
            handPlaying=true;
            handStage.gameObject.SetActive(true);
            SelectArticle();
            SetEquipmentAside(heldTorch);
            SetEquipmentAside(projector);
            RefreshHandCamera();
            DrawWorkHands();
        }

        internal void PoseHandAction(float progress)
        {
            if (!handPlaying || handFinishing || handReturning) return;
            handProgress=Mathf.Clamp01(progress);
            DrawWorkHands();
        }

        internal void FinishHandAction()
        {
            if (!handPlaying || handReturning) return;
            handFinishing=true;
            handCommitted=true;
        }

        internal void PlayHandBeat(NightHandAction action, Vector3 worldPoint, NightItemId? item = null)
        {
            BeginHandAction(action,worldPoint,item);
            FinishHandAction();
        }

        internal void CancelHandAction()
        {
            if (!handPlaying || handCommitted) return;
            handReturning=true;
        }

        internal void ClearHandAction()
        {
            handPlaying=handFinishing=handReturning=handCommitted=false;
            if (handStage) handStage.gameObject.SetActive(false);
            foreach (var renderer in stowedGear)
                if (renderer) renderer.forceRenderingOff=false;
            stowedGear.Clear();
            RefreshHandCamera();
        }

        void LateUpdate()
        {
            if (!handPlaying) return;
            float dt=Time.deltaTime;
            if (handReturning)
            {
                withdrawal=Mathf.MoveTowards(withdrawal,1,dt/(handCommitted?.31f:.21f));
                if (withdrawal>=1) { ClearHandAction(); return; }
            }
            else if (handFinishing)
            {
                handProgress=Mathf.MoveTowards(handProgress,1,dt/(handAction==NightHandAction.Deploy?.73f:.46f));
                if (handProgress>=1) handReturning=true;
            }
            DrawWorkHands();
        }

        void RefreshHandCamera()
        {
            if (handsCamera) handsCamera.enabled=handPlaying || (equipmentRequested && !InHideSpot);
        }

        void SetEquipmentAside(Transform mount)
        {
            if (!mount) return;
            foreach(var renderer in mount.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.forceRenderingOff) continue;
                renderer.forceRenderingOff=true;
                stowedGear.Add(renderer);
            }
        }

        void CreateWorkHands()
        {
            handStage=new GameObject("First person work hands").transform;
            handStage.SetParent(handsCamera.transform,false);
            handStage.gameObject.SetActive(false);
            handGear=handStage.gameObject.AddComponent<NightFieldGear>();
            rightWrist=CreateWrist(false,out rightGlove,out rightSleeve);
            leftWrist=CreateWrist(true,out leftGlove,out leftSleeve);
            handBounce=new GameObject("Sleeve bounce").AddComponent<Light>();
            handBounce.transform.SetParent(handStage,false);
            handBounce.transform.localPosition=new Vector3(-.16f,.19f,.12f);
            handBounce.type=LightType.Directional;
            handBounce.transform.localRotation=Quaternion.Euler(19,-29,0);
            handBounce.shadows=LightShadows.None;
            handBounce.cullingMask=1<<ViewModelLayer;
            handBounce.renderMode=LightRenderMode.ForcePixel;
            handBounce.range=1.25f;
            handBounce.color=new Color(1f,.84f,.63f);
            handBounce.intensity=1.05f;
        }

        Transform CreateWrist(bool left, out SkinnedMeshRenderer glove, out Transform sleeve)
        {
            var wrist=new GameObject(left?"Supporting wrist":"Working wrist").transform;
            wrist.SetParent(handStage,false);
            wrist.localScale=new Vector3(left?-.76f:.76f,.76f,.76f);
            var hand=handGear.Piece(wrist,"FieldGlove","WorkGlove");
            sleeve=new GameObject(left?"Supporting sleeve":"Working sleeve").transform;
            sleeve.SetParent(handStage,false);
            handGear.Piece(sleeve,"FieldGlove","DutySleeve");
            SetupHandRenderers(sleeve);
            glove=hand.GetComponentInChildren<SkinnedMeshRenderer>();
            if (glove) glove.updateWhenOffscreen=true;
            SetupHandRenderers(wrist);
            return wrist;
        }

        static void SetupHandRenderers(Transform root)
        {
            foreach(var part in root.GetComponentsInChildren<Transform>(true)) part.gameObject.layer=ViewModelLayer;
            foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                renderer.lightProbeUsage=LightProbeUsage.Off;
            }
            foreach(var collider in root.GetComponentsInChildren<Collider>(true)) collider.enabled=false;
        }

        Transform GetArticle(string name, NightItemId? supply=null)
        {
            if (articles.TryGetValue(name,out var existing)) return existing;
            var holder=new GameObject("Held "+name).transform;
            holder.SetParent(handStage,false);
            if (supply.HasValue) handGear.Supply(holder,supply.Value);
            else handGear.Piece(holder,"FieldTools",name);
            articles.Add(name,holder);
            SetupHandRenderers(holder);
            return holder;
        }

        void SelectArticle()
        {
            if (article) article.gameObject.SetActive(false);
            if (pencil) pencil.gameObject.SetActive(false);
            string part = handItem switch
            {
                NightItemId.BrineSample => "Core",
                NightItemId.Cylinder => "Cylinder",
                NightItemId.MonitorKey or NightItemId.StaffKey or NightItemId.LinenKey or NightItemId.UplinkKey => "Key",
                NightItemId.PlaybackCard => "Card",
                NightItemId.RelayFuse => "Fuse",
                _ => null
            };
            if (part==null && !handItem.HasValue) part=handAction switch
            {
                NightHandAction.Unlock => "Key", NightHandAction.Repair => "Driver",
                NightHandAction.Radio => "Handset", NightHandAction.Deploy => "Core", _ => null
            };
            if (part!=null) article=GetArticle(part);
            else if (handItem.HasValue) article=GetArticle(handItem.Value.ToString(),handItem);
            else if (handAction == NightHandAction.Sign) article=GetArticle("Sheet");
            else if (handAction==NightHandAction.Haul) article=GetArticle("Counterweight",NightItemId.Counterweight);
            else article=null;
            if (article) article.gameObject.SetActive(true);
            if (handAction==NightHandAction.Sign)
            {
                pencil=GetArticle("Pencil");
                if (!autograph)
                {
                    var stroke = new GameObject("Receipt pencil stroke") {layer=ViewModelLayer};
                    stroke.transform.SetParent(article,false);
                    autograph=stroke.AddComponent<LineRenderer>();
                    autograph.useWorldSpace=false;
                    autograph.widthMultiplier=.0017f;
                    autograph.numCornerVertices=2;
                    autograph.sharedMaterial=handGear.Graphite;
                    autograph.shadowCastingMode=ShadowCastingMode.Off;
                }
                autograph.positionCount=0;
            }
        }

        static float Sweep(float start,float end,float value) => Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(start,end,value));

        Vector3 BenchContact()
        {
            // Project through the world lens and then the hands lens; player FOV can be changed independently.
            var uv=Eyes.GetComponent<Camera>().WorldToViewportPoint(handTarget);
            if(uv.z<=0) uv=new Vector3(.5f,.45f,.48f);
            uv.x=Mathf.Clamp(uv.x,.17f,.83f);
            uv.y=Mathf.Clamp(uv.y,.20f,.75f);
            uv.z=Mathf.Lerp(.47f,.57f,Mathf.InverseLerp(.35f,2f,uv.z));
            return handsCamera.transform.InverseTransformPoint(handsCamera.ViewportToWorldPoint(uv));
        }

        static void Morph(SkinnedMeshRenderer glove,float grip,float pinch,float point)
        {
            if(!glove) return;
            var mesh=glove.sharedMesh;
            for(int i=0;i<mesh.blendShapeCount;i++)
            {
                string key=mesh.GetBlendShapeName(i);
                float weight=key.EndsWith("grip")?grip:key.EndsWith("pinch")?pinch:key.EndsWith("point")?point:0;
                glove.SetBlendShapeWeight(i,weight*100f);
            }
        }

        static Vector3 SignatureAt(float t)
        {
            float curl=Mathf.Sin(t*Mathf.PI*4)-.50f*Mathf.Sin(t*Mathf.PI*8);
            return new Vector3(-.042f+.078f*t,.004f,-.016f+.009f*curl);
        }

        static void PoseSleeve(Transform sleeve,Vector3 wrist,bool left)
        {
            // Keep the elbow low even when the wrist pronates to turn a key.
            var elbow=new Vector3(left?-.35f:.35f,-.39f,.15f);
            var arm=wrist-elbow;
            sleeve.SetLocalPositionAndRotation(wrist,Quaternion.LookRotation(arm,Vector3.up));
            sleeve.localScale=new Vector3(left?-.72f:.72f,.71f,Mathf.Clamp(arm.magnitude/.38f,.62f,1.18f));
        }

        void DrawWorkHands()
        {
            float p=handProgress, reach=Sweep(0,.55f,p), work=Sweep(.52f,.91f,p);
            float pull=Sweep(.0f,1f,withdrawal);
            Vector3 contact=BenchContact();
            bool carrying=handAction is NightHandAction.Deploy or NightHandAction.Haul ||
                handItem is NightItemId.Counterweight or NightItemId.BrineSample;
            bool inspecting=handAction==NightHandAction.Sign || (handAction==NightHandAction.Read && article);
            bool paired=carrying || inspecting;
            leftWrist.gameObject.SetActive(paired);
            leftSleeve.gameObject.SetActive(paired);
            Vector3 rest=new(.245f,-.345f,.295f);
            Vector3 loadRest=new(.012f,-.25f,.36f);
            Vector3 wrist, other=Vector3.zero, piece=Vector3.zero;
            Quaternion rotation, otherRotation=Quaternion.identity, pieceRotation=Quaternion.identity;
            float grip=0,pinch=0,point=0,offGrip=.58f;
            if (carrying)
            {
                bool lifting=handAction is NightHandAction.Take or NightHandAction.Haul;
                float lift=lifting?1f-Sweep(.52f,1f,p):reach;
                piece=Vector3.Lerp(loadRest,contact+new Vector3(0,-.044f,-.035f),lift);
                piece.y+=.031f*Mathf.Sin(lift*Mathf.PI);
                pieceRotation=Quaternion.Euler(-36+9*lift, -18-7*lift, -4+3*lift);
                float spread=.141f;
                wrist=piece+pieceRotation*new Vector3(spread,-.032f,-.059f);
                other=piece+pieceRotation*new Vector3(-spread,-.032f,-.059f);
                rotation=Quaternion.Euler(-12,-22,-52);
                otherRotation=Quaternion.Euler(-12,22,52);
                grip=offGrip=.80f;
                if (handAction==NightHandAction.Deploy)
                {
                    // The left hand carries the weight while the right thumb seats and rolls the brass keeper.
                    float seat=Sweep(.51f,.75f,p);
                    wrist=Vector3.Lerp(wrist,piece+pieceRotation*new Vector3(.084f,.030f,-.079f),seat);
                    rotation=Quaternion.Euler(9,-43,-34+53*work);
                    grip=.74f*(1-seat);pinch=.89f*seat;
                    piece.y-=.009f*work;
                }
                if (lifting)
                {
                    wrist=Vector3.Lerp(rest,wrist,reach);
                    other=Vector3.Lerp(new(-rest.x,rest.y,rest.z),other,reach);
                    if(article)article.gameObject.SetActive(p > NightTarget.LiftGrip && (!handReturning || handCommitted));
                }
            }
            else if (inspecting)
            {
                piece=Vector3.Lerp(contact+new Vector3(-.015f,-.092f,-.040f),new Vector3(.035f,-.048f,.49f),reach);
                pieceRotation=Quaternion.Euler(-47,-9,2);
                otherRotation=Quaternion.Euler(-9,17,31);
                other=piece+pieceRotation*new Vector3(-.095f,.011f,-.032f)-otherRotation*new Vector3(.035f,-.016f,.09f);
                if(handAction==NightHandAction.Sign)
                {
                    Vector3 nibLocal=SignatureAt(work);
                    Vector3 nib=piece+pieceRotation*nibLocal;
                    var penAngle=Quaternion.LookRotation(pieceRotation*new Vector3(-.59f,-.77f,.29f),Vector3.up);
                    pencil.gameObject.SetActive(true);
                    pencil.SetLocalPositionAndRotation(nib-penAngle*Vector3.forward*.092f,penAngle);
                    rotation=Quaternion.Euler(-5,-44,-23);
                    wrist=pencil.localPosition+penAngle*Vector3.forward*.061f-rotation*new Vector3(-.034f,-.029f,.091f);
                    pinch=.97f;
                    int steps=work<=0?0:Mathf.Max(2,Mathf.CeilToInt(work*24)+1);
                    autograph.positionCount=steps;
                    for(int i=0;i<steps;i++) autograph.SetPosition(i,SignatureAt(Mathf.Min(work,i/24f)));
                }
                else
                {
                    wrist=piece+pieceRotation*new Vector3(.098f,.006f,-.032f);
                    rotation=Quaternion.Euler(-9,-18,-31);pinch=.78f;
                }
                other=Vector3.Lerp(new(-rest.x,rest.y,rest.z),other,reach);
                wrist=Vector3.Lerp(rest,wrist,reach);offGrip=.57f;
            }
            else
            {
                Vector3 contactOffset = handAction switch
                {
                    NightHandAction.Unlock or NightHandAction.Insert => new(.060f,-.015f,-.181f),
                    NightHandAction.Repair => new(.080f,-.025f,-.205f),
                    NightHandAction.Radio => new(.094f,-.040f,-.128f),
                    _ => new(.043f,-.035f,-.161f)
                };
                wrist=Vector3.Lerp(rest,contact+contactOffset,reach);
                wrist.y+=.015f*Mathf.Sin(Mathf.PI*reach);
                float pitch=-15f,yaw=-19f,roll=-19f;
                switch(handAction)
                {
                    case NightHandAction.Unlock:
                        wrist.z+=.029f*work;roll-=67f*Sweep(.59f,.92f,p);pinch=.86f;break;
                    case NightHandAction.Insert:
                        wrist.z+=.048f*work;pinch=.81f;roll-=11f*work;break;
                    case NightHandAction.Turn:
                        float angle=(work-.5f)*2.70f;
                        wrist+=new Vector3(.045f*Mathf.Sin(angle),.039f*Mathf.Cos(angle)-.022f,0)*reach;
                        grip=.86f*reach;roll+=67f*work;break;
                    case NightHandAction.Repair:
                        roll+=26f*Mathf.Sin(work*Mathf.PI*3f);wrist.z+=.009f*Mathf.Sin(work*Mathf.PI*3f);
                        grip=.81f;break;
                    case NightHandAction.Radio:
                        wrist=Vector3.Lerp(wrist,new(.17f,-.062f,.285f),work);
                        roll+=35*work;pitch-=23*work;grip=.83f*reach;break;
                    case NightHandAction.Take:
                        wrist=Vector3.Lerp(wrist,new(.14f,-.111f,.329f),work*.92f);
                        grip=.79f*Sweep(.32f,.65f,p);
                        if(article)article.gameObject.SetActive(p>.38f);
                        break;
                    case NightHandAction.Place:
                        wrist.z+=.027f*work;grip=.74f*(1f-.86f*work);break;
                    case NightHandAction.Read:
                        point=.73f*reach;
                        wrist.x+=work*.050f;
                        wrist.z+=.012f*work;
                        roll-=21f*work;break;
                    case NightHandAction.Push:
                        wrist.z+=.065f*work;roll+=15*work;point=.15f*reach;break;
                    default:
                        wrist.z+=.020f*Mathf.Sin(work*Mathf.PI);point=.90f*reach;break;
                }
                rotation=Quaternion.Euler(pitch,yaw,roll);
                piece=wrist+rotation*new Vector3(-.034f,-.020f,.117f);
                pieceRotation=rotation;
                if(handAction==NightHandAction.Unlock)
                {
                    var slide=Sweep(.25f,.72f,p);
                    var turn=Sweep(.66f,.94f,p);
                    pieceRotation=Quaternion.Euler(-8f,-61f,-16f-62f*turn);
                    var hole=contact+new Vector3(0,0,-.008f);
                    var atLock=hole-pieceRotation*Vector3.forward*(.071f+.035f*(1-slide));
                    piece=Vector3.Lerp(new(.134f,-.204f,.36f),atLock,Sweep(0,.55f,p));
                    rotation=Quaternion.Euler(-7,-51,-27-42*turn);
                    wrist=piece+pieceRotation*new Vector3(.002f,0,-.023f)-rotation*new Vector3(-.034f,-.029f,.091f);
                    pinch=1;
                }
                if(handAction==NightHandAction.Radio) pieceRotation*=Quaternion.Euler(-24,12,-8);
            }

            // On release the fingers open first. An interrupted placement returns with its item.
            bool leave = handCommitted && handAction is (NightHandAction.Place or NightHandAction.Insert or NightHandAction.Deploy);
            Vector3 back=new(.08f,-.24f,-.07f);
            wrist+=back*pull;
            other+=new Vector3(-back.x,back.y,back.z)*pull;
            rightWrist.SetLocalPositionAndRotation(wrist,rotation);
            PoseSleeve(rightSleeve,wrist,false);
            if(paired)
            {
                leftWrist.SetLocalPositionAndRotation(other,otherRotation);
                PoseSleeve(leftSleeve,other,true);
            }
            float open=leave?1-Sweep(0,.47f,withdrawal):1f;
            Morph(rightGlove,grip*open,pinch*open,point);
            if(paired) Morph(leftGlove,offGrip*open,0,0);
            if(article)
            {
                if(leave && withdrawal>.17f) article.gameObject.SetActive(false);
                article.SetLocalPositionAndRotation(piece+(leave?Vector3.zero:back*pull),pieceRotation);
            }
            if (pencil && pencil.gameObject.activeSelf) pencil.localPosition+=back*pull;
        }
    }
}

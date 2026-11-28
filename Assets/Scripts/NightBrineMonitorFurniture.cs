using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AfterHours
{
    internal sealed partial class NightWorld
    {
        void DressPlaybackDesk(Transform hut)
        {
            monitorDeck=hut.gameObject.AddComponent<NightBrineMonitorDeck>();
            var frame=BrineInquiry.Display;
            var pc=BrineInquiry.Computer;
            var enamel=Trim(pc,paintedIron);
            var steelwork=Trim(pc,steel);
            var chrome=Trim(pc,brass);
            var shell=Group("东堤巡检显像管",hut,frame);
            var iron=monitorDeck.Own(new Material(paintedIron){color=new Color(.42f,.46f,.40f),name="机架灰绿漆"});
            var blue=monitorDeck.Own(new Material(paintedIron){color=new Color(.13f,.34f,.49f),name="巡堤 B 板漆线"});
            var rubber=monitorDeck.Own(Material(new Color(.056f,.062f,.054f)));
            rubber.SetFloat("_Glossiness",.22f);
            var ivory=monitorDeck.Own(new Material(steel){color=new Color(.63f,.63f,.50f)});
            var amber=monitorDeck.Own(Material(new Color(.55f,.31f,.09f)));
            amber.EnableKeyword("_EMISSION");
            amber.SetColor("_EmissionColor",new Color(1.8f,.70f,.16f));
            void Fixed(string name,Vector3 p,Vector3 size,Material m) => Decor(name,p,size,m,hut);

            var housing=Group("深背机壳与显像管压边",shell,frame);
            var body=MakeReceiverShell();
            housing.gameObject.AddComponent<MeshFilter>().sharedMesh=monitorDeck.Own(body);
            housing.gameObject.AddComponent<MeshRenderer>().sharedMaterial=iron;
            var glass=Group("弧形厚玻璃",shell,frame);
            glass.gameObject.AddComponent<MeshFilter>().sharedMesh=monitorDeck.Own(MakeTubeGlass());
            var glassSkin=glass.gameObject.AddComponent<MeshRenderer>();
            glassSkin.shadowCastingMode=ShadowCastingMode.Off;

            // The cabinet is seated on angle iron bolted to the wall; the operator can see underneath.
            float shelf=frame.y-.557f;
            steelwork.Box(new(frame.x,shelf,-2.10f),new(1.77f,.055f,.87f));
            foreach(float x in new[]{frame.x-.64f,frame.x+.64f})
            {
                enamel.Box(new(x,shelf-.15f,-1.72f),new(.057f,.35f,.084f));
                enamel.Pipe(new(x,shelf-.29f,-1.77f),new(x,shelf-.035f,-2.32f),.024f,6);
            }
            var warning=frame+new Vector3(.06f,-.565f,-.122f);
            Fixed("架沿上的旧封签",warning,new(1.13f,.081f,.007f),ivory);
            ScreenText(BrineInquiry.DisplayWarning,hut,warning+Vector3.back*.0055f,1.04f,.062f,new(.36f,.105f,.075f));
            for(int i=0;i<18;i++)
            {
                float x=frame.x-.54f+i*.063f;
                enamel.Box(new(x,frame.y+.520f,-2.13f),new(.036f,.021f,.19f));
            }
            for(int i=0;i<14;i++)
                chrome.Box(frame+new Vector3(-.40f+.064f*i,-.482f,-.062f),new(.035f,.010f,.013f));

            var bodyDeck=Decor("巡检放像机底盘",pc+new Vector3(0,-.09f,.015f),new(1.12f,.293f,.46f),iron,hut);
            Surface(bodyDeck,iron,.36f);
            Fixed("回放盒带入口",pc+new Vector3(0,-.025f,-.227f),new(.49f,.066f,.025f),rubber);
            steelwork.Box(pc+new Vector3(0,-.021f,-.244f),new(.412f,.024f,.012f));
            var lid=Group("卡匣检修盖铰链",hut,pc+new Vector3(-.15f,.068f,.153f));
            Decor("掀起的烟熏盖",lid.position+new Vector3(0,0,-.127f),new(.58f,.024f,.265f),iron,lid);
            enamel.Box(pc+new Vector3(-.15f,.061f,.007f),new(.55f,.016f,.235f));
            chrome.Pipe(lid.position+Vector3.left*.27f,lid.position+Vector3.right*.27f,.020f,12);
            for(int i=0;i<13;i++)
                steelwork.Box(pc+new Vector3(.196f+.021f*i,.065f,.079f),new(.010f,.010f,.18f));
            var patch=Group("插入终端的板卡",hut,pc+new Vector3(-.15f,.079f,.012f));
            var donor=Group("备用板托架",hut,BrineInquiry.Recorder+new Vector3(.12f,.04f,-.016f));
            DressPatchCard(patch,blue,rubber,ivory);
            DressPatchCard(donor,blue,rubber,ivory);
            Fixed("与板沿齐平的蓝记号",pc+new Vector3(-.27f,.072f,-.094f),new(.050f,.005f,.028f),blue);
            var tag=BrineInquiry.Recorder+new Vector3(.305f,-.208f,0);
            var donorLabel=Decor("西架拆件牌",tag,new(.012f,.087f,.34f),ivory,hut);
            ScreenText("拆件   B",hut,donorLabel.transform.position+Vector3.right*.010f,.28f,.065f,new(.15f,.14f,.12f)).transform.rotation=Quaternion.Euler(0,-90,0);
            donor.rotation=Quaternion.Euler(0,90,0);
            monitorDeck.Mount(game,lid,donor,patch);

            var playKey=Group("放像键导轨",hut,BrineInquiry.TapeKey);
            Decor("放像键",playKey.position,new(.082f,.060f,.050f),ivory,playKey);
            Fixed("现场输入键",BrineInquiry.LiveKey,new(.073f,.059f,.048f),rubber);
            ScreenText("放像 ▶",hut,BrineInquiry.TapeKey+new Vector3(0,-.049f,-.026f),.16f,.051f,new(.9f,.85f,.65f));
            ScreenText("现场",hut,BrineInquiry.LiveKey+new Vector3(0,-.049f,-.026f),.13f,.049f,new(.84f,.84f,.72f));

            var rack=frame+new Vector3(1.07f,-.05f,.057f);
            Fixed("巡检通道插线盘",rack+Vector3.forward*.11f,new(.54f,.99f,.24f),iron);
            var online=Group("巡检回放屏",hut,rack);
            var lamps=new Renderer[4];
            var textColor=new Color(.86f,.84f,.68f);
            for(int i=0;i<4;i++)
            {
                var row=rack+new Vector3(0,.296f-.160f*i,-.023f);
                Fixed("压边纸签槽",row,new(.353f,.086f,.014f),rubber);
                Fixed("褪黄的机位纸签",row+Vector3.back*.008f,new(.341f,.077f,.005f),ivory);
                ScreenText(BrineRoute.Marks[i].Place,online,row+Vector3.back*.0125f,.321f,.059f,new(.105f,.10f,.079f));
                lamps[i]=Decor("巡检机位指示灯",row+Vector3.left*.209f,new(.027f,.028f,.021f),rubber,online).GetComponent<Renderer>();
            }
            ScreenText("巡堤  B",online,rack+new Vector3(0,-.345f,-.040f),.24f,.065f,textColor);
            var counter=ScreenText("PLAY    01          0347",online,frame+new Vector3(0,-.27f,-.079f),.82f,.045f,new(.67f,.79f,.70f));
            var reel=Group("磁带计数轮",hut,pc+new Vector3(.35f,-.021f,-.24f));
            var wheel=new DetailMesh(.15f);
            for(int n=0;n<10;n++)
            {
                float a=n*Mathf.PI/5;
                var dir=new Vector3(Mathf.Sin(a),Mathf.Cos(a),0);
                wheel.Pipe(reel.position+dir*.016f,reel.position+dir*.031f,.0028f,6);
            }
            wheel.Place(reel,"刻痕",brass);
            var glow=new GameObject("荧光面反照台沿").AddComponent<Light>();
            glow.transform.SetParent(hut,false); glow.transform.position=frame+new Vector3(0,-.15f,-.34f);
            glow.type=LightType.Point; glow.color=new Color(.63f,.81f,.76f); glow.range=2.0f;
            glow.shadows=LightShadows.None; glow.enabled=false;
            monitorFilm=hut.gameObject.AddComponent<NightBrineMonitor>();
            monitorFilm.Attach(game,glassSkin,counter,lamps,rubber,amber,playKey,reel,glow);

            // The line drops down the rack and loops back into the input sockets on the deck.
            foreach(float shift in new[]{0f,.084f})
            {
                var plug=rack+new Vector3(.12f+shift,-.436f,-.015f);
                chrome.Pipe(plug,plug+Vector3.back*.075f,.022f,10);
                Vector3 last=plug+Vector3.back*.075f;
                var end=pc+new Vector3(.47f+shift*.6f,.055f,.140f);
                for(int seg=1;seg<=12;seg++)
                {
                    float t=seg/12f;
                    var p=Vector3.Lerp(plug+Vector3.back*.075f,end,t);
                    p.y-=.20f*Mathf.Sin(t*Mathf.PI); p.z-=.055f*Mathf.Sin(t*Mathf.PI);
                    enamel.Pipe(last,p,.012f,7); last=p;
                }
            }
            DressCrewPhoto(hut,ivory);
        }

        void DressCrewPhoto(Transform hut,Material card)
        {
            var at=BrineInquiry.CrewPicture;
            var photo=Resources.Load<Texture2D>("Surfaces/EastShiftCrew");
            float width=.62f, height=photo?width*photo.height/photo.width:.40f;
            var clip=Group("交班照片夹",hut,at+Vector3.forward*.024f);
            var clamp=Trim(at,brass);
            clamp.Box(at+new Vector3(0,height*.5f+.038f,.013f),new(.077f,.057f,.062f));
            clamp.Pipe(at+new Vector3(-.047f,height*.5f+.014f,-.019f),at+new Vector3(.047f,height*.5f+.014f,-.019f),.010f);
            // Pull away from the wall before turning. The back stays readable until the next touch.
            Decor("洗印纸边",at,new(width+.028f,height+.032f,.005f),card,clip);
            var print=monitorDeck.Own(Material(Color.white));
            print.mainTexture=photo; print.SetFloat("_Glossiness",.22f);
            var face=GameObject.CreatePrimitive(PrimitiveType.Quad);
            face.name="留存的全班合影"; face.GetComponent<Collider>().enabled=false;
            face.transform.SetParent(clip,false); face.transform.position=at+Vector3.back*.004f;
            face.transform.localScale=new(width,height,1);face.GetComponent<Renderer>().sharedMaterial=print;
            var back=ScreenText("给拍照的人留个座。\n七月十七",clip,at+Vector3.forward*.005f,width*.84f,height*.48f,new(.19f,.17f,.12f));
            back.transform.localRotation=Quaternion.Euler(0,180,-3);
            monitorDeck.ClipPhoto(clip);
        }

        internal void FlipMonitorPhoto() => monitorDeck.FlipPhoto();

        void DressPatchCard(Transform part,Material substrate,Material insulator,Material label)
        {
            var p=part.position;
            Decor("蓝漆回放板",p,new(.25f,.012f,.172f),substrate,part);
            var traces=new DetailMesh(.14f);
            for(int n=0;n<17;n++)
            {
                var at=p+new Vector3(-.100f+.012f*n,.007f,.072f);
                traces.Box(at,new(.006f,.002f,.027f));
                traces.Box(at+new Vector3(0,0,-.032f),new(.0019f,.002f,.043f));
            }
            traces.Place(part,"金手指与铜箔走线",brass);
            var chips=new DetailMesh(.17f);
            for(int i=0;i<5;i++)
                chips.Box(p+new Vector3(-.083f+.039f*i,.014f,.006f),new(.023f,.014f,.053f));
            chips.Place(part,"解码集成块",insulator);
            Decor("维修纸签",p+new Vector3(-.056f,.008f,-.055f),new(.099f,.003f,.027f),label,part);
        }

        static Mesh MakeReceiverShell()
        {
            var verts=new List<Vector3>(); var uv=new List<Vector2>(); var triangles=new List<int>();
            // Section through the rolled bezel, flared face, deep tapered cabinet and back plate.
            var rings=new[]{new Vector3(.523f,.392f,-.025f),new(.553f,.421f,-.067f),new(.647f,.516f,-.064f),
                new(.694f,.543f,-.018f),new(.697f,.536f,.18f),new(.527f,.403f,.57f),new(.500f,.383f,.59f)};
            const int sides=64;
            foreach(var ring in rings)
                for(int j=0;j<sides;j++)
                {
                    float a=j*2*Mathf.PI/sides, x=Mathf.Cos(a),y=Mathf.Sin(a);
                    var v=new Vector3(ring.x*Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),.25f),
                        ring.y*Mathf.Sign(y)*Mathf.Pow(Mathf.Abs(y),.25f),ring.z);
                    verts.Add(v); uv.Add(new(v.x+v.z,v.y+v.z));
                }
            for(int r=1;r<rings.Length;r++)
                for(int j=0;j<sides;j++)
                {
                    int a=(r-1)*sides+j,b=(r-1)*sides+(j+1)%sides;
                    triangles.Add(a);triangles.Add(b);triangles.Add(b+sides);
                    triangles.Add(a);triangles.Add(b+sides);triangles.Add(a+sides);
                }
            var mesh=new Mesh{name="压弯钢壳"}; mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();mesh.RecalculateTangents();return mesh;
        }

        static Mesh MakeTubeGlass()
        {
            const int columns=32,rows=24;
            var v=new Vector3[(columns+1)*(rows+1)]; var uv=new Vector2[v.Length];
            var triangles=new int[columns*rows*6]; int t=0;
            for(int y=0;y<=rows;y++)
                for(int x=0;x<=columns;x++)
                {
                    float u=x/(float)columns,s=y/(float)rows,dx=2*u-1,dy=2*s-1;
                    int i=y*(columns+1)+x;
                    v[i]=new Vector3(.548f*dx*(1-.062f*Mathf.Pow(Mathf.Abs(dy),8)),
                        .416f*dy*(1-.062f*Mathf.Pow(Mathf.Abs(dx),8)),-.007f-.057f*(1-dx*dx)*(1-dy*dy));
                    uv[i]=new(u,s);
                    if(y==rows || x==columns) continue;
                    triangles[t++]=i;triangles[t++]=i+columns+1;triangles[t++]=i+1;
                    triangles[t++]=i+1;triangles[t++]=i+columns+1;triangles[t++]=i+columns+2;
                }
            var mesh=new Mesh{name="显像管前玻璃"};mesh.vertices=v;mesh.uv=uv;mesh.triangles=triangles;
            mesh.RecalculateNormals();return mesh;
        }
    }
}

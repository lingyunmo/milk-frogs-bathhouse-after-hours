using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace AfterHours
{
    internal sealed partial class NightWorld
    {
        readonly List<Object> foreshoreAssets = new();

        // The quay used by the player ends at z=-35.70. Everything beyond its coping is scenery.
        void DressEastForeshore(Transform yard)
        {
            var bank = Group("东堤外港", yard, Vector3.zero);
            var stone = BankMaterial(plaster, new(.46f, .49f, .45f), "河滩块石");
            var mud = BankMaterial(asphalt, new(.39f, .45f, .37f), "潮间带淤石");
            var bankShader=Resources.Load<Shader>("EastRiverBank");
            Material DistantBank(Material source,Color tint,string label)
            {
                if(!bankShader) return BankMaterial(source,tint,label);
                var distant=new Material(bankShader) {name=label,mainTexture=source.mainTexture,color=tint};
                foreshoreAssets.Add(distant);
                return distant;
            }
            var earth = DistantBank(asphalt,new(.17f,.22f,.20f),"背风土堤");
            var silt = DistantBank(asphalt,new(.155f,.187f,.17f),"河口青泥");
            var farStone = DistantBank(plaster,new(.24f,.255f,.24f),"对岸湿驳石");
            var thicket = DistantBank(wood,new(.115f,.154f,.14f),"堤背杂林");
            var iron = BankMaterial(paintedIron, new(.46f, .50f, .49f), "港机铅灰漆");
            var timber = BankMaterial(wood, new(.55f, .48f, .39f), "沥水旧木");
            var riverShader = Resources.Load<Shader>("EastRiverWater");
            var water = new Material(riverShader ? riverShader : Shader.Find("Standard")) { name="外港潮水" };
            foreshoreAssets.Add(water);
            if (!riverShader) water.color = new(.062f,.10f,.11f);

            float Grain(float x) => Mathf.PerlinNoise(x * .069f, 6.28f);
            float Foot(float x) => -40.6f - 2.8f * Grain(x) - 1.25f * Mathf.Sin(x * .10f);
            float Opposite(float x) => -82 - 5 * Mathf.Sin(x * .053f) - 3 * Grain(x);
            Vector2 Near(float x,int row)
            {
                float foot = Foot(x), n = Grain(x);
                return row switch
                {
                    0 => new(-.032f, -35.66f),
                    1 => new(-.22f - n * .07f, -36.13f - .21f * n),
                    2 => new(-.85f - Grain(x+16) * .28f, Mathf.Lerp(-36,foot,.44f)),
                    3 => new(-1.64f - .22f * n, foot),
                    _ => new(-3.05f, foot - 2 - 1.7f * Grain(x-5))
                };
            }
            ForeshoreRibbon(bank, "堤脚沉降的干砌块石", stone, 4, Near, 1.85f);
            ForeshoreRiprap(bank, stone, Near);
            ForeshoreRibbon(bank, "近水线湿滩", mud, 2, (x,r)=>Near(x,r+3), 1.55f);
            ForeshoreRibbon(bank, "外港水面", water, 2,
                (x,r)=>new(-2.05f,r==0?Foot(x)+.6f:Opposite(x)-4), 4, false);
            Vector2 Far(float x,int row)
            {
                float s=Opposite(x), n=Grain(x);
                return row switch
                {
                    0 => new(-2.85f,s + 2.8f),
                    1 => new(-1.42f + .27f*n,s-.13f),
                    2 => new(.74f+.36f*n,s-3.8f),
                    3 => new(2.10f+.48f*n,s-8.0f),
                    4 => new(2.1f+.47f*n,s-25.5f),
                    5 => new(7.6f+5.7f*Mathf.PerlinNoise(x*.031f, 3.7f),s-37),
                    6 => new(6.5f+3.6f*Mathf.PerlinNoise(x*.043f, 1.4f),s-50),
                    7 => new(10.7f+5.5f*Mathf.PerlinNoise(x*.019f, 11.3f),s-64),
                    _ => new(5f,s-81)
                };
            }
            ForeshoreRibbon(bank,"对岸驳岸",silt,3,Far,2.45f);
            ForeshoreRibbon(bank,"防洪土堤和背后的丘陵",earth,7,(x,r)=>Far(x,r+2),3.15f);
            ForeshoreTrees(bank,thicket,Far);
            var piles=new DetailMesh(.72f);
            var masonry=new DetailMesh(1.9f);
            var steelwork=new DetailMesh(.85f);
            var lamps=new DetailMesh(.23f);
            float QuayDeck(float x)
            {
                // A masonry face holds back the high ground behind the working berths.
                float z=Opposite(x);
                masonry.Box(new(x,.0f,z-4),new(18.2f,4.95f,11));
                for (int i=0;i<5;i++)
                {
                    float px=x-7.0f+i*3.4f;
                    piles.Box(new(px,-.04f,z+1.60f),new(.34f,4.6f,.39f));
                }
                return z+1.45f;
            }
            float berth=QuayDeck(249.5f);
            if (riverShader)
            {
                water.SetVector("_BerthLightA",new Vector4(238,2.47f,berth-1,1));
                water.SetVector("_BerthLightB",new Vector4(252.5f,2.47f,berth-1,1));
            }
            QuayDeck(232.8f);
            QuayCrane(steelwork,new(246.0f,2.48f,berth-3.8f));
            StreetRoomProp(bank,"tool-shed","起重机旁的机修工棚",new(242,2.48f,berth-8.4f),new(9,4.3f,6),180,false);
            float berth2=QuayDeck(286);
            DrawTank(steelwork,new(282.5f,2.45f,berth2-10),2.9f,5.3f);
            DrawTank(steelwork,new(290.3f,2.45f,berth2-9),2.05f,4.2f);
            StreetRoomProp(bank,"tool-shed","钢索堆场",new(264.0f,2.56f,Opposite(264)-16),new(15,5.5f,7),171,false);
            foreach (var light in new[]{new Vector3(238,2.47f,berth-1),new Vector3(252.5f,2.47f,berth-1),
                        new Vector3(287,2.47f,berth2-1)})
            {
                var top=light+new Vector3(0,2.90f,.72f);
                steelwork.Pipe(light,light+Vector3.up*3.25f,.064f,8);
                steelwork.Pipe(light+Vector3.up*3.25f,top+Vector3.up*.16f,.050f,8);
                steelwork.Box(top+Vector3.up*.14f,new(.52f,.13f,.46f));
                lamps.Box(top+Vector3.up*.055f,new(.34f,.064f,.30f));
            }
            var lampGlass=BankMaterial(emergencyGlass,new(.79f,.68f,.47f),"码头货灯琥珀玻璃");
            if(lampGlass.HasProperty("_EmissionColor"))
            {
                lampGlass.EnableKeyword("_EMISSION");
                lampGlass.SetColor("_EmissionColor",new Color(.63f,.40f,.16f)*1.20f);
            }
            ForeshoreJetty(piles,steelwork);
            PlaceForeshore(bank,masonry,"货场驳岸与系泊墩",farStone);
            PlaceForeshore(bank,piles,"近岸跳板与对岸防撞木",timber);
            PlaceForeshore(bank,steelwork,"门机、储罐和系缆桩",iron);
            PlaceForeshore(bank,lamps,"隔河货灯",lampGlass);
        }

        Material BankMaterial(Material source, Color tint, string label)
        {
            var copy = new Material(source) {name=label};
            if(copy.HasProperty("_Color")) copy.color *= tint;
            foreshoreAssets.Add(copy);
            return copy;
        }

        void ForeshoreRibbon(Transform parent,string label,Material material,int rows,
            Func<float,int,Vector2> profile,float repeat,bool cast=true)
        {
            const int columns=111;
            var p=new Vector3[columns*rows];
            var uv=new Vector2[p.Length];
            var ix=new int[(columns-1)*(rows-1)*6];
            int next=0;
            for(int col=0;col<columns;col++)
            {
                float x=35+col*3.75f;
                for(int row=0;row<rows;row++)
                {
                    Vector2 yz=profile(x,row);
                    int i=col*rows+row;
                    p[i]=new(x,yz.x,yz.y);
                    uv[i]=new Vector2(x,yz.y-.35f*yz.x)/repeat;
                    if(row==0||col==0) continue;
                    ix[next++]=i-rows-1; ix[next++]=i-1; ix[next++]=i;
                    ix[next++]=i-rows-1; ix[next++]=i; ix[next++]=i-rows;
                }
            }
            AddBankMesh(parent,label,material,new Mesh {name=label, vertices=p, uv=uv, triangles=ix},cast);
        }

        void ForeshoreRiprap(Transform parent,Material dryStone,Func<float,int,Vector2> profile)
        {
            // Lock the toe of the embankment with different-sized fractured stones. Sink the soles
            // into the same interpolated slope the player sees; all pieces submit as one renderer.
            var random=new System.Random(842);
            float Sample()=>(float)random.NextDouble();
            var points=new List<Vector3>(); var coords=new List<Vector2>(); var faces=new List<int>();
            void Vertex(Vector3 v)
            {
                points.Add(v);
                coords.Add(new(v.x*.69f,(v.z+v.y*.71f)*.69f));
            }
            void Facet(Vector3 a,Vector3 b,Vector3 c)
            {
                int first=points.Count;
                Vertex(a); Vertex(b); Vertex(c);
                faces.Add(first);faces.Add(first+1);faces.Add(first+2);
            }
            for(int row=1;row<=3;row++)
            {
                float x=172+Sample();
                while(x<341)
                {
                    Vector2 face=Vector2.Lerp(profile(x,row),profile(x,row+1),.07f+.83f*Sample());
                    var centre=new Vector3(x,face.x-.12f,face.y);
                    float rx=.24f+.58f*Sample(), rz=.22f+.29f*Sample(), height=.18f+.23f*Sample();
                    int sides=5+(int)(Sample()*3);
                    var baseRing=new Vector3[sides];var upperRing=new Vector3[sides];
                    float yaw=Sample()*6.28f;
                    var crown=centre+new Vector3((Sample()-.5f)*rx,height+.035f,(Sample()-.5f)*rz);
                    for(int k=0;k<sides;k++)
                    {
                        float angle=yaw+Mathf.PI*2*(k+.15f*Sample())/sides;
                        var d=new Vector3(Mathf.Cos(angle)*rx*(.83f+.2f*Sample()),0,Mathf.Sin(angle)*rz);
                        baseRing[k]=centre+d-Vector3.up*.22f;
                        upperRing[k]=centre+d*(.64f+.24f*Sample())+Vector3.up*(height*(.63f+.32f*Sample()));
                    }
                    for(int k=0;k<sides;k++)
                    {
                        int n=(k+1)%sides;
                        Facet(crown,upperRing[n],upperRing[k]);
                        Facet(upperRing[k],upperRing[n],baseRing[n]);
                        Facet(upperRing[k],baseRing[n],baseRing[k]);
                    }
                    x+=rx*1.9f+.35f+Sample()*.9f;
                }
            }
            var mesh=new Mesh { name="干砌护坡的块石" };
            mesh.SetVertices(points); mesh.SetUVs(0,coords); mesh.SetTriangles(faces,0);
            AddBankMesh(parent,mesh.name,dryStone,mesh,true);
        }

        void ForeshoreTrees(Transform parent,Material brush,Func<float,int,Vector2> far)
        {
            // Clumps of alder occupy the slope behind the cargo apron. Break up the floodbank's
            // even ridge without planting a straight, evenly spaced row along the water.
            var random=new System.Random(581);
            float Sample()=>(float)random.NextDouble();
            var points=new List<Vector3>(); var uv=new List<Vector2>(); var faces=new List<int>();
            void Crown(Vector3 c,float rx,float ry,float rz)
            {
                const int sides=12,rows=7;
                int first=points.Count;
                float yaw=Sample()*6.28f;
                for(int row=0;row<rows;row++)
                {
                    float y=row/(rows-1f)*2-1;
                    float radius=Mathf.Sqrt(Mathf.Max(0,1-y*y));
                    for(int i=0;i<sides;i++)
                    {
                        float a=yaw+2*Mathf.PI*(i+.16f*Sample())/sides;
                        float r=radius*(.80f+.23f*Sample());
                        var v=c+new Vector3(rx*r*Mathf.Cos(a),ry*y,rz*r*Mathf.Sin(a));
                        points.Add(v); uv.Add(new(v.x*.38f,v.y*.36f));
                    }
                }
                for(int row=0;row<rows-1;row++) for(int i=0;i<sides;i++)
                {
                    int a=first+row*sides+i,b=first+row*sides+(i+1)%sides;
                    faces.Add(a);faces.Add(a+sides);faces.Add(b+sides);
                    faces.Add(a);faces.Add(b+sides);faces.Add(b);
                }
            }
            foreach(float grove in new[]{161f,189f,211f,234f,261f,278f,308f,347f,368f})
            {
                int count=4+(int)(Sample()*6);
                for(int i=0;i<count;i++)
                {
                    float x=grove+Sample()*11,t=.58f+Sample()*.42f;
                    var yz=Vector2.Lerp(far(x,4),far(x,5),t);
                    float h=2.0f+Sample()*2.9f;
                    var centre=new Vector3(x,yz.x+h*.55f,yz.y);
                    Crown(centre,h*.66f,h*.61f,h*.56f);
                    Crown(centre+new Vector3(.83f,-.41f,.54f),h*.47f,h*.50f,h*.51f);
                }
            }
            var mesh=new Mesh {name="防洪堤背风杂林"};
            mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetTriangles(faces,0);
            AddBankMesh(parent,mesh.name,brush,mesh,false);
        }

        void AddBankMesh(Transform parent,string label,Material material,Mesh mesh,bool cast)
        {
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds(); mesh.UploadMeshData(true);
            foreshoreAssets.Add(mesh);
            var part=new GameObject(label);
            part.transform.SetParent(parent,false);
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=cast?ShadowCastingMode.On:ShadowCastingMode.Off;
        }

        void PlaceForeshore(Transform bank,DetailMesh mesh,string label,Material mat)
        {
            mesh.Place(bank,label,mat);
            foreshoreAssets.Add(bank.GetChild(bank.childCount-1).GetComponent<MeshFilter>().sharedMesh);
        }

        static void ForeshoreJetty(DetailMesh timber,DetailMesh steelwork)
        {
            // A short maintenance landing, one metre below the playable quay.
            const float x=289.8f,y=-1.02f,z=-41.55f;
            for(int i=0;i<28;i++)
                timber.Box(new(x,y,z-i*.23f),new(2.1f-(i%5)*.014f,.086f,.218f));
            foreach(float side in new[]{-.77f,.77f})
            {
                timber.Box(new(x+side,y-.20f,z-3.10f),new(.16f,.31f,6.65f));
                for(int i=0;i<3;i++)
                {
                    var foot=new Vector3(x+side,-3.33f,z-i*3.09f);
                    timber.Pipe(foot,foot+Vector3.up*2.15f,.145f,8);
                    if(i>0) timber.Pipe(foot+Vector3.up*.4f,foot+new Vector3(0,1.88f,2.96f),.064f,7);
                }
            }
            foreach(float dx in new[]{-.75f,.75f})
            {
                var foot=new Vector3(x+dx,y+.043f,z-5.96f);
                steelwork.Pipe(foot,foot+Vector3.up*.20f,.081f,9);
                steelwork.Pipe(foot+new Vector3(-.18f,.17f,0),foot+new Vector3(.18f,.17f,0),.052f,9);
            }
            // A ladder pinned to the upper retaining slope reaches the landing.
            for(int i=0;i<7;i++)
            {
                var left=new Vector3(x-.35f,-.07f-i*.15f,-36.55f-i*.77f);
                timber.Box(left+Vector3.right*.35f,new(.88f,.086f,.27f));
            }
            foreach(float dx in new[]{-.34f,.34f})
                timber.Pipe(new(x+dx,-.15f,-36.44f),new(x+dx,-1.12f,-41.76f),.064f,8);
        }

        static void DrawTank(DetailMesh metal,Vector3 foot,float r,float height)
        {
            var rim=foot+Vector3.up*height;
            metal.Pipe(foot,rim,r,20);
            for(int i=0;i<20;i++)
            {
                float a=i*Mathf.PI*.1f,b=(i+1)*Mathf.PI*.1f;
                var s=rim+new Vector3(r*Mathf.Cos(a),0,r*Mathf.Sin(a));
                var t=rim+new Vector3(r*Mathf.Cos(b),0,r*Mathf.Sin(b));
                metal.Pipe(s,t,.065f,6);
                // Radial sheets of the shallow, nearly flat fixed roof meet the centre vent.
                metal.Moulding(s,t,Vector3.up,.13f,.03f);
            }
            // A 20-sided taper closes the roof in silhouette without a large square cap.
            const int rings=6;
            for(int i=0;i<rings;i++)
            {
                float t=i/(float)rings;
                metal.Pipe(rim+Vector3.up*(t*.38f),rim+Vector3.up*((i+1f)/rings*.38f),r*(1-t),20);
            }
            metal.Pipe(rim+Vector3.up*.31f,rim+Vector3.up*.82f,.16f,8);
        }

        static void QuayCrane(DetailMesh metal,Vector3 at)
        {
            var deck=at+Vector3.up*3.65f;
            foreach(float side in new[]{-1.95f,1.95f})
            {
                metal.Pipe(at+new Vector3(side,0,-1.68f),deck+new Vector3(side*.68f,0,-1.2f),.16f,8);
                metal.Pipe(at+new Vector3(side,0,1.68f),deck+new Vector3(side*.68f,0,1.2f),.16f,8);
                metal.Pipe(at+new Vector3(side,.35f,-1.49f),deck+new Vector3(side*.68f,-.18f,1.0f),.091f,8);
            }
            metal.Box(deck,new(4.2f,.35f,3.4f));
            metal.Box(deck+new Vector3(-1.33f,.91f,-.3f),new(1.75f,1.65f,2.21f));
            var pivot=deck+new Vector3(.6f,.52f,.2f);
            var head=pivot+new Vector3(-7.4f,7.9f,4.6f);
            var peak=deck+new Vector3(1.12f,6.25f,-1.15f);
            var back=deck+new Vector3(1.65f,.2f,-1.4f);
            metal.Pipe(back,peak,.112f,8);
            metal.Pipe(peak,pivot,.116f,8);
            metal.Pipe(peak,head,.055f,7);
            var span=new Vector3(.47f,0,.71f);
            var axis=(head-pivot).normalized;
            var ridge=Vector3.Cross(span,axis).normalized*.98f;
            if(ridge.y<0) ridge=-ridge;
            Vector3 Rail(float t,Vector3 offset) => Vector3.Lerp(pivot,head,t)+offset*Mathf.Lerp(1,.22f,t);
            foreach(var off in new[]{span,-span,ridge}) metal.Pipe(Rail(0,off),Rail(1,off),.077f,8);
            for(int i=0;i<7;i++)
            {
                float t=i/7f,u=(i+1f)/7;
                metal.Pipe(Rail(t,span),Rail(u,ridge),.048f,7);
                metal.Pipe(Rail(t,-span),Rail(u,ridge),.048f,7);
                metal.Pipe(Rail(t,ridge),Rail(t,span),.046f,7);
                metal.Pipe(Rail(t,ridge),Rail(t,-span),.046f,7);
            }
            var block=head+Vector3.down*3.7f;
            metal.Pipe(head,block,.032f,6);
            metal.Box(block,new(.30f,.38f,.20f));
        }

        void ReleaseEastForeshore()
        {
            foreach(var asset in foreshoreAssets) if(asset) Object.Destroy(asset);
            foreshoreAssets.Clear();
        }
    }
}

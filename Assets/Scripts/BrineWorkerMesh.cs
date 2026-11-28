using System.Collections.Generic;
using UnityEngine;

namespace AfterHours
{
    // A shared, closed skin in metres. UV landmarks are in the 448 x 672 reference view of
    // BrineDrifter. Fronts retain the original face, coat lettering and work boots. The reverse
    // uses hair, canvas and trouser samples, so the rear of a head never shows another face.
    internal sealed class BrineWorkerMesh
    {
        internal enum Joint { Hips, Chest, Head, RUpper, RElbow, RHand, LUpper, LElbow, LHand,
            RThigh, RShin, RBoot, LThigh, LShin, LBoot }
        internal static readonly int[] Parent={-1,0,1,1,3,4,1,6,7,0,9,10,0,12,13};
        internal const float Middle=.905f;
        internal static readonly Vector3[] Rest={
            new(0,.91f,0),new(0,1.17f,0),new(0,1.52f,.069f),
            new(.208f,1.453f,.021f),new(.271f,1.16f,.091f),new(.273f,.985f,.227f),
            new(-.208f,1.453f,0),new(-.256f,1.16f,-.025f),new(-.265f,.945f,.008f),
            new(.105f,.91f,0),new(.105f,.505f,0),new(.105f,.10f,0),
            new(-.105f,.91f,0),new(-.105f,.505f,0),new(-.105f,.10f,0)
        };
        // Each seam follows the measured outline at a material or anatomical change.
        readonly struct Ring
        {
            internal readonly float Y,X,Z,Width,Depth,Left,Right,Row;
            internal Ring(float y,float x,float z,float w,float d,float u,float v,float row)
                {Y=y;X=x;Z=z;Width=w;Depth=d;Left=u;Right=v;Row=row;}
        }
        readonly List<Vector3> vertex=new(), normal=new();
        readonly List<Vector2> uv=new(), weave=new();
        readonly List<Vector4> seam=new();
        readonly List<Color32> region=new();
        readonly List<BoneWeight> weights=new();
        readonly List<int> indices=new();
        internal Mesh Skin { get; }
        const int Sides=32;
        const byte Cloth=0, Flesh=1, Scalp=2, Leather=3;
        const float Tau=Mathf.PI*2;

        internal BrineWorkerMesh()
        {
            UpperBody();
            Face();
            Ear(1); Ear(-1);
            foreach(bool right in new[]{true,false}) { Leg(right); Arm(right); }
            Skin=new Mesh{name="潮返者 · 夜班工装蒙皮"};
            Skin.SetVertices(vertex); Skin.SetUVs(0,uv); Skin.SetColors(region);
            Skin.SetUVs(1,weave); Skin.SetUVs(2,seam); Skin.SetTriangles(indices,0); Skin.SetNormals(normal);
            var matrices=new Matrix4x4[Rest.Length];
            for(int i=0;i<Rest.Length;i++)
                matrices[i]=Matrix4x4.Translate(Vector3.up*Middle-Rest[i]);
            Skin.bindposes=matrices; Skin.boneWeights=weights.ToArray();
            Skin.RecalculateBounds(); Skin.RecalculateTangents();
            Skin.UploadMeshData(false);
        }

        static BoneWeight Weight(Joint a,Joint b,float blend)
        {
            blend=Mathf.Clamp01(blend);
            return new BoneWeight{boneIndex0=(int)a,weight0=1-blend,boneIndex1=(int)b,weight1=blend};
        }
        delegate BoneWeight Binding(float y);

        void Tube(Ring[] rows, Binding binding, byte substance, Vector4 reverse, bool face=false)
        {
            // Duplicate vertices at the side seams, with independent UVs but matching normals.
            for(int back=0;back<2;back++)
            {
                int start=vertex.Count, sideCount=Sides/2;
                for(int j=0;j<rows.Length;j++)
                {
                    var band=rows[j];
                    for(int s=0;s<=sideCount;s++)
                    {
                        float a=(-.5f+back+(float)s/sideCount)*Mathf.PI;
                        var p=Point(band,a,face,substance);
                        var along=Point(band,a+.015f,face,substance)-Point(band,a-.015f,face,substance);
                        var up=Point(rows[Mathf.Min(j+1,rows.Length-1)],a,face,substance)-
                              Point(rows[Mathf.Max(j-1,0)],a,face,substance);
                        var n=Vector3.Cross(up,along).normalized;
                        float y=band.Row;
                        // The arm reaches across the photographed coat. Omit that occluder from the body UV.
                        float edge=band.Left;
                        if(substance==Cloth && band.Width>.14f && band.Row>163 && band.Row<265) edge=Mathf.Max(edge,177);
                        float u=Mathf.Lerp(edge,band.Right,.5f+.5f*Mathf.Sin(a));
                        if(substance==Cloth && back==0 && band.Width>.15f && band.Y>1.06f)
                            y+=Mathf.SmoothStep(0,1,(band.Y-1.06f)/.43f)*Mathf.Max(0,1-1.65f*Mathf.Abs(Mathf.Sin(a)))*68;
                        var front=new Vector2(u/448,1-y/672);
                        float v=Mathf.InverseLerp(rows[rows.Length-1].Y,rows[0].Y,band.Y);
                        var rear=new Vector2(Mathf.Lerp(reverse.x,reverse.z,.5f-.5f*Mathf.Sin(a))/448,
                            1-Mathf.Lerp(reverse.y,reverse.w,v)/672);
                        // Roll into a dedicated clean swatch *before* the front projection stretches edge-on.
                        // The same data is used at the boundary of both vertex strips.
                        Add(p,n,front,binding(band.Y),substance,band.Y);
                        float wrap=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.16f,.66f,Mathf.Cos(a)));
                        seam[seam.Count-1]=new(rear.x,rear.y,wrap,Mathf.Sin(a));
                        if(substance==Cloth && band.Width>.14f)
                            region[region.Count-1]=new Color32(substance,region[region.Count-1].g,
                                (byte)(Mathf.InverseLerp(.15f,-.7f,Mathf.Cos(a))*255),255);
                        weave[weave.Count-1]=new(a*Mathf.Lerp(band.Width,band.Depth,.5f)*3.9f,band.Y*3.9f);
                        if(j==0||s==0) continue;
                        int k=start+j*(sideCount+1)+s;
                        Quad(k-sideCount-2,k-1,k,k-sideCount-1);
                    }
                }
            }
            Cap(rows[0],binding,substance,false,face,reverse);
            Cap(rows[rows.Length-1],binding,substance,true,face,reverse);
        }

        Vector3 Point(Ring b,float a,bool face,byte substance)
        {
            float sn=Mathf.Sin(a), cs=Mathf.Cos(a);
            float x=-b.Width*sn;
            float z=b.Depth*cs;
            if(face&&cs>0)
            {
                float Gauss(float xx,float yy,float w,float h)=>Mathf.Exp(-Mathf.Pow((x-xx)/w,2)-Mathf.Pow((b.Y-yy)/h,2));
                float cheek=Gauss(.065f,1.638f,.035f,.025f)+Gauss(-.065f,1.638f,.035f,.025f);
                float eyes=Gauss(.047f,1.677f,.024f,.013f)+Gauss(-.047f,1.677f,.024f,.013f);
                float brow=Gauss(.045f,1.698f,.052f,.012f)+Gauss(-.045f,1.698f,.052f,.012f);
                float nose=.050f*Gauss(0,1.644f,.023f,.019f)+.026f*Gauss(0,1.669f,.014f,.035f);
                z+=cs*(nose+.015f*cheek-.014f*eyes+.011f*brow+.016f*Gauss(0,1.552f,.048f,.030f));
            }
            float lip=0;
            if(substance==Cloth)
            {
                float fold=.0032f*Mathf.Sin(7*a+b.Y*9)+.0023f*Mathf.Sin(13*a-b.Y*12);
                x-=sn*fold; z+=cs*fold;
                if(b.Width>.14f && cs<0)
                {
                    // The back of wet canvas folds around the blades and falls into the spine.
                    float blades=Mathf.Exp(-Mathf.Pow((Mathf.Abs(x)-.103f)/.052f,2)-Mathf.Pow((b.Y-1.35f)/.14f,2));
                    float spine=Mathf.Exp(-Mathf.Pow(x/.026f,2)-Mathf.Pow((b.Y-1.21f)/.27f,2));
                    z+=cs*(.024f*blades-.012f*spine);
                }
                if(b.Width>.15f && b.Y<.82f)
                    lip=(.009f*Mathf.Sin(a*5)+.005f*Mathf.Cos(a*9))*Mathf.Clamp01((.83f-b.Y)/.05f);
            }
            return new Vector3(b.X+x,b.Y+lip,b.Z+z);
        }

        void Cap(Ring b,Binding bind,byte substance,bool top,bool face,Vector4 swatch)
        {
            int center=vertex.Count; var n=top?Vector3.up:Vector3.down;
            Vector2 at=new((swatch.x+swatch.z)/896,1-(swatch.y+swatch.w)/1344);
            var w=bind(b.Y); Add(new(b.X,b.Y,b.Z),n,at,w,substance,b.Y);
            for(int i=0;i<Sides;i++)
            {
                var p=Point(b,Tau*i/Sides,face,substance);
                Add(p,n,at+new Vector2((p.x-b.X)*.08f,(p.z-b.Z)*.08f),w,substance,b.Y);
                int next=center+1+(i+1)%Sides,here=center+1+i;
                indices.Add(center);indices.Add(top?next:here);indices.Add(top?here:next);
            }
        }

        void Add(Vector3 p,Vector3 n,Vector2 tex,BoneWeight bind,byte substance,float height)
        {
            vertex.Add(p-Vector3.up*Middle);normal.Add(n);uv.Add(tex);seam.Add(Vector4.zero);weave.Add(new Vector2(p.x,p.y)*3.9f);weights.Add(bind);
            region.Add(new Color32(substance, (byte)(Mathf.Clamp01(height/1.81f)*255),0,255));
        }

        void Quad(int a,int b,int c,int d)
        {
            indices.Add(a);indices.Add(b);indices.Add(c);indices.Add(a);indices.Add(c);indices.Add(d);
        }

        void UpperBody()
        {
            var torso=new Ring[]{
                new(.777f,0,-.015f,.196f,.128f,127,314,382), new(.793f,0,-.014f,.199f,.132f,124,315,374),
                new(.883f,0,-.022f,.184f,.137f,124,307,333),new(.974f,0,-.016f,.171f,.128f,132,300,279),
                new(1.06f,0,-.01f,.173f,.126f,151,306,247),new(1.169f,0,.001f,.19f,.138f,153,304,213),
                new(1.274f,0,.014f,.211f,.147f,155,313,166),new(1.38f,0,.023f,.235f,.132f,143,311,119),
                new(1.44f,0,.035f,.227f,.115f,149,312,83),new(1.478f,0,.047f,.164f,.090f,165,290,76),
                new(1.499f,0,.061f,.082f,.074f,192,267,65)};
            BoneWeight BindTorso(float y)=>Weight(Joint.Hips,Joint.Chest,Mathf.InverseLerp(.94f,1.28f,y));
            Tube(torso,BindTorso,Cloth,new(280,232,307,299));
            // Pressed lapels catch the lamp when the worker turns his shoulder. The seam keeps its
            // own highlight instead of inheriting a stripe painted into the photograph.
            foreach(float side in new[]{-1f,1f})
            {
                int start=vertex.Count;
                for(int j=0;j<torso.Length;j++)
                {
                    var row=torso[j];
                    float open=Mathf.InverseLerp(1.19f,1.46f,row.Y);
                    float seam=side*Mathf.Lerp(.27f,.69f,open);
                    for(int k=0;k<3;k++)
                    {
                        float a=seam+(k-1)*.061f;
                        var outwards=new Vector3(-Mathf.Sin(a),.04f,Mathf.Cos(a)).normalized;
                        var at=Point(row,a,false,Cloth)+outwards*(k==1?.010f:.0021f);
                        float u=Mathf.Lerp(row.Left,row.Right,.5f+.5f*Mathf.Sin(a));
                        float v=row.Row+Mathf.SmoothStep(0,1,(row.Y-1.06f)/.43f)*Mathf.Max(0,1-1.65f*Mathf.Abs(Mathf.Sin(a)))*68;
                        Add(at,(outwards+Vector3.right*((k-1)*.32f)).normalized,new(u/448,1-v/672),BindTorso(row.Y),Cloth,row.Y);
                        if(j>0&&k>0){int n=start+j*3+k;Quad(n-4,n-1,n,n-3);}
                    }
                }
            }
            Tube(new Ring[]{new(1.448f,0,.058f,.076f,.069f,199,267,143),new(1.500f,0,.08f,.069f,.067f,201,265,133),
                new(1.555f,0,.091f,.059f,.052f,208,259,108)},y=>Weight(Joint.Chest,Joint.Head,Mathf.InverseLerp(1.47f,1.53f,y)),
                Flesh,new(201,130,215,145));
        }

        void Face()
        {
            var contours=new Ring[]{
                new(1.51f,0,.125f,.032f,.038f,218,251,123),new(1.536f,0,.123f,.065f,.070f,201,263,116),
                new(1.565f,0,.110f,.086f,.091f,193,272,104),new(1.60f,0,.101f,.10f,.109f,190,274,88),
                new(1.647f,0,.096f,.109f,.118f,184,276,74),new(1.677f,0,.087f,.113f,.121f,181,276,60),
                new(1.70f,0,.084f,.115f,.123f,180,276,46),new(1.742f,0,.078f,.110f,.118f,184,274,27),
                new(1.776f,0,.073f,.088f,.099f,194,263,14),new(1.799f,0,.070f,.051f,.06f,207,248,6),
                new(1.806f,0,.067f,.019f,.024f,216,235,4)};
            var dense=new List<Ring>();
            for(int i=0;i<contours.Length-1;i++)
            {
                var a=contours[i];var b=contours[i+1];
                for(int n=0;n<3;n++)
                {
                    float f=n/3f;
                    dense.Add(new Ring(Mathf.Lerp(a.Y,b.Y,f),0,Mathf.Lerp(a.Z,b.Z,f),Mathf.Lerp(a.Width,b.Width,f),
                        Mathf.Lerp(a.Depth,b.Depth,f),Mathf.Lerp(a.Left,b.Left,f),Mathf.Lerp(a.Right,b.Right,f),Mathf.Lerp(a.Row,b.Row,f)));
                }
            }
            dense.Add(contours[contours.Length-1]);
            Tube(dense.ToArray(),y=>Weight(Joint.Head,Joint.Head,0),Scalp,new(198,11,251,41),true);
        }

        void Ear(int side)
        {
            // One recessed bowl and a raised helix. The source portrait contains both ears,
            // sampled laterally so the profile keeps its landmarks all the way around the skull.
            int start=vertex.Count;
            const int sides=18;
            var rings=new[]{(.06f,.004f),(.33f,.007f),(.61f,.011f),(.81f,.021f),(1f,.010f),(1.04f,-.006f)};
            for(int ring=0;ring<rings.Length;ring++) for(int i=0;i<=sides;i++)
            {
                float a=Tau*i/sides, vertical=Mathf.Cos(a)*rings[ring].Item1, across=Mathf.Sin(a)*rings[ring].Item1;
                float z=.078f+across*.021f+vertical*.006f;
                float y=1.646f+vertical*.037f;
                float x=side*(.106f+rings[ring].Item2);
                float sourceX=side>0?185+across*4.5f:272-across*4.5f;
                var n=new Vector3(side*(ring<4?.91f:.33f),vertical*.73f,across*.81f).normalized;
                Add(new(x,y,z),n,new(sourceX/448,1-(67-vertical*15)/672),Weight(Joint.Head,Joint.Head,0),Flesh,y);
                if(i==0||ring==0)continue;
                int k=start+ring*(sides+1)+i;
                if(side<0) Quad(k-sides-2,k-sides-1,k,k-1);
                else Quad(k-sides-2,k-1,k,k-sides-1);
            }
        }

        void Leg(bool right)
        {
            int side=right?1:-1;
            float x=side*.105f;
            var hip=right?Joint.RThigh:Joint.LThigh;
            var knee=right?Joint.RShin:Joint.LShin;
            var foot=right?Joint.RBoot:Joint.LBoot;
            float u=right?0:79;
            Tube(new Ring[]{new(.118f,x,0,.046f,.052f,161+u,195+u,578),
                new(.181f,x,0,.061f,.061f,152+u,202+u,538),new(.203f,x,0,.071f,.069f,144+u,212+u,527),
                new(.222f,x,.002f,.066f,.066f,148+u,209+u,513),new(.322f,x,-.009f,.067f,.076f,147+u,204+u,487),
                new(.417f,x,-.003f,.080f,.082f,146+u,211+u,453),new(.50f,x,.008f,.080f,.085f,153+u,213+u,424),
                new(.57f,x,.009f,.087f,.089f,150+u,218+u,399),new(.67f,x,-.007f,.094f,.097f,153+u,221+u,369),
                new(.79f,x,-.01f,.101f,.109f,160+u,225+u,338),new(.90f,x,-.01f,.094f,.105f,166+u,222+u,315)},
                y=>Weight(knee,hip,Mathf.InverseLerp(.455f,.554f,y)),Cloth,new(259,436,282,487));
            float bootU=right?0:74;
            Tube(new Ring[]{new(.006f,x,.059f,.065f,.131f,153+bootU,210+bootU,right?659:616),
                new(.019f,x,.061f,.068f,.135f,151+bootU,213+bootU,right?654:612),
                new(.043f,x,.062f,.068f,.132f,153+bootU,210+bootU,right?641:604),
                new(.072f,x,.045f,.065f,.118f,155+bootU,208+bootU,right?628:592),
                new(.111f,x,.011f,.058f,.084f,162+bootU,202+bootU,right?611:574),
                new(.15f,x,-.004f,.051f,.057f,164+bootU,198+bootU,right?596:558),
                new(.19f,x,-.005f,.051f,.054f,165+bootU,195+bootU,right?578:544)},
                y=>Weight(foot,foot,0),Leather,new(164,right?610:577,192,right?648:607));
        }

        void Arm(bool right)
        {
            int s=right?1:-1;
            var upper=right?Joint.RUpper:Joint.LUpper;var elbow=right?Joint.RElbow:Joint.LElbow;
            var hand=right?Joint.RHand:Joint.LHand;
            var wrist=Rest[(int)hand];
            Tube(new Ring[]{new(wrist.y+.015f,wrist.x,wrist.z,.060f,.065f,right?82:340,right?131:380,right?184:302),
                new(wrist.y+.031f,wrist.x,wrist.z-.005f,.063f,.068f,right?81:333,right?136:383,right?177:290),
                new(1.052f,.274f*s,right?.173f:-.005f,.059f,.061f,right?79:327,right?135:379,right?168:264),
                new(1.14f,.270f*s,right?.099f:-.024f,.075f,.075f,right?81:320,right?141:370,right?149:218),
                new(1.23f,.254f*s,right?.062f:-.027f,.077f,.080f,right?91:315,right?147:365,right?133:184),
                new(1.30f,.246f*s,right?.045f:-.022f,.078f,.085f,right?101:312,right?153:355,right?114:154),
                new(1.381f,.227f*s,.013f,.082f,.089f,right?112:306,right?163:344,right?95:113),
                new(1.417f,.208f*s,.025f,.081f,.083f,right?122:300,right?166:339,right?83:95),
                new(1.445f,.189f*s,.030f,.075f,.072f,right?134:291,right?171:331,right?76:83),
                new(1.465f,.165f*s,.036f,.066f,.061f,right?147:282,right?182:319,right?69:77),
                new(1.483f,.143f*s,.041f,.047f,.041f,right?161:272,right?188:305,right?66:72),
                new(1.488f,.126f*s,.047f,.029f,.032f,right?169:267,right?188:285,67)},
                y=>y>1.36f ? Weight(upper,Joint.Chest,Mathf.SmoothStep(0,1,(y-1.36f)/.113f))
                    : Weight(elbow,upper,Mathf.InverseLerp(1.10f,1.205f,y)),Cloth,
                new(280,232,307,299));
            if(!right)
            {
                // A real cuff encircles the upper sleeve. Its front samples the original night
                // watch insignia, and its reverse samples the blank stained linen next to the print.
                Tube(new Ring[]{
                    new(1.205f,-.260f,-.027f,.079f,.080f,319,359,220),
                    new(1.211f,-.259f,-.027f,.081f,.082f,318,359,216),
                    new(1.265f,-.250f,-.024f,.082f,.085f,318,355,180),
                    new(1.293f,-.247f,-.022f,.081f,.086f,319,351,161),
                    new(1.297f,-.247f,-.022f,.079f,.085f,320,351,160)},
                    y=>Weight(elbow,upper,Mathf.InverseLerp(1.10f,1.205f,y)),Cloth,new(354,177,358,197));
            }
            // Back of a single hand, fully inside the reference silhouette. The reaching photo
            // has dark gaps between fingers; sampling that rectangle for fingertips paints gloves.
            float px=right?104:365, py=right?194:322;
            Tube(new Ring[]{new(wrist.y-.093f,wrist.x+.005f*s,wrist.z+.014f,.032f,.018f,px-5,px+5,py+5),
                new(wrist.y-.074f,wrist.x,wrist.z+.01f,.043f,.023f,px-6,px+6,py+1),
                new(wrist.y-.038f,wrist.x,wrist.z,.038f,.026f,px-5,px+5,py-5),
                new(wrist.y+.032f,wrist.x,wrist.z,.032f,.031f,px-5,px+6,py-8)},
                y=>Weight(hand,hand,0),Flesh,new(px-5,py-8,px+5,py+5));
            for(int i=0;i<5;i++)
            {
                bool thumb=i==4;
                float fingerX=thumb?-.039f:-.028f+i*.0185f;
                float length=thumb?.063f:new[]{.067f,.078f,.073f,.057f}[i];
                var baseAt=wrist+new Vector3(s*fingerX,thumb?-.045f:-.079f,.012f);
                var tip=baseAt+new Vector3(s*(thumb?-.026f:(i-1.5f)*.005f),-length,.036f+i*.0018f);
                Tube(new Ring[]{
                    new(tip.y,tip.x,tip.z+.002f,.005f,.006f,px-3,px+4,py+4),
                    new(tip.y+.014f,tip.x,tip.z-.001f,.008f,.008f,px-4,px+3,py+3),
                    new(baseAt.y-length*.45f,Mathf.Lerp(baseAt.x,tip.x,.45f),baseAt.z+.021f,.0095f,.0095f,px-5,px+4,py+2),
                    new(baseAt.y,baseAt.x,baseAt.z,.0105f,.011f,px-4,px+5,py+1)},
                    y=>Weight(hand,hand,0),Flesh,new(px-5,py-4,px+5,py+4));
            }
        }
    }
}

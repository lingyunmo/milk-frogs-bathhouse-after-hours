using System;
using System.Collections.Generic;
using UnityEngine;

namespace AfterHours
{
    // A single sheet fractures radially from the strike point. Cell boundaries, flight and
    // settled shards share the same vertices, including when a save restores the street.
    sealed class BrineBrokenPane
    {
        struct Fragment
        {
            internal int First, Count;
            internal Vector3 Center, End;
            internal Quaternion FloorRotation;
            internal float Release, Flight, Spin;
            internal bool Hung;
        }

        readonly Fragment[] pieces;
        readonly Vector3[] original, positions, normals;
        internal Mesh Mesh { get; }
        float last = float.NaN;

        internal BrineBrokenPane()
        {
            var random=new System.Random(8704);
            var perimeter=new List<Vector2>();
            Vector2[] corners={new(-1f,-.58f),new(1f,-.58f),new(1f,.58f),new(-1f,.58f)};
            for(int side=0;side<4;side++)
            {
                int divisions=side%2==0?7:4;
                for(int j=0;j<divisions;j++)
                {
                    float t=(j+(j==0?0f:((float)random.NextDouble()-.5f)*.52f))/divisions;
                    perimeter.Add(Vector2.Lerp(corners[side],corners[(side+1)%4],t));
                }
            }

            Vector2 strike=new(-.32f,.14f);
            var ring=new Vector2[4,perimeter.Count];
            for(int i=0;i<perimeter.Count;i++)
            {
                ring[0,i]=strike;
                ring[1,i]=Vector2.Lerp(strike,perimeter[i],.10f+(float)random.NextDouble()*.14f);
                ring[2,i]=Vector2.Lerp(strike,perimeter[i],.45f+(float)random.NextDouble()*.23f);
                ring[3,i]=perimeter[i];
            }
            var shards=new List<Fragment>();
            var vertices=new List<Vector3>();
            var colors=new List<Color32>();
            var indices=new List<int>();
            var uvs=new List<Vector2>();
            for(int radius=0;radius<3;radius++)
                for(int i=0;i<perimeter.Count;i++)
                {
                    int k=(i+1)%perimeter.Count;
                    Vector2[] outline=radius==0
                        ? new[]{strike,ring[1,i],ring[1,k]}
                        : new[]{ring[radius,i],ring[radius+1,i],ring[radius+1,k],ring[radius,k]};
                    Vector2 center=Vector2.zero;
                    foreach(var p in outline) center+=p;
                    center/=outline.Length;
                    bool hung=radius==2&&((i>=15&&i<=17)||i==1||i==6||i==12||i==20);
                    float r=(float)random.NextDouble();
                    var shard=new Fragment{
                        Center=center,First=vertices.Count,Count=outline.Length+1,Hung=hung,
                        End=new(Mathf.Clamp(center.x+((float)random.NextDouble()-.5f)*.47f,-.93f,.93f),
                            -1.597f+.012f*(float)random.NextDouble(),
                            -.40f-.92f*(float)random.NextDouble()),
                        Release=.30f+r*.30f,
                        Flight=Mathf.Sqrt(2*(1.63f+center.y)/8.3f),
                        Spin=-35+70*(float)random.NextDouble(),
                        FloorRotation=Quaternion.AngleAxis(360*r,Vector3.up)*Quaternion.Euler(90,0,0)
                    };
                    vertices.Add(center);
                    colors.Add(new Color32(0,255,255,255));
                    uvs.Add(center);
                    foreach(var p in outline)
                    {
                        vertices.Add(p);
                        colors.Add(new Color32(255,255,255,255));
                        uvs.Add(p);
                    }
                    for(int j=0;j<outline.Length;j++)
                    {
                        indices.Add(shard.First);
                        indices.Add(shard.First+1+(j+1)%outline.Length);
                        indices.Add(shard.First+1+j);
                    }
                    shards.Add(shard);
                }
            pieces=shards.ToArray();
            original=vertices.ToArray();
            positions=(Vector3[])original.Clone();
            normals=new Vector3[positions.Length];
            Array.Fill(normals,Vector3.back);
            Mesh=new Mesh();
            Mesh.MarkDynamic();
            Mesh.SetVertices(positions);
            Mesh.SetNormals(normals);
            Mesh.SetUVs(0,uvs);
            Mesh.SetColors(colors);
            Mesh.SetTriangles(indices,0);
            Mesh.bounds=new Bounds(new(0,-.56f,-.52f),new(4f,3.0f,3.5f));
        }

        internal void Pose(float age)
        {
            float t=Mathf.Clamp(age,.29f,1.9f);
            if(t==last) return;
            last=t;
            foreach(var piece in pieces)
            {
                if(piece.Hung) continue;
                float flight=Mathf.Clamp01((t-piece.Release)/piece.Flight);
                Vector3 center=Vector3.Lerp(piece.Center,piece.End,flight);
                center.y=Mathf.Lerp(piece.Center.y,piece.End.y,flight*flight);
                Quaternion rotation=Quaternion.Slerp(Quaternion.identity,piece.FloorRotation,flight)
                    *Quaternion.AngleAxis(piece.Spin*Mathf.Sin(Mathf.PI*flight),Vector3.forward);
                Vector3 normal=rotation*Vector3.back;
                for(int j=piece.First;j<piece.First+piece.Count;j++)
                {
                    positions[j]=center+rotation*(original[j]-piece.Center);
                    normals[j]=normal;
                }
            }
            Mesh.SetVertices(positions);
            Mesh.SetNormals(normals);
        }
    }

    static class BrineStreetWater
    {
        internal static readonly Vector3 JetLanding=JetCurve(1,0,.58f);

        static Vector3 JetCurve(float t,float branch,float split)
        {
            float s=Mathf.Clamp01((t-split)/(1-split));
            return new Vector3(.082f*t+.015f*Mathf.Sin(t*6)*t+branch*.065f*s*s+.011f*Mathf.Sin(14*t+branch)*s,
                -2.49f*t*t,-.78f*(1-Mathf.Exp(-2.5f*t))-.037f*branch*s);
        }

        internal static Mesh MakeJet()
        {
            var points=new List<Vector3>();
            var normals=new List<Vector3>();
            var indices=new List<int>();
            var uv=new List<Vector2>();
            var colors=new List<Color32>();
            const int rows=40, sides=9;
            for(int jet=0;jet<3;jet++)
            {
                int start=points.Count;
                float branch=jet==1?-1:jet==2?1:0;
                float split=jet==1?.34f:.58f;
                for(int row=0;row<=rows;row++)
                {
                    float t=Mathf.Lerp(jet==0?0:split,1,(float)row/rows);
                    var axis=(JetCurve(t+.004f,branch,split)-JetCurve(t-.004f,branch,split)).normalized;
                    var right=Vector3.Cross(axis,Vector3.right).normalized;
                    var forward=Vector3.Cross(axis,right);
                    float taper=(jet==0?.027f:.009f)*Mathf.Lerp(1,.24f,Mathf.Pow(t,.73f));
                    float radius=taper*(1+.10f*t*Mathf.Sin(t*32+jet*2));
                    for(int j=0;j<sides;j++)
                    {
                        float a=j*Mathf.PI*2/sides;
                        Vector3 n=right*Mathf.Cos(a)+forward*Mathf.Sin(a);
                        var ellipse=right*Mathf.Cos(a)*.75f+forward*Mathf.Sin(a)*1.26f;
                        points.Add(JetCurve(t,branch,split)+radius*ellipse); normals.Add(n); uv.Add(new((float)j/sides,t));
                        colors.Add(new Color32(0,255,(byte)(jet*107),255));
                        if(row==0) continue;
                        int i=start+row*sides+j;
                        int next=start+row*sides+(j+1)%sides;
                        indices.Add(i-sides);indices.Add(next);indices.Add(i);
                        indices.Add(i-sides);indices.Add(next-sides);indices.Add(next);
                    }
                }
            }
            var mesh=new Mesh();
            mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
            return mesh;
        }

        internal static Mesh MakePool()
        {
            const int count=35;
            var points=new List<Vector3>{Vector3.zero};
            var colors=new List<Color32>{new(0,255,255,255)};
            var uv=new List<Vector2>{Vector2.zero};
            var triangles=new List<int>();
            for(int ring=1;ring<=2;ring++)
                for(int i=0;i<count;i++)
                {
                    float a=(float)i/count*Mathf.PI*2;
                    float irregular=.94f+.12f*Mathf.Sin(3*a+.8f)+.085f*Mathf.Cos(6*a+.2f)+.05f*Mathf.Sin(11*a);
                    Vector3 p=new((.89f*Mathf.Cos(a)+.36f)*irregular,0,(.49f*Mathf.Sin(a)-.06f)*irregular);
                    p*=ring==1?.81f:1f;
                    points.Add(p);uv.Add(new(p.x,p.z));
                    colors.Add(new Color32(0,(byte)(ring==1?255:0),255,255));
                    int cur=1+(ring-1)*count+i;
                    int next=1+(ring-1)*count+(i+1)%count;
                    if(ring==1)
                    {
                        triangles.Add(0);triangles.Add(next);triangles.Add(cur);
                    }
                    else
                    {
                        triangles.Add(cur-count);triangles.Add(next-count);triangles.Add(next);
                        triangles.Add(cur-count);triangles.Add(next);triangles.Add(cur);
                    }
                }
            var mesh=new Mesh();
            var normals=new Vector3[points.Count];
            Array.Fill(normals,Vector3.up);
            mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}

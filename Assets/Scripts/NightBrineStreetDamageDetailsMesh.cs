using System.Collections.Generic;
using UnityEngine;

namespace AfterHours
{
    internal static class BrineStreetDetails
    {
        internal static Mesh Setts(float width,float depth,Vector3 origin,Rect drain)
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            var courses=new List<float>{-depth*.5f,depth*.5f};
            if(drain.width>0)
            {
                courses.Add(drain.yMin-origin.z);
                courses.Add(drain.yMax-origin.z);
            }
            for(float z=-depth*.5f+.43f;z<depth*.5f-.17f;z+=.44f)
            {
                if(drain.width>0 && z>drain.yMin-origin.z-.16f && z<drain.yMax-origin.z+.16f)continue;
                courses.Add(z);
            }
            courses.Sort();
            var random=new System.Random(1987+(int)origin.x);
            float Noise()=>(float)random.NextDouble();
            void Stone(float x0,float x1,float z0,float z1)
            {
                const float grout=.006f;
                x0+=grout;x1-=grout;z0+=grout;z1-=grout;
                if(x1-x0<.052f || z1-z0<.052f)return;
                float y=.016f+.004f*Noise();
                var mid=new Vector3((x0+x1)*.5f,y,(z0+z1)*.5f);
                float c=.013f+.015f*Noise(),d=.009f+.018f*Noise();
                Vector3[] corners={new(x0,y,z0+c),new(x0,y,z1-d),new(x0+d,y,z1),new(x1-c,y,z1),
                    new(x1,y,z1-c),new(x1,y,z0+d),new(x1-d,y,z0),new(x0+c,y,z0)};
                Vector2 offset=new(2.3f*Noise(),1.7f*Noise());
                void Vertex(Vector3 p)
                {
                    vertices.Add(p);uv.Add(offset+new Vector2(p.x+.13f*p.y,p.z+.62f*p.y)*.83f);
                }
                int cap=vertices.Count;
                foreach(var p in corners) Vertex(Vector3.MoveTowards(p,mid,.011f));
                for(int j=1;j<corners.Length-1;j++)triangles.AddRange(new[]{cap,cap+j,cap+j+1});
                for(int j=0;j<corners.Length;j++)
                {
                    Vector3 p=corners[j],q=corners[(j+1)%corners.Length];
                    int k=vertices.Count;
                    Vertex(Vector3.MoveTowards(p,mid,.011f));Vertex(p-Vector3.up*.014f);
                    Vertex(q-Vector3.up*.014f);Vertex(Vector3.MoveTowards(q,mid,.011f));
                    triangles.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
                }
            }
            for(int row=1;row<courses.Count;row++)
            {
                float low=courses[row-1],high=courses[row];
                bool crossesDrain=drain.width>0 && origin.z+(low+high)*.5f>drain.yMin && origin.z+(low+high)*.5f<drain.yMax;
                float x=-width*.5f;
                while(x<width*.5f-.02f)
                {
                    float span=x== -width*.5f && row%2==0 ? .42f : .76f+.21f*Noise();
                    float end=Mathf.Min(x+span,width*.5f);
                    if(crossesDrain && origin.x+x<drain.xMax && origin.x+end>drain.xMin)
                    {
                        Stone(x,drain.xMin-origin.x,low,high);
                        Stone(drain.xMax-origin.x,end,low,high);
                    }
                    else Stone(x,end,low,high);
                    x=end;
                }
            }
            var mesh=new Mesh();
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();mesh.RecalculateTangents();return mesh;
        }

        internal static Mesh Print(Vector2 size,float curl)
        {
            // The picture ends at the cream border. Roll the lower outside corner off the backing.
            const int nx=11,ny=9;
            var points=new List<Vector3>();var uv=new List<Vector2>();
            var photo=new List<int>();var fibre=new List<int>();
            float Coordinate(int index,int count)
                =>index==0?0 : index==count?1 : Mathf.Lerp(.028f,.972f,(index-1f)/(count-2));
            for(int y=0;y<=ny;y++)
            for(int x=0;x<=nx;x++)
            {
                float u=Coordinate(x,nx),v=Coordinate(y,ny);
                float bow=Mathf.Sin(Mathf.PI*u)*Mathf.Sin(Mathf.PI*v);
                float corner=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.60f,1,u))*
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(.50f,.0f,v));
                points.Add(new((u-.5f)*size.x-corner*curl*.11f,(v-.5f)*size.y+corner*curl*.20f,
                    -curl*(.21f*bow+corner)));
                uv.Add(new(Mathf.InverseLerp(.028f,.972f,u),Mathf.InverseLerp(.028f,.972f,v)));
                if(y==0||x==0)continue;
                int a=y*(nx+1)+x;
                var surface=x==1||y==1||x==nx||y==ny?fibre:photo;
                surface.AddRange(new[]{a-nx-2,a-1,a,a-nx-2,a,a-nx-1});
            }
            var mesh=new Mesh {subMeshCount=2};mesh.SetVertices(points);mesh.SetUVs(0,uv);
            mesh.SetTriangles(photo,0);mesh.SetTriangles(fibre,1);mesh.RecalculateNormals();mesh.RecalculateTangents();
            return mesh;
        }

        internal static Mesh Spray()
        {
            // One draw per drain. UV1 contains the launch direction and hang time of each bead.
            var random=new System.Random(5787);const int count=42;
            var positions=new Vector3[count*4];var uv=new Vector2[count*4];
            var launch=new List<Vector4>(count*4);var colors=new Color32[count*4];
            var indices=new int[count*6];int k=0;
            for(int i=0;i<count;i++)
            {
                float a=(float)random.NextDouble()*Mathf.PI*2;
                float reach=.042f+.135f*(float)random.NextDouble();
                float hang=.13f+.21f*(float)random.NextDouble();
                var flight=new Vector4(Mathf.Cos(a)*reach,Mathf.Sin(a)*reach,hang,(float)random.NextDouble());
                Color32 tint=new((byte)random.Next(48,255),210,0,255);
                for(int j=0;j<4;j++)
                {
                    uv[4*i+j]=new(j>=2?1:-1,j==1||j==2?1:-1);
                    launch.Add(flight);colors[4*i+j]=tint;
                }
                int b=i*4;indices[k++]=b;indices[k++]=b+1;indices[k++]=b+2;
                indices[k++]=b;indices[k++]=b+2;indices[k++]=b+3;
            }
            var mesh=new Mesh {vertices=positions,uv=uv,colors32=colors,triangles=indices};
            mesh.SetUVs(1,launch);mesh.bounds=new Bounds(new(0,.10f,0),new(.60f,.40f,.60f));return mesh;
        }
    }
}

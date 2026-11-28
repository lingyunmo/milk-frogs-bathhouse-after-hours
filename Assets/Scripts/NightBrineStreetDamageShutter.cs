using System.Collections.Generic;
using UnityEngine;

namespace AfterHours
{
    // Interlocked steel laths, including a returning lip behind the next lath. The
    // two cut-outs reveal the black seal and box interior, not a printed damage mask.
    static class BrineRolledShutter
    {
        internal static Mesh Make()
        {
            var vertex=new List<Vector3>();
            var uv=new List<Vector2>();
            var face=new List<int>();
            var lips=new List<int>();
            const int rows=12, spans=18;
            const float pitch=.074f;
            float[] sectionY={0,.008f,.019f,.051f,.062f,.071f,.078f,.072f};
            float[] sectionZ={.007f,-.010f,-.018f,-.015f,-.025f,-.028f,-.017f,.004f};
            for(int row=0;row<rows;row++)
            {
                int start=vertex.Count;
                for(int col=0;col<=spans;col++)
                {
                    float x=Mathf.Lerp(-1.22f,1.22f,(float)col/spans);
                    float dent=Mathf.Exp(-Mathf.Pow((x+.74f)/.25f,2)-Mathf.Pow((row-9)/2.3f,2));
                    float bow=.015f*Mathf.Sin(((float)col/spans)*Mathf.PI)*Mathf.Sin(.71f*row);
                    for(int band=0;band<sectionY.Length;band++)
                    {
                        float y=-row*pitch-sectionY[band]-.056f*dent;
                        float z=sectionZ[band]+bow+.076f*dent+row*.0023f;
                        vertex.Add(new Vector3(x,y,z));
                        uv.Add(new Vector2((x+1.22f)*.72f+.11f*Mathf.Sin(row*1.37f), -y*.98f));
                        if(col==0||band==0)continue;
                        bool cut=(row==11&&col>=3&&col<=4)||(row==10&&col==4&&band>=5);
                        if(cut) continue;
                        int b=vertex.Count-1;
                        int a=b-sectionY.Length;
                        var surface=band==1||band>=5?lips:face;
                        surface.Add(a-1);surface.Add(b-1);surface.Add(b);
                        surface.Add(a-1);surface.Add(b);surface.Add(a);
                    }
                }
                void Cap(int col)
                {
                    int startSide=start+col*sectionY.Length;
                    for(int k=1;k<sectionY.Length-1;k++)
                    {
                        lips.Add(startSide);
                        lips.Add(startSide+(col==0?k:k+1));
                        lips.Add(startSide+(col==0?k+1:k));
                    }
                }
                Cap(0);Cap(spans);
            }
            var mesh=new Mesh {name="咬口卷帘叶片与回折边",subMeshCount=2};
            mesh.SetVertices(vertex);mesh.SetUVs(0,uv);
            mesh.SetTriangles(face,0);mesh.SetTriangles(lips,1);
            mesh.RecalculateNormals();mesh.RecalculateTangents();
            return mesh;
        }
    }
}

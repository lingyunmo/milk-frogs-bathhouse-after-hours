Shader "AfterHours/East bank wet glass"
{
    Properties
    {
        _Wear ("Grime", 2D) = "gray" {}
        _Cracked ("Exposed fracture", Range(0,1)) = 0
        _Kind ("Glass, spray or runoff", Float) = 0
        _ImpactUV ("Surface impact", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+3" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            struct Input { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Pixel { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; float2 uv:TEXCOORD2; fixed4 color:COLOR; UNITY_FOG_COORDS(3) };
            sampler2D _Wear;
            float4 _TorchPosition, _TorchDirection, _TorchColor;
            float _Kind, _Cracked;
            float4 _ImpactUV;
            Pixel vert(Input v)
            {
                Pixel o;
                if (_Kind>.5 && _Kind<1.5)
                {
                    float depth=v.uv.y;
                    float wave=sin(depth*31-_Time.y*18+v.color.b*6);
                    float sway=depth*saturate((1-depth)*8);
                    v.vertex.x+=sway*(.009*wave+.007*sin(depth*53-_Time.y*23));
                    v.vertex.xyz+=v.normal*(.0029*wave*sway);
                }
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.uv=v.uv; o.color=v.color; UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            float Torch(float3 world)
            {
                float3 delta=world-_TorchPosition.xyz;
                float d=max(.01,length(delta));
                float cone=smoothstep(_TorchDirection.w,_TorchDirection.w+.072,dot(delta/d,_TorchDirection.xyz));
                return saturate(dot(_TorchColor.rgb,float3(.22,.68,.10))*.32)*cone*saturate(1-d/max(.1,_TorchPosition.w));
            }
            fixed4 frag(Pixel i):SV_Target
            {
                float3 eye=normalize(_WorldSpaceCameraPos-i.world);
                float3 n=normalize(i.normal);
                float torch=Torch(i.world);
                float f=pow(1-saturate(abs(dot(n,eye))),3);
                float fleck=tex2D(_Wear,i.uv*.68+i.world.z*.031).r;
                float3 env=min(.30,DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,reflect(-eye,n),2.8),unity_SpecCube0_HDR));
                float3 shade;
                float alpha;
                if (_Kind<.5)
                {
                    float grain=tex2D(_Wear,i.uv*1.9+i.world.y*.045).r;
                    float ridge=smoothstep(.970,.995,i.color.r)*_Cracked;
                    float facet=dot(normalize(float3(.41,.64,-.65)),reflect(-eye,n));
                    float glint=smoothstep(.36,.86,facet);
                    float fracture=ridge*(.11+.89*smoothstep(.15,.72,grain))*(.12+.70*torch+.38*glint);
                    shade=float3(.014,.026,.026)+env*(.12+.23*f)
                         +fracture*float3(.25,.33,.33);
                    alpha=.042+.07*fleck+.095*f+ridge*.14+fracture*.39;
                }
                else if (_Kind<1.5)
                {
                    float depth=saturate(i.uv.y);
                    float flow=depth*37-_Time.y*15+i.color.b*8;
                    float beads=.54+.26*sin(flow)+.20*sin(flow*1.63+2.4);
                    float side=i.color.b;
                    float breakup=lerp(1,smoothstep(.21+.22*side,.50+.13*side,beads),saturate((depth-.39)*2.5));
                    float glint=pow(saturate(dot(reflect(-eye,n),normalize(float3(.41,.65,-.62)))),13);
                    float sheen=(.10+.65*torch)*glint+.17*f;
                    shade=float3(.009,.019,.019)+env*(.10+.42*f)+float3(.35,.41,.39)*sheen;
                    alpha=(.16+.20*f+.25*glint+.11*beads)*breakup;
                }
                else
                {
                    // Only the point where the stream lands emits rings. The surrounding
                    // film transmits the paving beneath it, feathering out at irregular edges.
                    float2 delta=(i.uv-_ImpactUV.xy)*float2(.96,1.15);
                    float r=length(delta);
                    float pulse=frac(r*8-_Time.y*1.83+.045*sin(atan2(delta.y,delta.x)*5));
                    float crest=smoothstep(.06,.16,pulse)*(1-smoothstep(.16,.31,pulse));
                    crest*=exp(-7.2*r)*smoothstep(.014,.072,r);
                    float breakup=smoothstep(.06,.64,i.color.g-.12*fleck);
                    shade=float3(.008,.016,.016)+env*(.13+.38*f)+crest*(.13+.38*torch);
                    alpha=(.21+.16*f+.17*crest)*breakup;
                }
                fixed4 result=fixed4(shade,alpha);
                UNITY_APPLY_FOG(i.fogCoord,result);
                return result;
            }
            ENDCG
        }
    }
}

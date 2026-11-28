Shader "AfterHours/East bank wet glass"
{
    Properties
    {
        _Wear ("Grime", 2D) = "gray" {}
        _Cracked ("Exposed fracture", Range(0,1)) = 0
        _Kind ("Pane, jet, pool, splash or deposit", Float) = 0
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
            struct Input { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; float2 uv:TEXCOORD0; float4 flight:TEXCOORD1; };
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
                if(_Kind>2.5 && _Kind<3.5)
                {
                    float phase=frac(_Time.y/v.flight.z+v.flight.w);
                    o.world.xz+=v.flight.xy*phase;
                    o.world.y+=4.90*v.flight.z*v.flight.z*phase*(1-phase);
                    float width=lerp(.0034,.0085,v.color.r)*(1-.27*phase);
                    o.world+=UNITY_MATRIX_V[0].xyz*(v.uv.x*width);
                    o.world+=UNITY_MATRIX_V[1].xyz*(v.uv.y*width*(1.2+1.9*abs(2*phase-1)));
                    o.normal=float3(0,1,0);o.pos=UnityWorldToClipPos(o.world);
                }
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
                // The existing hooded survey lamp sits immediately above the iron scale.
                float3 toLamp=float3(204,2.68,7.42)-i.world;
                float lamp=saturate(1-length(toLamp)/4.4);
                float3 lampDir=normalize(toLamp+float3(0,.001,0));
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
                    float3 reflection=reflect(-eye,n);
                    float glint=pow(saturate(dot(reflection,lampDir)),7);
                    float eyeSpec=pow(saturate(dot(n,eye)),13);
                    float facets=.58+.42*sin(flow*1.6+fleck*9);
                    shade=float3(.012,.028,.027)+env*(.20+.50*f)
                        +lamp*glint*float3(.94,.75,.52)
                        +torch*(.15*f+.54*eyeSpec*facets)*float3(.90,.95,.92);
                    alpha=(.22+.41*f+.32*glint+.18*eyeSpec+.11*beads)*breakup;
                }
                else if(_Kind<2.5)
                {
                    // Only the point where the stream lands emits rings. The surrounding
                    // film transmits the paving beneath it, feathering out at irregular edges.
                    float2 delta=(i.uv-_ImpactUV.xy)*float2(.96,1.15);
                    float r=length(delta);
                    float pulse=frac(r*8-_Time.y*1.83+.045*sin(atan2(delta.y,delta.x)*5));
                    float crest=smoothstep(.06,.16,pulse)*(1-smoothstep(.16,.31,pulse));
                    crest*=exp(-7.2*r)*smoothstep(.014,.072,r);
                    float breakup=smoothstep(.06,.64,i.color.g-.12*fleck);
                    float rim=pow(saturate(dot(reflect(-eye,n),lampDir)),16);
                    shade=float3(.008,.016,.016)+env*(.15+.44*f)+crest*(.18+.40*torch+.32*lamp)+rim*lamp*.23;
                    alpha=(.25+.21*f+.23*crest)*breakup;
                }
                else if(_Kind<3.5)
                {
                    float mask=1-smoothstep(.38,1,dot(i.uv,i.uv));
                    float lit=i.color.r*(.20+.62*torch+.35*lamp);
                    shade=lerp(float3(.06,.09,.09),float3(.85,.82,.72),lit);
                    alpha=mask*(.25+.51*lit);
                }
                else
                {
                    float2 u=i.uv;
                    float coarse=tex2D(_Wear,float2(u.x*2+u.y*.14,u.y*.28)).r;
                    float fine=tex2D(_Wear,float2(u.x*8.1+coarse*.49,u.y*.71)).r;
                    float edge=smoothstep(0,.16,u.x)*smoothstep(0,.14,1-u.x);
                    float reach=saturate(.53+(coarse-.28)*1.1+(fine-.32)*.42);
                    float band=smoothstep(reach-.30,reach+.13,u.y)*smoothstep(0,.22,1-u.y);
                    float limescale=smoothstep(.37,.61,coarse+fine*.18)*smoothstep(.18,.56,u.y);
                    float run=saturate(.29+(fine-.22)*1.72)*band;
                    float3 indirect=max(.015,ShadeSH9(float4(n,1)));
                    shade=lerp(float3(.17,.073,.026),float3(.61,.57,.42),limescale)
                        *(indirect+torch*1.13+.14*lamp);
                    alpha=edge*run*.72;
                }
                fixed4 result=fixed4(shade,alpha);
                UNITY_APPLY_FOG(i.fogCoord,result);
                return result;
            }
            ENDCG
        }
    }
}

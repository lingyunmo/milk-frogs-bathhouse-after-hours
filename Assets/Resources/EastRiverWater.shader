Shader "AfterHours/East River Water"
{
    Properties
    {
        [HideInInspector] _BerthLightA ("West quay lamp", Vector) = (238,2.47,-82,1)
        [HideInInspector] _BerthLightB ("East quay lamp", Vector) = (252.5,2.47,-82,1)
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            float4 _EastWetWave, _BerthLightA, _BerthLightB;
            float _NightBounceScale;
            struct Varyings
            {
                float4 pos: SV_POSITION;
                float3 w: TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.w = mul(unity_ObjectToWorld,v.vertex).xyz;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            float ripple(float phase) { return sin(phase) * saturate(1.0-fwidth(phase)*.30); }
            float randomCell(float2 cell)
            {
                float3 q=frac(float3(cell.xyx)*float3(.1031,.11369,.13787));
                q+=dot(q,q.yzx+19.19);
                return frac((q.x+q.y)*q.z);
            }
            float field(float2 p)
            {
                float2 cell=floor(p),f=frac(p);
                float2 u=f*f*(3-2*f);
                return lerp(lerp(randomCell(cell),randomCell(cell+float2(1,0)),u.x),
                            lerp(randomCell(cell+float2(0,1)),randomCell(cell+1),u.x),u.y);
            }
            float lampReflection(float3 w, float3 view, float3 lamp, float3 n)
            {
                float3 offset=lamp-w;
                float3 halfway=normalize(normalize(offset)+view);
                float highlight=saturate(dot(n,halfway));
                return pow(highlight,630)*saturate(1-length(offset.xz)/77);
            }
            half4 frag(Varyings i):SV_Target
            {
                float2 p=i.w.xz;
                float t=_Time.y;
                // Short capillary ripples are born in patches of wind. The two flow fields
                // move independently so a crest never spans the whole width of the channel.
                float swell=field(p*float2(.23,.39)+float2(.063,-.085)*t);
                float wind=field(p*float2(.57,.41)+float2(-.035,.11)*t+13.2);
                float flecks=field(p*float2(1.27,1.69)+float2(.22,-.16)*t);
                float2 q=p+float2(2.1*swell-1,1.8*wind-.9);
                float wave=(swell-.5)*1.7;
                float crossWave=(wind-.5)*1.6;
                float chop=ripple(dot(q,float2(3.1,-5.4))+.82*flecks+t*.71)*smoothstep(.36,.81,wind)
                          +ripple(dot(q,float2(-5.7,-2.3))+.63*swell-t*.92)*smoothstep(.38,.78,flecks)*.6;
                float rad=length(p-_EastWetWave.xy);
                float waveLive=step(.01,_EastWetWave.w);
                float ring=waveLive*saturate(1-abs(rad-_EastWetWave.z)*.23);
                float3 normal=normalize(float3(.042*crossWave+.024*chop+ring*wave*.04,1,.049*wave+.018*chop));
                float3 view=normalize(_WorldSpaceCameraPos-i.w);
                float grazing=pow(1-saturate(dot(normal,view)),3.3);
                float night=saturate(_NightBounceScale);
                float3 deep=float3(.014,.026,.030)*lerp(.25,1,night);
                float3 sky=unity_FogColor.rgb*.61+float3(.008,.013,.016)*night;
                float3 col=lerp(deep,sky,grazing*.68);
                col+=float3(.004,.006,.007)*saturate(.45+.35*wave+.14*chop)*night;
                float lamps=lampReflection(i.w,view,_BerthLightA.xyz,normal)
                           +lampReflection(i.w,view,_BerthLightB.xyz,normal);
                col+=float3(.19,.12,.047)*lamps*(.08+.92*smoothstep(.41,.76,flecks+.09*chop));
                // Existing blast wave briefly colours the ripples directly under the rising cloud.
                float transient=waveLive*saturate(1-(_EastWetWave.z-20)/220);
                col+=float3(.59,.135,.027)*transient*lampReflection(i.w,view,float3(_EastWetWave.x,19,_EastWetWave.y),normal);
                col+=float3(.033,.047,.046)*ring*(.45+.34*wave);
                UNITY_APPLY_FOG(i.fogCoord,col);
                return half4(col,1);
            }
            ENDCG
        }
    }
}

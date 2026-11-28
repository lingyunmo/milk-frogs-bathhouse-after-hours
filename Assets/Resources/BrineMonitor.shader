Shader "AfterHours/BrineMonitor"
{
    Properties
    {
        _MainTex ("Recorded frame", 2D) = "gray" {}
        _Signal ("Power and tape", Float) = 0
        _HeadTime ("Head change", Float) = -20
        _Luma ("Beam current", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Signal,_HeadTime,_Luma;
            float4 _TorchPosition,_TorchDirection,_TorchColor;
            struct Pixel {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; float3 normal:TEXCOORD2;};
            Pixel vert(appdata_base v)
            {
                Pixel p; p.pos=UnityObjectToClipPos(v.vertex); p.uv=v.texcoord;
                p.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                p.normal=UnityObjectToWorldNormal(v.normal); return p;
            }
            float hash(float2 v){return frac(sin(dot(v,float2(31.17,57.31)))*3121.23);}
            half4 frag(Pixel p):SV_Target
            {
                float2 uv=p.uv;
                float2 centred=uv*2-1;
                float rim=saturate(1-.20*dot(centred,centred));
                float2 view=centred*(1+.017*dot(centred,centred))*.478+.5;
                float rasterRow=floor(view.y*288);
                float field=floor(_Time.y*24);
                float settle=1-smoothstep(.035,.45,max(0,_Time.y-_HeadTime));
                float band=smoothstep(.0,.18,frac(view.y+_Time.y*1.72))*(1-smoothstep(.18,.36,frac(view.y+_Time.y*1.72)));
                view.x+=settle*band*.036+(hash(float2(rasterRow,field))-.5)*.0013;
                float3 image=tex2D(_MainTex,saturate(view)).rgb;
                float3 trail=tex2D(_MainTex,saturate(view-float2(.0032,0))).rgb;
                float shade=dot(lerp(image,trail,.12),float3(.28,.59,.13));
                float grain=hash(floor(view*float2(440,288))+float2(field,field*.31));
                float scan=.94+.06*cos(6.283185*view.y*288)*(1-smoothstep(.16,.52,fwidth(view.y)*288));
                // The old pickup tube rolls pale masonry into mid-grey while keeping raised signs distinct.
                float beam=max(.0,(shade-.010)*.93)/( .42+shade*.95);
                if(_Signal<.75) beam=_Signal>.25 ? .026+.14*grain*grain : 0;
                else beam=beam*scan*_Luma*(1-.36*settle*band)+.007*grain;
                float3 N=normalize(p.normal), V=normalize(_WorldSpaceCameraPos-p.world);
                float3 ray=_TorchPosition.xyz-p.world;
                float distance=length(ray); float3 L=ray/max(distance,.01);
                float lamp=smoothstep(_TorchDirection.w,.99,dot(-L,_TorchDirection.xyz));
                float glint=pow(saturate(dot(N,normalize(L+V))),55)*lamp/(1+.5*distance*distance);
                float3 R=reflect(-V,N);
                float3 reflected=DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,R,2),unity_SpecCube0_HDR);
                float fresnel=pow(1-saturate(dot(N,V)),3);
                return half4((.008+beam*rim)*float3(.79,.91,.86)+reflected*(.05+.12*fresnel)+_TorchColor.rgb*glint*.027,1);
            }
            ENDCG
        }
    }
}

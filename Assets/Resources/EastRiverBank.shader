Shader "AfterHours/East River Bank"
{
    Properties
    {
        _MainTex ("Scanned grain", 2D) = "gray" {}
        _Color ("Soil and vegetation", Color) = (.16,.20,.18,1)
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
            float4 _Color,_EastWetWave;
            float _NightBounceScale;
            struct Varyings {float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;};
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.p=UnityObjectToClipPos(v.vertex); o.w=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.n=UnityObjectToWorldNormal(v.normal); o.uv=v.texcoord;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float3 n=normalize(i.n);
                float grain=tex2D(_MainTex,i.uv*.55).g;
                float patch=tex2D(_MainTex,i.w.xz*.041+float2(.31,.71)).r;
                float slope=saturate(dot(n,normalize(float3(-.21,.62,.55))));
                float3 base=_Color.rgb*(.25+.28*slope+.18*grain+.27*patch)*lerp(.29,1,saturate(_NightBounceScale));
                float fire=step(.1,_EastWetWave.z)*saturate(1-distance(_EastWetWave.xy,i.w.xz)/108);
                base+=float3(.033,.012,.005)*fire*(.28+.72*saturate(dot(n,normalize(float3(_EastWetWave.x,20,_EastWetWave.y)-i.w))));
                // Trapped river haze is cooler than the airborne dust in the street.
                float haze=1-exp(-distance(_WorldSpaceCameraPos,i.w)*.0058);
                float3 coldHaze=unity_FogColor.rgb*float3(.47,.61,.71);
                return half4(lerp(base,coldHaze,haze*.76),1);
            }
            ENDCG
        }
    }
}

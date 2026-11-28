Shader "AfterHours/BrineSilhouette"
{
    Properties
    {
        _MainTex ("Night attendant colour",2D)="white" {}
        [Normal] _Weave ("Cotton weave",2D)="bump" {}
        _Crust ("Salt armour",Range(0,1))=0
        _Linen ("Canvas threads",2D)="gray" {}
        _Coat ("Uniform dye",Color)=(1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf StandardSpecular fullforwardshadows addshadow vertex:TransferSeam finalcolor:DampenLamp
        sampler2D _MainTex, _Weave, _Linen;
        float4 _MainTex_TexelSize;
        fixed4 _Coat;
        half _Crust;
        struct Input { float2 uv_MainTex; float2 uv2_Weave; float4 color:COLOR; float4 alternateUV; };
        void TransferSeam(inout appdata_full v,out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            o.alternateUV=v.texcoord2;
        }
        // The hand lamp is intentionally over-driven to illuminate masonry at street distances.
        // Keep cotton and dead skin below the lens bloom knee even inside its near hotspot.
        void DampenLamp(Input IN,SurfaceOutputStandardSpecular surface,inout fixed4 lit)
        {
            lit.rgb=all(isfinite(lit.rgb)) ? max(lit.rgb,0) : surface.Albedo*.16h;
            half brightest=max(lit.r,max(lit.g,lit.b));
            if(brightest>.28h) lit.rgb*= (.28h+.29h*(1-exp(-1.65h*(brightest-.28h))))/brightest;
        }
        float2 GrainSlope(float2 uv,float3 pigment)
        {
            const float3 luma=float3(.26,.54,.20);
            float value=dot(luma,pigment);
            float2 texel=_MainTex_TexelSize.xy;
            return float2(value-dot(tex2D(_MainTex,uv+float2(texel.x,0)).rgb,luma),
                          value-dot(tex2D(_MainTex,uv+float2(0,texel.y)).rgb,luma));
        }
        void surf(Input IN,inout SurfaceOutputStandardSpecular o)
        {
            float2 uv=IN.uv_MainTex;
            float4 pigment=tex2D(_MainTex,uv);
            float2 grain=GrainSlope(uv,pigment.rgb)*pigment.a;
            float zone=round(IN.color.r*255);
            float skin=step(.5,zone)*(1-step(2.5,zone));
            float leather=step(2.5,zone);
            // The geometry defines the outline. Where a hem samples the cutout margin, pick the
            // same physical material from inside the reference instead of cutting a hole in a joint.
            float2 swatch=skin>.5 ? float2(.519,.879) : leather>.5 ? float2(.410,.064) : float2(.404,.649);
            float3 color=lerp(tex2D(_MainTex,swatch).rgb,pigment.rgb,smoothstep(.08,.86,pigment.a));
            if(IN.alternateUV.z>.0001)
            {
                float4 alternate=tex2D(_MainTex,IN.alternateUV.xy);
                float3 lining=lerp(tex2D(_MainTex,swatch).rgb,alternate.rgb,smoothstep(.08,.86,alternate.a));
                color=lerp(color,lining,IN.alternateUV.z);
                grain=lerp(grain,GrainSlope(IN.alternateUV.xy,alternate.rgb)*alternate.a,IN.alternateUV.z);
            }
            float coat=(1-skin)*(1-leather)*smoothstep(.40,.55,IN.color.g);
            color*=lerp(float3(1,1,1),_Coat.rgb,coat*.7);
            // A folded shoulder yoke breaks the flat stretch of cloth below the rear collar.
            float rear=IN.color.b;
            float across=abs(IN.alternateUV.w);
            float yokeHeight=1.344+.027*across;
            // Twin-needle back seam and cloth nap are independent of the portrait projection.
            float centre=1-smoothstep(.010,.030,across);
            float welt=1-smoothstep(.002,.012,abs(across-.032));
            float canvas=tex2D(_Linen,IN.uv2_Weave*.78).g;
            color*=lerp(1,.91+canvas*.37-.29*centre+.10*welt,rear);
            float yoke=IN.color.g*1.81-yokeHeight;
            color*=1-rear*.29*(1-smoothstep(.001,.010,abs(yoke)));
            float fibre=dot(color,float3(.26,.54,.20));
            float saltZone=smoothstep(.46,.62,IN.color.g)*(1-smoothstep(.78,.88,IN.color.g));
            float crystals=_Crust*saltZone*smoothstep(.025,.26,fibre+.05*sin(uv.x*493)*cos(uv.y*365));
            o.Albedo=pow(saturate(color),1.07)*.88+crystals*float3(.11,.16,.15);
            float2 weave=UnpackNormal(tex2D(_Weave,IN.uv2_Weave)).xy;
            o.Normal=normalize(float3(clamp(grain*1.5,-.26,.26)+weave*(1-skin)*(1-leather)*.37,1));
            o.Specular=lerp(float3(.016,.018,.016),float3(.04,.045,.041),skin*.25+leather*.7);
            o.Smoothness=saturate(.19+.11*skin+.16*leather+.13*fibre-.15*crystals);
            o.Occlusion=lerp(.82,1,saturate(fibre*5));
            o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}

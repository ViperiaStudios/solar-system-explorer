Shader "SolarExplorer/FlightTrail"
{
    Properties { _Opacity ("Visibility",Float)=1 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha One
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Opacity;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            v2f vert(appdata_full v)
            {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy; o.color=v.color;
                return o;
            }
            half4 frag(v2f i):SV_Target
            {
                float age=saturate(i.uv.x);
                float d=abs(2*i.uv.y-1);
                float feather=clamp(fwidth(d)*.55,.065,.46);
                float core=1-smoothstep(.135-feather,.135+feather,d);
                float fade=pow(1-age,1.55);
                float glow=exp(-d*d*4.5);
                float3 tint=lerp(i.color.rgb,float3(.83,.94,1),core*.52);
                return half4(tint,(core*.76+glow*.15)*fade*_Opacity);
            }
            ENDCG
        }
    }
}

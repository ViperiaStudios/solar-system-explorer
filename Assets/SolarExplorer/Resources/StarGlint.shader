Shader "SolarExplorer/StarGlint"
{
    Properties {
        _AmbientTime ("Animation clock",Float)=0
        _Flight ("Travelling view",Float)=0
        _Travel ("Travel offset",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Background+10" "RenderType"="Transparent" }
        Blend SrcAlpha One ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _AmbientTime,_Flight,_Travel;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; float3 center:TEXCOORD1; float4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            v2f vert(appdata v)
            {
                v2f o; o.uv=v.uv*2-1; o.color=v.color;
                if(_Flight>.5)
                {
                    // Use each quad's shared seed to wrap the whole star together.
                    float depth=frac(v.color.a*177.7);
                    float y=frac(v.color.a-_Travel/1200)-.5;
                    float3 star=v.center*lerp(.28,1,depth);
                    star.y=y*1200;
                    float range=distance(mul(unity_ObjectToWorld,float4(star,1)).xyz,_WorldSpaceCameraPos);
                    float size=clamp(.56*length(v.vertex.xyz-v.center),.69,2.1);
                    v.vertex.xyz=star+mul((float3x3)UNITY_MATRIX_I_V,float3(o.uv*size,0));
                    o.color.rgb*=.84*(1-smoothstep(.37,.5,abs(y)))*smoothstep(75,240,range);
                }
                o.pos=UnityObjectToClipPos(v.vertex);
                return o;
            }
            half4 frag(v2f i):SV_Target
            {
                float r=length(i.uv);
                float core=exp(-r*r*22);
                float spikes=exp(-abs(i.uv.x)*32)*exp(-abs(i.uv.y)*3)+exp(-abs(i.uv.y)*32)*exp(-abs(i.uv.x)*3);
                float glint=(core+spikes*0.20)*(1-smoothstep(0.65,1,r));
                float pulse=0.92+0.08*sin(_AmbientTime*0.4+i.color.a*18);
                return half4(i.color.rgb*pulse,glint);
            }
            ENDCG
        }
    }
}

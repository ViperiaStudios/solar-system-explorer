Shader "SolarExplorer/Airlock"
{
    Properties {
        [PerRendererData] _MainTex ("Door leaves",2D)="black"{}
        _Aspect ("Viewport",Float)=1.78
        _Clock ("Seconds",Float)=0
        _Open ("Travel",Float)=0
        _Title ("Title",Float)=0
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(appdata_base v) {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy; return o;
            }
            sampler2D _MainTex;
            float _Aspect, _Clock, _Open, _Title;
            float band(float d,float w) { return 1-smoothstep(w*.45,w,abs(d)); }
            half4 frag(v2f i):SV_Target {
                float2 p=(i.uv-.5)*float2(_Aspect,1);
                float dir=p.x<0?-1:1;
                float d=abs(p.x)-_Open*(_Aspect*.5+.09);
                float2 leaf=float2(dir*d,p.y);
                float2 uv=.5+leaf/float2(1672./941.,1)/max(1.,_Aspect*941./1672.);
                half3 metal=tex2D(_MainTex,saturate(uv)).rgb;
                float t=_Clock;
                float power=smoothstep(.02,.72,t);
                float scan=abs(uv.x-.5)-.57+.47*t;
                float sweep=exp2(-55*scan*scan);
                float edge=exp2(-abs(d)*52);
                float y=abs(p.y);
                float unlock=smoothstep(1.78,2.19,t)*(1-smoothstep(2.42,3.48,t));
                float ignition=exp2(-abs(y-.79*(t-1.81))*31);
                float3 ice=float3(.26,.76,1);
                float3 color=metal*(.34+.51*power+.32*sweep);
                color+=ice*smoothstep(.58,.98,metal.b)*(.12+.46*sweep+.15*sin(5*t));
                color*=1-.45*smoothstep(.24,.8,length(i.uv-.5));
                color*=1-.55*_Title*(1-smoothstep(.18,.4,length(p)));
                // Thin running lamps and a brief wash of light leaking from the seal.
                float seal=unlock*(.26+ignition*2.3)*(edge+.9*band(d,.003));
                color+=ice*seal;
                color+=ice*unlock*exp2(-60*y-3*abs(p.x))*.78;
                float inside=step(0,d);
                float shadow=(1-inside)*exp2(-abs(d)*32)*.62;
                float alpha=inside+shadow;
                color=color*inside+ice*(1-inside)*edge*unlock*.36;
                // Orbit and moving satellite above the wordmark, in viewport-height units.
                float2 q=p/min(1.,_Aspect*1.5)-float2(0,.126);
                float2 r=float2(.94*q.x+.342*q.y,-.342*q.x+.94*q.y);
                float a=t*2.5-1.;
                float orbit=band(length(r*float2(1,2.85))-.052,.0028);
                float globe=band(length(q)-.023,.002);
                float spark=length(r-float2(cos(a)*.052,sin(a)*.052/2.85));
                color+=_Title*(ice*(.72*orbit+.9*globe+exp2(-220*spark))+band(spark,.005));
                return half4(color,alpha);
            }
            ENDCG
        }
    }
}

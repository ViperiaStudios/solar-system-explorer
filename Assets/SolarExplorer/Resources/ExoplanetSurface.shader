Shader "SolarExplorer/ExoplanetSurface"
{
    Properties {
        _Color ("Color",Color)=(0.6,0.4,0.25,1)
        _Secondary ("Secondary",Color)=(0.13,0.11,0.10,1)
        _Seed ("World",Float)=0
        _Star ("Star",Float)=0
        _Clock ("Clock",Float)=0
        _MainTex ("Granulation or crater relief",2D)="white"{}
        _Strata ("Rock and dust",2D)="grey"{}
        _Clouds ("Cloud detail",2D)="black"{}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color,_Secondary; float _Seed,_Star,_Clock;
            sampler2D _MainTex,_Strata,_Clouds;
            float4 _MainTex_TexelSize;
            struct v2f { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float3 world:TEXCOORD2; float2 uv:TEXCOORD3; };
            v2f vert(appdata_base v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.p=v.vertex.xyz*2; o.n=UnityObjectToWorldNormal(v.normal); o.world=mul(unity_ObjectToWorld,v.vertex).xyz; o.uv=v.texcoord.xy; return o; }
            float hash(float3 p) { return frac(sin(dot(p,float3(127.1,311.7,74.7)))*43758.5453); }
            float noise(float3 p)
            {
                float3 c=floor(p),f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(lerp(hash(c),hash(c+float3(1,0,0)),f.x),lerp(hash(c+float3(0,1,0)),hash(c+float3(1,1,0)),f.x),f.y),
                    lerp(lerp(hash(c+float3(0,0,1)),hash(c+float3(1,0,1)),f.x),lerp(hash(c+float3(0,1,1)),hash(c+1),f.x),f.y),f.z);
            }
            float fbm(float3 p) { return noise(p)*0.52+noise(p*2.03)*0.26+noise(p*4.09)*0.14+noise(p*8.17)*0.08; }
            half4 frag(v2f i):SV_Target
            {
                float3 p=normalize(i.p),n=normalize(i.n),eye=normalize(_WorldSpaceCameraPos-i.world);
                float facing=saturate(dot(n,eye));
                float2 uv=i.uv+float2(_Seed*.173,0);
                float poles=saturate(1-p.y*p.y);
                if(_Star>0.5)
                {
                    float3 drift=float3(_Clock*.07,_Clock*.023,_Seed*4);
                    float2 warp=float2(fbm(p*5+drift),fbm(p*6+drift+12))-.5;
                    float cells=fbm(p*59+warp.xyx*9+drift);
                    float3 mapped=tex2D(_MainTex,uv+warp*.018*poles).rgb;
                    float heat=saturate(mapped.g*.75+mapped.r*.33+cells*.68-.36);
                    float3 plasma=lerp(float3(.45,.012,.002),_Color.rgb*2.5,heat);
                    plasma+=float3(1.65,.96,.29)*pow(heat,4);
                    plasma+=float3(1,.23,.04)*pow(1-facing,3)*.72;
                    if(_Seed>3) plasma*=_Seed>7?float3(1,.54,.42):float3(1,.71,.62);
                    return half4(plasma,1);
                }
                // Domain warping is continuous at the longitude seam. Fine surface
                // features come from the source maps even at full camera zoom.
                float3 q=p+float3(2.3,1.7,3.1)*_Seed;
                float2 plates=float2(fbm(q*3.4),fbm(q*5.1+7))-.5;
                float2 st=uv+float2(.16,.19)*plates*poles;
                float2 craterUV=uv+plates*.013*poles;
                float crater=tex2D(_MainTex,craterUV).r;
                float dust=tex2D(_Strata,float2(st.x*2,st.y)).r;
                float fine=tex2D(_MainTex,float2(st.x*3+.34,st.y)).g;
                float relief=saturate((crater-.18)*1.8+(dust-.38)*.72+(fine-.18)*1.1+.4);
                float elevation=plates.x+plates.y*.52+(relief-.5)*.38+(fbm(q*25)-.5)*.23;
                float3 rock=lerp(_Secondary.rgb,_Color.rgb,smoothstep(-.22,.17,elevation))*(.47+relief*1.12);
                float water=0, steam=0, ice=0;
                float3 glow=0;
                if(_Seed<.5) {
                    float fissure=abs(elevation+.09);
                    glow=float3(1.6,.18,.012)*(1-smoothstep(.002,.018,fissure))*smoothstep(.38,.71,dust+plates.y+.2);
                } else if(_Seed<1.5) {
                    rock=lerp(float3(.085,.049,.035),float3(.78,.59,.36),saturate(relief+plates.y));
                } else if(_Seed<3.5 || _Seed>6.5) {
                    float shore=_Seed>6.5?.074:(_Seed<2.5?.115:.042);
                    water=1-smoothstep(shore-.006,shore+.009,elevation);
                    float3 sea=lerp(float3(.004,.021,.064),float3(.024,.21,.26),smoothstep(shore-.14,shore,elevation));
                    rock=lerp(rock*float3(1.19,1,.75),sea,water);
                    ice=smoothstep(.72,.87,abs(p.y)+.46*plates.y+relief*.065);
                    steam=_Seed>6.5?.87:(_Seed<2.5?.98:.64);
                } else if(_Seed<4.5 || _Seed>5.5) {
                    float fracture=abs(elevation+.035);
                    ice=smoothstep(.0,.09,fracture)*(_Seed>5.5?.94:.68);
                    rock=lerp(_Secondary.rgb,_Color.rgb,relief*.68);
                } else {
                    float belts=sin((p.y+plates.x*.17)*75+fine*8);
                    rock*=.96+.18*belts; steam=.24;
                }
                rock=lerp(rock,float3(.66,.81,.97)*(.33+relief),ice);
                float2 wind=float2(_Clock*.00066+_Seed*.31,0);
                float clouds=tex2D(_Clouds,st+wind).r*steam;
                float shade=tex2D(_Clouds,st+wind+float2(.002,.001)).r*steam;
                float3 light=normalize(-i.world);
                // Sample neighboring texels along the globe's longitude and latitude.
                // This keeps small ridges attached to the rotating terrain at every zoom.
                float2 du=float2(_MainTex_TexelSize.x*4,0), dv=float2(0,_MainTex_TexelSize.y*4);
                float slopeU=tex2D(_MainTex,craterUV+du).r-tex2D(_MainTex,craterUV-du).r;
                float slopeV=tex2D(_MainTex,craterUV+dv).r-tex2D(_MainTex,craterUV-dv).r;
                float3 east=float3(-p.z,0,p.x);
                float3 reliefNormal=east*slopeU+cross(east,p)*slopeV;
                float3 terrain=normalize(n-mul((float3x3)unity_ObjectToWorld,reliefNormal)*.09*(1-water)*(1-clouds));
                float day=saturate(dot(terrain,light))*smoothstep(-.1,.16,dot(n,light));
                rock=lerp(rock*(1-.55*shade),float3(.94,.96,1),saturate(clouds*1.3));
                float3 color=rock*(float3(.045,.062,.094)+float3(1.48,1.09,.88)*pow(day,.85));
                float spec=pow(saturate(dot(n,normalize(light+eye))),80);
                color+=float3(1,.62,.32)*spec*day*water*(1-clouds)*(1-ice);
                float3 rim=_Seed<1.5?float3(.8,.39,.15):float3(.16,.54,1);
                color+=rim*pow(1-facing,3.8)*saturate(day+.15)*.54+glow;
                return half4(color,1);
            }
            ENDCG
        }
    }
}

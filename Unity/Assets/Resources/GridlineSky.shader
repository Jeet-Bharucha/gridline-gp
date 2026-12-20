Shader "Gridline/Sky" {
Properties {
    _Zenith ("Upper sky", Color) = (.09,.3,.65,1)
    _Horizon ("Haze", Color) = (.7,.8,.9,1)
    _SunDir ("Sun direction", Vector) = (0,1,0,0)
    _Night ("Night", Float) = 0
}
SubShader {
    Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
    Cull Off ZWrite Off
    Pass {
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Horizon, _Zenith;
            float _Night;
            float4 _SunDir;
        CBUFFER_END
        struct OutSky { float4 pos : SV_POSITION; float3 ray : TEXCOORD0; };
        OutSky vert(float3 positionOS : POSITION){
            OutSky o;
            o.pos=TransformObjectToHClip(positionOS);
            o.ray=positionOS;
            return o;
        }
        float hashSky(float2 p){
            float3 q=frac(p.xyx*.1031);
            q+=dot(q,q.yzx+33.33);
            return frac((q.x+q.y)*q.z);
        }
        float mist(float2 p){
            float2 a=floor(p), b=frac(p);
            b=b*b*(3-2*b);
            return lerp(lerp(hashSky(a),hashSky(a+float2(1,0)),b.x),
                        lerp(hashSky(a+float2(0,1)),hashSky(a+1),b.x),b.y);
        }
        half4 frag(OutSky i) : SV_Target {
            float3 d=normalize(i.ray);
            float y=saturate(d.y);
            float3 sky=lerp(_Horizon.rgb,_Zenith.rgb,1-exp(-4.3*y));
            float2 p=d.xz*2.7/(y+.12);
            float clouds=.55*mist(p)+.27*mist(2.2*p)+.13*mist(4.7*p)+.05*mist(10*p);
            sky=lerp(sky,_Horizon.rgb*1.18,smoothstep(.5,.78,clouds)*smoothstep(.015,.21,y)*.8);
            float sun=saturate(dot(d,_SunDir.xyz));
            sky+=float3(1,.82,.62)*(pow(sun,64)*.37+smoothstep(.9997,.99995,sun)*1.8)*(1-_Night);
            return half4(sky,1);
        }
        ENDHLSL
    }
}
}

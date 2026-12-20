Shader "Gridline/Contact" {
 SubShader {
  Tags {"Queue"="Transparent-50" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"}
  Pass {
   ZWrite Off Cull Off Blend Zero OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct Vary {float4 p:SV_POSITION;float2 xz:TEXCOORD0;};
   Vary vert(float3 p:POSITION){
    Vary o;o.p=TransformObjectToHClip(p);
    o.xz=float2(p.x*3.4,.17+p.y*6.6);
    return o;
   }
   float patchAO(float2 p){return exp2(-dot(p,p));}
   half4 frag(Vary i):SV_Target{
    float2 p=i.xz;
    float body=patchAO(p/float2(.72,1.66));
    float wheel=patchAO((abs(p)-float2(.83,1.72))/float2(.205,.29));
    float wing=patchAO((p-float2(0,2.42))/float2(.89,.345));
    float edge=1-smoothstep(1.25,1.69,abs(p.x));
    return half4(0,0,0,min(.88,.82*body+.76*wheel+.51*wing)*edge);
   }
   ENDHLSL
  }
 }
}
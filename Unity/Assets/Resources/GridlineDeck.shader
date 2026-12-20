Shader "Gridline/PolishedConcrete" {
 Properties {
  _Grain("Aggregate",2D)="gray"{}
  _View("Reflection",2D)="black"{}
  _Amount("Gloss",Float)=0
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
  Pass {
   Tags { "LightMode"="UniversalForwardOnly" }
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
   TEXTURE2D(_View); SAMPLER(sampler_View);
   CBUFFER_START(UnityPerMaterial)
   float4 _View_TexelSize;
   float _Amount;
   CBUFFER_END
   struct Vary {float4 pos:SV_POSITION; float4 screen:TEXCOORD0; float2 floorPos:TEXCOORD1; float3 world:TEXCOORD2;};
   Vary vert(float3 p:POSITION){
    Vary o;
    o.pos=TransformObjectToHClip(p);
    o.screen=ComputeScreenPos(o.pos);
    o.world=TransformObjectToWorld(p);
    o.floorPos=p.xz*36;
    return o;
   }
   half4 frag(Vary i):SV_Target{
    float2 p=i.floorPos;
    float radius=length(p);
    float2 uv=i.screen.xy/i.screen.w;
    uv.x=1-uv.x;
    float grain=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,p*.32).r;
    float2 d=abs(_View_TexelSize.xy)*(.65+grain*1.6);
    uv.y+=(grain-.64)*.006;
    half3 reflected=SAMPLE_TEXTURE2D(_View,sampler_View,uv).rgb*.4;
    reflected+=.15*(SAMPLE_TEXTURE2D(_View,sampler_View,uv+d).rgb+SAMPLE_TEXTURE2D(_View,sampler_View,uv-d).rgb+
      SAMPLE_TEXTURE2D(_View,sampler_View,uv+float2(-d.x,d.y)).rgb+SAMPLE_TEXTURE2D(_View,sampler_View,uv+float2(d.x,-d.y)).rgb);
    float pool=1-smoothstep(2.9,6.8,radius);
    float aa=max(fwidth(radius),.002);
    float ring=1-smoothstep(.016,.016+aa,abs(radius-3.21));
    float seam=1-smoothstep(.012,.012+aa,abs(radius-3.30));
    float edge=1-saturate(GetWorldSpaceNormalizeViewDir(i.world).y);
    half3 baseCol=half3(.097,.11,.13)*(.22+.78*pool)*(.54+.66*grain)*(1-.86*seam);
    baseCol+=ring*half3(.45,.55,.72);
    return half4(baseCol+reflected*_Amount*(.35+.65*edge),1);
   }
   ENDHLSL
  }
 }
 FallBack "Universal Render Pipeline/Lit"
}
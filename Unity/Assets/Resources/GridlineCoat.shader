Shader "Gridline/Coachwork" {
 Properties {
  [MainTexture] _BaseMap("Wrap", 2D)="white"{}
  [MainColor] _BaseColor("Paint",Color)=(1,1,1,1)
  _FibreMap("Woven tow",2D)="gray"{}
  _Carbon("Composite",Float)=0
  _Metallic("Metal",Range(0,1))=.24
  _Smoothness("Finish",Range(0,1))=.78
  _Cull("Cull",Float)=2
  _Cutoff("Cutoff",Float)=.5
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Tags { "LightMode"="UniversalForwardOnly" }
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   TEXTURE2D(_FibreMap); SAMPLER(sampler_FibreMap);
   CBUFFER_START(UnityPerMaterial)
   float4 _BaseColor,_BaseMap_ST;
   float _Carbon,_Smoothness,_Metallic,_Cutoff,_Cull;
   CBUFFER_END
   float _GridStudio, _GridWet, _GridNight, _GridPhase;
   struct Vary {
    float4 clipPos:SV_POSITION;
    float3 world:TEXCOORD0;
    float3 local:TEXCOORD1;
    half3 normal:TEXCOORD2;
    float2 uv:TEXCOORD3;
    half fog:TEXCOORD4;
   };
   Vary vert(float4 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0){
    Vary o;
    o.world=TransformObjectToWorld(p.xyz);
    o.clipPos=TransformWorldToHClip(o.world);
    o.local=p.xyz;
    o.normal=TransformObjectToWorldNormal(n);
    o.uv=uv;
    o.fog=ComputeFogFactor(o.clipPos.z);
    return o;
   }
   half4 frag(Vary i):SV_Target{
    float3 n=normalize(i.normal),v=GetWorldSpaceNormalizeViewDir(i.world);
    // Beads cling to upward-facing lacquer. Fade before subpixel highlights shimmer.
    float2 cell=i.local.xz*108;
    float resolved=1-smoothstep(.28,1.05,length(fwidth(cell)));
    half wet=saturate(_GridWet);
    if(wet>.025 && resolved>0 && n.y>.08){
     float3 hash=frac(floor(cell).xyx*float3(.1031,.103,.0973));
     hash+=dot(hash,hash.yzx+33.33);
     float2 jitter=frac((hash.xx+hash.yz)*hash.zy);
     float2 delta=frac(cell)-.2-.6*jitter;
     float bead=1-smoothstep(.003,.032,dot(delta,delta));
     n=normalize(n+TransformObjectToWorldDir(float3(delta.x,0,delta.y),false)*bead*resolved*wet*n.y*3.2);
    }
    float3 r=reflect(-v,n);
    half4 wrap=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
    half3 albedo=wrap.rgb*_BaseColor.rgb;
    half mask=saturate(_Carbon*(1-wrap.a)+max(_Carbon-1,0));
    float3 obj=abs(TransformWorldToObjectDir(n));
    float3 weights=obj*obj; weights*=weights;
    weights/=max(.0001,dot(weights,float3(1,1,1)));
    float3 q=i.local*7.8125;
    half3 weave=SAMPLE_TEXTURE2D(_FibreMap,sampler_FibreMap,q.zy).rgb*weights.x+
                SAMPLE_TEXTURE2D(_FibreMap,sampler_FibreMap,q.xz).rgb*weights.y+
                SAMPLE_TEXTURE2D(_FibreMap,sampler_FibreMap,q.xy).rgb*weights.z;
    float3 ray=TransformWorldToObjectDir(r);
    half sheen=(weave.g-.5)*(ray.x*ray.x-ray.z*ray.z);
    half3 fibre=half3(.042,.047,.057)*max(.12,1.78*weave.r+sheen*1.25);
    albedo=lerp(albedo,fibre,mask);
    half gloss=saturate(_Smoothness+mask*(weave.b-.5)*.21);
    gloss=lerp(gloss,.955,wet*.72);
    half metal=lerp(_Metallic,.12,mask);
    half nv=saturate(dot(n,v));
    half rim=pow(1-nv,4);
    Light keyLight=GetMainLight(TransformWorldToShadowCoord(i.world),true,false);
    half visibility=keyLight.shadowAttenuation;
    half nl=saturate(dot(n,keyLight.direction));
    half nh=saturate(dot(n,SafeNormalize(v+keyLight.direction)));
    half3 lit=keyLight.color*visibility;
    half3 ambient=SampleSH(n)*lerp(1,.34,_GridStudio);
    half3 env=GlossyEnvironmentReflection(r,i.world,1-gloss,1,GetNormalizedScreenSpaceUV(i.clipPos),true);
    if(_GridStudio>.5){
     // Reflected overhead and side strip lights in a dark photographic bay.
     float3 a=abs(r);
     float spread=.012+(1-gloss)*(1-gloss)*.32;
     float bar=abs(a.x-.53*a.y);
     float strip=(1-smoothstep(.027,.027+spread,bar))*smoothstep(.25,.48,r.y);
     float side=(1-smoothstep(.018,.018+spread,abs(r.y-.18)))*smoothstep(.55,.92,a.x);
     float rear=(1-smoothstep(.025,.025+spread,abs(a.z-.68*a.y)))*saturate(r.y);
     env=half3(.045,.055,.076)+max(r.y,0)*.17+
         gloss*gloss*(strip*half3(5,5.1,5.3)+side*half3(2.7,3.3,4)+rear*half3(3.3,2.9,2.5));
     lit*=.58;
    }
    else if(_GridNight>.5){
     // Approximate the paired light banks at the player's pace without extra probes.
     float3 axis=TransformWorldToObjectDir(r);
     float phase=abs(frac(_GridPhase+axis.z*.58+i.local.z*.03125)-.5);
     float band=1-smoothstep(.02,.055+(1-gloss)*.13,phase);
     float bank=1-smoothstep(.04,.21,abs(abs(axis.x)-.96*r.y));
     env+=half3(2.3,2.65,3.1)*band*bank*smoothstep(.12,.38,r.y)*gloss*gloss;
    }
    half3 f0=lerp(half3(.042,.042,.042),albedo,metal);
    half3 spec=lerp(f0,half3(1,1,1),rim);
    half3 rgb=albedo*(1-metal*.65)*(ambient+lit*nl);
    rgb+=env*spec*(.32+.68*gloss);
    rgb+=lit*nl*(f0*pow(nh,12+gloss*gloss*215)*3+pow(nh,450)*.65*gloss);
    // Dielectric top layer with an independent, narrow light lobe.
    half coat=(.035+.965*pow(1-nv,5))*smoothstep(.24,.88,gloss);
    half alpha=max(.045,(1-gloss)*.37);
    float a2=alpha*alpha;
    float denom=1+nh*nh*(a2-1);
    float distribution=a2/max(.00001,3.14159*denom*denom);
    rgb=rgb*(1-coat*.5)+coat*(env+lit*nl*min(22.0,distribution*.25));
    return half4(MixFog(rgb,i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
 FallBack "Universal Render Pipeline/Lit"
}

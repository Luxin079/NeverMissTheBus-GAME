Shader "NeverMissTheBus/Winter Flurries"
{
    SubShader
    {
        Tags { "Queue"="Transparent+8" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float3 position : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float distance : TEXCOORD1; };
            Varyings Vert(Input input)
            {
                Varyings o;
                float3 world=TransformObjectToWorld(input.position);
                o.position=TransformWorldToHClip(world);
                o.color=input.color;
                o.uv=input.uv;
                o.distance=distance(world,_WorldSpaceCameraPos);
                return o;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv=abs(input.uv*2-1);
                float shape=1-smoothstep(.52,.97,max(uv.x,uv.y)+min(uv.x,uv.y)*.30);
                float fade=smoothstep(1.1,3,input.distance)*(1-smoothstep(16,31,input.distance));
                return half4(input.color.rgb,input.color.a*shape*fade);
            }
            ENDHLSL
        }
    }
}

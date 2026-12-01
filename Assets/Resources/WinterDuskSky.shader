Shader "NeverMissTheBus/Winter Dusk Sky"
{
    Properties
    {
        _Horizon ("Horizon", Color) = (.26,.39,.53,1)
        _Zenith ("Zenith", Color) = (.045,.084,.163,1)
        _Moonlight ("Moonlight", Color) = (.67,.82,.99,1)
        _CloudTint ("Cloud tint", Color) = (.105,.17,.25,1)
        _CloudCover ("Cloud cover", Range(0,1)) = .63
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Horizon, _Zenith, _Moonlight, _CloudTint;
            float _CloudCover;
            CBUFFER_END

            struct Input { float3 position : POSITION; };
            struct Varyings { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };
            Varyings Vert(Input input)
            {
                Varyings o;
                o.position = TransformObjectToHClip(input.position);
                o.direction = input.position;
                return o;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p,float2(117.31,269.47)))*43758.5453);
            }

            float CloudNoise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = smoothstep(0,1,frac(p));
                return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),f.x),
                            lerp(Hash(cell+float2(0,1)),Hash(cell+1),f.x),f.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 ray = normalize(input.direction);
                float altitude = max(0,ray.y);
                float gradient = smoothstep(-.09,.67,ray.y);
                half3 sky = lerp(_Horizon.rgb,_Zenith.rgb,gradient);
                float2 p = ray.xz/(altitude+.23)*1.75 + float2(.003,-.0012)*_Time.y;
                float2 tiles = floor(p*15)/15;
                float layered = .64*CloudNoise(tiles*float2(1,1.6)) + .25*CloudNoise(tiles*3.1) + .11*CloudNoise(tiles*6.2);
                float threshold = lerp(.72,.42,_CloudCover);
                float cloud = smoothstep(threshold,threshold+.14,layered);
                float band = smoothstep(.018,.14,ray.y)*(1-smoothstep(.65,.95,ray.y));
                float cloudLight = smoothstep(.25,.63,CloudNoise(p*.54 + 10.1));
                sky = lerp(sky,lerp(_CloudTint.rgb,_Horizon.rgb,.27+.26*cloudLight),cloud*band*.72);
                float lowHaze = (1-smoothstep(-.025,.24,ray.y))*smoothstep(-.14,.015,ray.y);
                sky = lerp(sky,_Horizon.rgb,lowHaze*.51);
                float moon = dot(ray,normalize(float3(-.68,.39,.63)));
                float disk = smoothstep(.99854,.99891,moon);
                float halo = smoothstep(.934,.999,moon)*.115;
                sky += _Moonlight.rgb*(disk*.37+halo)*(1-cloud*band*.82);
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}

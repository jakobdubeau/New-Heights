Shader "NewHeights/Facade"
{
    Properties
    {
        _BaseColor("Wall", Color) = (0.8, 0.78, 0.72, 1)
        [NoScaleOffset] _BaseMap("Wall Texture", 2D) = "white" {}
        _GlassColor("Glass", Color) = (0.18, 0.24, 0.32, 1)
        _LitColor("Lit Glass", Color) = (0.55, 0.62, 0.7, 1)
        _FloorHeight("Floor Height", Float) = 3.3
        _BaySize("Bay Width", Float) = 2.6
        _WindowFill("Window Fill", Vector) = (0.7, 0.6, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _GlassColor;
                half4 _LitColor;
                float _FloorHeight;
                float _BaySize;
                float4 _WindowFill;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.normalWS);
                float u = abs(n.x) > abs(n.z) ? i.positionWS.z : i.positionWS.x;
                float2 wallUV = abs(n.y) > 0.5 ? i.positionWS.xz : float2(u, i.positionWS.y);
                half3 albedo = _BaseColor.rgb * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, wallUV / 3).rgb;
                half smooth = 0.15;
                half metal = 0;

                if (abs(n.y) < 0.5)
                {
                    float2 cell = float2(u / _BaySize, i.positionWS.y / _FloorHeight);
                    float2 f = frac(cell);
                    float2 m = (1 - _WindowFill.xy) * 0.5;
                    if (f.x > m.x && f.x < 1 - m.x && f.y > m.y && f.y < 1 - m.y)
                    {
                        float h = Hash(floor(cell));
                        albedo = lerp(_GlassColor.rgb, _LitColor.rgb, step(0.8, h) * 0.6 + h * 0.25);
                        smooth = 0.93;
                        metal = 0.2;
                    }
                    else if (f.y < m.y * 0.6)
                    {
                        albedo *= 0.82;
                    }
                }

                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.positionCS = i.positionCS;
                input.normalWS = n;
                input.viewDirectionWS = SafeNormalize(GetWorldSpaceViewDir(i.positionWS));
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                input.fogCoord = i.fogFactor;
                input.bakedGI = SampleSH(n);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surf = (SurfaceData)0;
                surf.albedo = albedo;
                surf.metallic = metal;
                surf.smoothness = smooth;
                surf.occlusion = 1;
                surf.alpha = 1;
                surf.normalTS = half3(0, 0, 1);

                half4 color = UniversalFragmentPBR(input, surf);
                return half4(MixFog(color.rgb, i.fogFactor), 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}

Shader "NewHeights/Surface"
{
    Properties
    {
        _BaseColor("Tint", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _BaseMap("Albedo", 2D) = "white" {}
        [NoScaleOffset] _BumpMap("Normal", 2D) = "bump" {}
        [NoScaleOffset] _RoughMap("Roughness", 2D) = "black" {}
        _BumpScale("Normal Strength", Float) = 1
        _Tiling("Metres Per Tile", Float) = 2
        _Smoothness("Smoothness", Range(0, 1)) = 0.3
        _Metallic("Metallic", Range(0, 1)) = 0
        [HDR] _EmissionColor("Emission", Color) = (0, 0, 0, 0)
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
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_RoughMap); SAMPLER(sampler_RoughMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _BumpScale;
                float _Tiling;
                half _Smoothness;
                half _Metallic;
                half4 _EmissionColor;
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
                float3 positionMS : TEXCOORD1;
                float3 normalOS : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                float3 scale = float3(length(GetObjectToWorldMatrix()._m00_m10_m20), length(GetObjectToWorldMatrix()._m01_m11_m21), length(GetObjectToWorldMatrix()._m02_m12_m22));
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.positionMS = v.positionOS.xyz * scale;
                o.normalOS = v.normalOS;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float fogFactor = ComputeFogFactorZ0ToFar(-TransformWorldToView(i.positionWS).z);

                float3 n = normalize(i.normalOS);
                float3 blend = pow(abs(n), 4);
                blend /= dot(blend, 1);
                float3 p = i.positionMS / _Tiling;
                float3 s = n < 0 ? -1 : 1;

                float2 uvX = p.zy; uvX.x *= s.x;
                float2 uvY = p.xz; uvY.x *= s.y;
                float2 uvZ = p.xy; uvZ.x *= -s.z;

                half3 albedo =
                    SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvX).rgb * blend.x +
                    SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvY).rgb * blend.y +
                    SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvZ).rgb * blend.z;

                half rough =
                    SAMPLE_TEXTURE2D(_RoughMap, sampler_RoughMap, uvX).r * blend.x +
                    SAMPLE_TEXTURE2D(_RoughMap, sampler_RoughMap, uvY).r * blend.y +
                    SAMPLE_TEXTURE2D(_RoughMap, sampler_RoughMap, uvZ).r * blend.z;

                half3 tX = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvX), _BumpScale);
                half3 tY = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvY), _BumpScale);
                half3 tZ = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvZ), _BumpScale);
                tX.x *= s.x;
                tY.x *= s.y;
                tZ.x *= -s.z;
                tX = half3(tX.xy + n.zy, abs(tX.z) * n.x);
                tY = half3(tY.xy + n.xz, abs(tY.z) * n.y);
                tZ = half3(tZ.xy + n.xy, abs(tZ.z) * n.z);
                float3 nOS = normalize(tX.zyx * blend.x + tY.xzy * blend.y + tZ.xyz * blend.z);
                float3 nWS = normalize(TransformObjectToWorldNormal(nOS));

                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.positionCS = i.positionCS;
                input.normalWS = nWS;
                input.viewDirectionWS = SafeNormalize(GetWorldSpaceViewDir(i.positionWS));
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                input.fogCoord = fogFactor;
                input.bakedGI = SampleSH(nWS);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surf = (SurfaceData)0;
                surf.albedo = albedo * _BaseColor.rgb;
                surf.metallic = _Metallic;
                surf.smoothness = saturate((1 - rough) * _Smoothness);
                surf.occlusion = 1;
                surf.emission = _EmissionColor.rgb;
                surf.alpha = 1;
                surf.normalTS = half3(0, 0, 1);

                half4 color = UniversalFragmentPBR(input, surf);
                color.rgb = MixFog(color.rgb, fogFactor);
                return half4(color.rgb, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}

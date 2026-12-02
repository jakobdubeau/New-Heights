Shader "NewHeights/Sky"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Panorama (HDR)", 2D) = "grey" {}
        _Exposure("Exposure", Range(0, 8)) = 1
        _GroundColor("Ground Fog Color", Color) = (0.75, 0.8, 0.85, 1)
        _HorizonBlend("Horizon Blend", Range(1, 200)) = 25
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            half _Exposure;
            half4 _GroundColor;
            half _HorizonBlend;

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            half3 Panorama(float3 d)
            {
                float latitude = acos(clamp(d.y, -1, 1));
                float longitude = atan2(d.z, d.x);
                float2 uv = float2(0.5, 1.0) - float2(longitude, latitude) * float2(0.5 / PI, 1.0 / PI);
                return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).rgb * _Exposure;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.dir);
                half3 sky = Panorama(float3(d.x, max(d.y, 0.002), d.z));
                half below = saturate(-d.y * _HorizonBlend + 0.15);
                half3 col = lerp(sky, _GroundColor.rgb, below);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}

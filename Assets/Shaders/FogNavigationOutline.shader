Shader "PolarityShift/FogNavigationOutline"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "SelectedSurfaceData"
            Cull Back
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SurfaceVertex
            #pragma fragment SurfaceFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float eyeDepth : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Records the deformed mesh position and its world-space normal.
            Varyings SurfaceVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(world);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.eyeDepth = -TransformWorldToView(world).z;
                return output;
            }

            // Packs surface direction and eye depth for geometric edge detection.
            half4 SurfaceFragment(Varyings input) : SV_Target
            {
                return half4(normalize(input.normalWS) * 0.5 + 0.5, input.eyeDepth);
            }
            ENDHLSL
        }
        Pass
        {
            Name "OutlineOverlay"
            Cull Off
            ZWrite Off
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment OutlineFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float4 _FogPlayer;
            float4 _FogSettings;
            half4 _FogColour;

            // Fetches a selected surface sample without filtering across its boundary.
            float4 ReadSurface(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, uv, 0);
            }

            // Detects silhouettes, sharp normal changes and substantial depth discontinuities.
            float EdgeDifference(float4 centre, float4 neighbour, float depthThreshold)
            {
                if (neighbour.a <= 0.0001) return 1.0;
                float3 a = normalize(centre.rgb * 2.0 - 1.0);
                float3 b = normalize(neighbour.rgb * 2.0 - 1.0);
                float normalEdge = step(0.18, 1.0 - dot(a, b));
                float depthEdge = step(depthThreshold, abs(centre.a - neighbour.a));
                return max(normalEdge, depthEdge);
            }

            // Draws local inner edges over particles while leaving mesh interiors unchanged.
            half4 OutlineFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float4 centre = ReadSurface(uv);
                if (centre.a <= 0.0001) return half4(0, 0, 0, 0);
                float2 delta = _BlitTexture_TexelSize.xy * _FogSettings.z;
                float threshold = max(0.1, fwidth(centre.a) * 3.0);
                float edge = EdgeDifference(centre, ReadSurface(uv + float2(delta.x, 0)), threshold);
                edge = max(edge, EdgeDifference(centre, ReadSurface(uv - float2(delta.x, 0)), threshold));
                edge = max(edge, EdgeDifference(centre, ReadSurface(uv + float2(0, delta.y)), threshold));
                edge = max(edge, EdgeDifference(centre, ReadSurface(uv - float2(0, delta.y)), threshold));

                // World reconstruction works with both perspective and orthographic cameras.
                float depth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, depth);
                #endif
                float3 world = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                float distanceToPlayer = distance(world.xz, _FogPlayer.xz);
                float proximity = 1.0 - smoothstep(
                    max(0.0, _FogSettings.x - _FogSettings.y), _FogSettings.x, distanceToPlayer);
                float alpha = edge * proximity * _FogSettings.w * _FogColour.a;
                return half4(_FogColour.rgb, alpha);
            }
            ENDHLSL
        }
    }
}

Shader "Nightmare Teddy/Combat Ground Ripple"
{
    Properties
    {
        [PerRendererData] _MainTex ("Ring Mask", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D_X(_CameraSortingLayerTexture);

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                Varyings output;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(UnityFlipSprite(input.positionOS, unity_SpriteProps.xy));
                output.uv = input.uv;
                output.color = input.color * unity_SpriteColor;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half ring = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                float2 direction = normalize(input.uv - 0.5 + 0.0001);
                float2 pixels = GetScaledScreenParams().xy;
                float2 screenUV = (floor(input.positionCS.xy) + 0.5 + round(direction * 3.0)) / pixels;
                half3 floorColor = SAMPLE_TEXTURE2D_X(_CameraSortingLayerTexture, sampler_PointClamp, saturate(screenUV)).rgb;
                return half4(lerp(floorColor, input.color.rgb, 0.46h), ring * input.color.a);
            }
            ENDHLSL
        }
    }
}

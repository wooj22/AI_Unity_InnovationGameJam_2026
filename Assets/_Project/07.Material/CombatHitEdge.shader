Shader "Nightmare Teddy/Combat Hit Edge"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [PerRendererData] _HitSide ("Impact Side", Vector) = (1, 0, 0, 0)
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
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                float4 _HitSide;
            CBUFFER_END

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
                float2 texel = _MainTex_TexelSize.xy * _HitSide.xy;
                half center = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                half one = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + texel).a;
                half two = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + texel * 2.0).a;
                half edge = saturate(center - one);
                half fringe = saturate(min(center, one) - two) * 0.65h;
                half3 color = lerp(half3(0.92h, 0.42h, 0.71h), input.color.rgb, edge);
                return half4(color, max(edge, fringe * _HitSide.z) * input.color.a);
            }
            ENDHLSL
        }
    }
}

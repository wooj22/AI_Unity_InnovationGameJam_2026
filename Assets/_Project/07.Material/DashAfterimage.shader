Shader "Nightmare Teddy/Dash Afterimage"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [PerRendererData] _Progress ("Fade Progress", Range(0, 1)) = 0
        _FreshTint ("Start Tint", Color) = (0.96, 0.72, 1, 1)
        _FadingTint ("End Tint", Color) = (0.48, 0.25, 0.82, 1)
        _Opacity ("Opacity", Range(0, 1)) = 0.72
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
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
                half4 _FreshTint;
                half4 _FadingTint;
                half _Opacity;
                half _Progress;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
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
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                float2 texel = _MainTex_TexelSize.xy;
                half border = min(
                    min(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(texel.x, 0)).a,
                        SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv - float2(texel.x, 0)).a),
                    min(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(0, texel.y)).a,
                        SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv - float2(0, texel.y)).a));
                half edge = saturate(sprite.a - border);
                half fade = 1 - saturate(_Progress);
                half3 tint = lerp(_FreshTint.rgb, _FadingTint.rgb, _Progress);
                half luminance = dot(sprite.rgb, half3(0.299, 0.587, 0.114));
                half3 color = tint * lerp(0.45h, 0.95h, luminance);
                color = lerp(color, _FreshTint.rgb, edge * 0.75h);
                return half4(color, sprite.a * _Opacity * fade * lerp(0.58h, 1.0h, edge));
            }
            ENDHLSL
        }
    }
}

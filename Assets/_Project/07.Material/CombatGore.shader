Shader "Nightmare Teddy/Combat Gore"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _GoreControl ("Mode, Progress, Style, Pulse", Vector) = (0, 0, 0, 0)
        [PerRendererData] _Wound ("Impact Point and Direction", Vector) = (0.5, 0.5, 1, 0)
        [PerRendererData] _SpriteRect ("Sprite Local Rectangle", Vector) = (0, 0, 1, 1)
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
            CBUFFER_START(UnityPerMaterial)
                float4 _GoreControl, _Wound, _SpriteRect;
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
                float2 local : TEXCOORD1;
                float2 spritePosition : TEXCOORD2;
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
                output.local = (input.positionOS.xy - _SpriteRect.xy) * _SpriteRect.zw;
                output.spritePosition = input.positionOS.xy;
                output.color = input.color * unity_SpriteColor;
                return output;
            }

            float Hash(float2 cell)
            {
                return frac(sin(dot(cell, float2(17.31, 91.73))) * 43758.5453);
            }

            float BloodBlot(float2 p, float2 center, float2 radius, float edge)
            {
                float2 delta = p - center;
                delta.x += delta.y * 0.43;
                return 1.0 - smoothstep(0.58, 1.0, length(delta / radius) + edge);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 sampleColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 sprite = sampleColor * input.color;
                float mode = _GoreControl.x;
                float phase = saturate(_GoreControl.y);
                float style = _GoreControl.z;
                float2 cell = floor(input.local * float2(42, 54));
                float2 p = (cell + 0.5) / float2(42, 54);
                float noise = Hash(cell);
                if (mode < 1.5)
                {
                    float2 offset = p - _Wound.xy;
                    float2 axis = normalize(_Wound.zw + float2(0.0001, 0));
                    float along = dot(offset, axis);
                    float across = dot(offset, float2(-axis.y, axis.x));
                    float weapon = fmod(style, 4.0);
                    float narrow = weapon < 0.5 ? 1.6 : weapon < 1.5 ? 2.35 : weapon < 2.5 ? 1.0 : 0.9;
                    float distance = length(float2(along * (weapon > 2.5 ? 0.92 : 0.67), across * narrow));
                    float edge = distance + (noise - 0.5) * 0.115 - lerp(-0.14, 1.62, phase);
                    clip(edge + 0.045);
                    half3 bloody = lerp(half3(0.18, 0.008, 0.009), half3(0.82, 0.035, 0.031), step(0.0, edge));
                    half frayed = step(0.7, noise) * step(0.023, edge);
                    half3 fiber = style > 11.5 ? half3(0.93, 0.68, 0.58) : half3(0.88, 0.49, 0.35);
                    return half4(lerp(lerp(bloody, fiber, frayed), sprite.rgb, step(0.083, edge)), sprite.a);
                }
                if (mode < 2.5)
                {
                    float tearLine = p.y - _Wound.y - (p.x - 0.5) * _Wound.z + (noise - 0.5) * 0.056;
                    clip(tearLine);
                    half3 torn = lerp(half3(0.48, 0.012, 0.013), half3(0.87, 0.08, 0.065), step(0.022, tearLine));
                    return half4(lerp(torn, sprite.rgb, smoothstep(0.04, 0.11, tearLine) * 0.92), sprite.a);
                }
                if (mode < 3.5)
                {
                    float direction = p.x * 0.78 + p.y * 0.22;
                    half wet = (1.0 - smoothstep(0.06, 0.55, phase));
                    half glint = saturate(1.0 - abs(direction - lerp(0.08, 0.92, phase * 3.8)) * 14.0);
                    glint *= wet * step(0.42, noise) * sampleColor.r;
                    half3 baseColor = lerp(half3(0.16, 0.009, 0.01), half3(0.55, 0.016, 0.018), wet * sampleColor.r);
                    half coverage = smoothstep(0.12, 0.31, sampleColor.a + noise * 0.11);
                    return half4(lerp(baseColor, half3(0.98, 0.13, 0.09), glint * 0.6), coverage * input.color.a);
                }
                if (mode > 4.5)
                {
                    // Sample in sprite units from the feet so trimmed animation frames keep the same marks.
                    float2 texel = floor(input.spritePosition * 56.0);
                    float2 surface = (texel + 0.5) / 56.0;
                    float rough = (Hash(texel) - 0.5) * 0.24 + sin(surface.y * 73.0) * 0.07;
                    float stain = BloodBlot(surface, float2(-0.22, 0.92), float2(0.20, 0.24), rough);
                    stain = max(stain, BloodBlot(surface, float2(-0.28, 0.67), float2(0.055, 0.20), rough));
                    stain = max(stain, BloodBlot(surface, float2(-0.03, 0.69), float2(0.043, 0.062), rough));
                    float later = BloodBlot(surface, float2(0.20, 0.85), float2(0.25, 0.27), rough);
                    later = max(later, BloodBlot(surface, float2(0.27, 0.57), float2(0.075, 0.24), rough));
                    later = max(later, BloodBlot(surface, float2(0.02, 1.12), float2(0.10, 0.08), rough));
                    stain = max(stain, later * smoothstep(0.5, 1.0, phase));
                    half lighting = dot(sprite.rgb, half3(0.299, 0.587, 0.114));
                    half3 blood = half3(0.25, 0.025, 0.044) * (0.55 + lighting * 0.75);
                    return half4(blood, sprite.a * stain * lerp(0.66, 0.87, phase));
                }

                float run = p.y - 0.36;
                float split = 0.50 + sin(p.y * 33.0) * 0.045 + sin(p.y * 77.0) * 0.016;
                float branch = split + (p.y - 0.54) * 0.78;
                float distanceToCrack = min(abs(p.x - split), abs(p.x - branch) + step(p.y, 0.54));
                float lengthMask = step(abs(run), lerp(0.17, 0.64, phase));
                half crack = (1.0 - smoothstep(0.022, 0.067, distanceToCrack)) * lengthMask;
                half center = (1.0 - smoothstep(0.006, 0.032, distanceToCrack)) * lengthMask;
                half3 inside = lerp(half3(0.13, 0.019, 0.23), half3(0.83, 0.28, 1.0), _GoreControl.w);
                half3 seam = lerp(half3(0.17, 0.01, 0.09), inside, center);
                return half4(seam, sprite.a * crack);
            }
            ENDHLSL
        }
    }
}

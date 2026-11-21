Shader "MiniGolf/Texto marcador con profundidad"
{
    Properties
    {
        _MainTex ("Atlas de letras", 2D) = "white" {}
        _Color ("Color", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "Texto del marcador"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 2.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                float2 localPosition : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                output.color = input.color;
                output.localPosition = input.positionOS.xy;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half atlasAlpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                float2 grainCell = floor(input.localPosition * 170.0);
                half grain = frac(sin(dot(grainCell, float2(127.1, 311.7))) * 43758.5453);
                half tarnish = smoothstep(0.72h, 0.96h, grain) * 0.19h;
                half sheen = 0.82h + 0.18h * saturate(sin(input.localPosition.y * 32.0 +
                    input.localPosition.x * 6.0) * 0.5 + 0.5);
                half3 agedBrass = input.color.rgb * _Color.rgb * (sheen - tarnish);
                return half4(agedBrass,
                             input.color.a * _Color.a * atlasAlpha);
            }
            ENDHLSL
        }
    }
}

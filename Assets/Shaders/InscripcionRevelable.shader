Shader "Espejo/InscripcionRevelable"
{
    Properties
    {
        _BaseMap ("Inscripcion PNG transparente (07:15)", 2D) = "white" {}
        _Tinta ("Tinta envejecida (alpha = opacidad)", Color) = (0.75, 0.73, 0.66, 0.58)
        [HideInInspector] _RevealCenter ("Centro de la linterna", Vector) = (0, 0, 0, 0)
        [HideInInspector] _RevealRadius ("Radio", Float) = 0.19
        [HideInInspector] _RevealSoftness ("Borde", Float) = 0.065
        [HideInInspector] _RevealIntensity ("Intensidad", Float) = 0
        [HideInInspector] _RevealFull ("Revelar todo", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "Inscripcion"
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

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _Tinta;
                float4 _RevealCenter;
                float _RevealRadius;
                float _RevealSoftness;
                float _RevealIntensity;
                float _RevealFull;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Varyings Vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
                OUT.uv = IN.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                return OUT;
            }

            half4 Frag(Varyings IN) : SV_Target
            {
                half4 trazo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);

                // Mascarilla suave en coordenadas del mundo, centrada en el hit de la linterna.
                float distancia = distance(IN.positionWS, _RevealCenter.xyz);
                float radio = max(_RevealRadius, 0.01);
                float suavidad = clamp(_RevealSoftness, 0.001, radio * 0.95);
                float circulo = 1.0 - smoothstep(radio - suavidad, radio, distancia);
                float mascara = lerp(circulo, 1.0, saturate(_RevealFull));

                // Pequena variacion en la opacidad para evitar la apariencia de texto digital.
                float2 celda = floor(IN.uv * 240.0);
                float grano = frac(sin(dot(celda, float2(12.9898, 78.233))) * 43758.5453);
                float desgaste = lerp(0.78, 1.0, grano);

                half alpha = trazo.a * _Tinta.a * desgaste * saturate(mascara) * saturate(_RevealIntensity);
                return half4(trazo.rgb * _Tinta.rgb, alpha);
            }
            ENDHLSL
        }
    }
}

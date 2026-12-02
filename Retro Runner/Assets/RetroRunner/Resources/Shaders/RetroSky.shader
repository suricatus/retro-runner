// Céu do Retro Runner (skybox): gradiente, sol com halo, lua, estrelas e montanhas low-poly
// no horizonte. Sem textura: tudo sai de parâmetros que WorldEnvironment ajusta a cada
// horário e cenário. Fica em Resources para ir sempre no build.
Shader "RetroRunner/Sky"
{
    Properties
    {
        _TopColor ("Topo", Color) = (0.17, 0.06, 0.33, 1)
        _HorizonColor ("Horizonte", Color) = (1, 0.42, 0.36, 1)
        _FogColor ("Névoa e chão", Color) = (0.42, 0.15, 0.36, 1)
        _SunDir ("Direção do sol", Vector) = (0, 0.06, 1, 0)
        _SunColor ("Sol", Color) = (1, 0.55, 0.3, 1)
        _SunSize ("Tamanho do sol", Float) = 0.16
        _SunStripes ("Listras no sol", Float) = 0
        _MoonDir ("Direção da lua", Vector) = (-0.5, 0.4, 0.8, 0)
        _Moon ("Brilho da lua", Float) = 0
        _Stars ("Estrelas", Float) = 0
        _MountainHeight ("Altura das montanhas", Float) = 0
        _MountainColor ("Montanhas perto", Color) = (0.1, 0.05, 0.15, 1)
        _MountainFarColor ("Montanhas longe", Color) = (0.2, 0.1, 0.25, 1)
        [HDR] _MountainRim ("Contorno neon", Color) = (0, 0, 0, 0)
        _MountainSides ("Lados (esquerdo, direito)", Vector) = (1, 1, 0, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _TopColor;
                float4 _HorizonColor;
                float4 _FogColor;
                float4 _SunDir;
                float4 _SunColor;
                float _SunSize;
                float _SunStripes;
                float4 _MoonDir;
                float _Moon;
                float _Stars;
                float _MountainHeight;
                float4 _MountainColor;
                float4 _MountainFarColor;
                float4 _MountainRim;
                float4 _MountainSides;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            float Hash11(float n)
            {
                return frac(sin(n * 127.1) * 43758.5453);
            }

            float Hash31(float3 p)
            {
                return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453);
            }

            // Cumes ligados por retas entre alturas sorteadas: silhueta low-poly que dá a volta.
            float Ridge(float u, float count, float seed)
            {
                float x = u * count;
                float i = floor(x);
                float a = Hash11(fmod(i, count) + seed);
                float b = Hash11(fmod(i + 1.0, count) + seed);
                return lerp(a, b, frac(x));
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.direction);
                float e = dir.y;

                // Gradiente: névoa abaixo do horizonte, horizonte, topo.
                float3 sky = lerp(_HorizonColor.rgb, _TopColor.rgb, saturate(pow(saturate(e) * 2.2, 0.7)));
                float3 color = lerp(_FogColor.rgb, sky, smoothstep(-0.01, 0.05, e));

                // Estrelas: células de uma grade em volta da câmera, poucas acesas.
                if (_Stars > 0.001 && e > 0.0)
                {
                    float3 p = dir * 150.0;
                    float h = Hash31(floor(p));
                    float3 f = frac(p) - 0.5;
                    float star = step(0.992, h) * smoothstep(0.16, 0.0, length(f));
                    float twinkle = 0.65 + 0.35 * sin(_Time.y * (2.0 + h * 3.0) + h * 80.0);
                    color += star * twinkle * _Stars * saturate(e * 5.0);
                }

                // Sol, com halo. Some abaixo do horizonte.
                float3 sunDir = normalize(_SunDir.xyz);
                float sunDist = distance(dir, sunDir);
                float size = max(_SunSize, 0.01);
                float sunMask = smoothstep(size, size * 0.94, sunDist) * step(0.0, e);
                if (_SunStripes > 0.5)
                {
                    // Listras na metade de baixo, cada vez mais grossas (sol "synthwave").
                    float v = (e - sunDir.y) / size;
                    float gap = saturate(-v) * 0.6;
                    sunMask *= step(gap, frac(v * 5.0));
                }
                float halo = exp(-sunDist * 0.84 / size) * 0.35 * step(-0.02, e) * saturate(sunDir.y * 6.0 + 0.6);
                color += _SunColor.rgb * halo;
                color = lerp(color, _SunColor.rgb * 1.6, sunMask);

                // Lua
                if (_Moon > 0.001)
                {
                    float3 moonDir = normalize(_MoonDir.xyz);
                    float moonDist = distance(dir, moonDir);
                    float moonMask = smoothstep(0.045, 0.042, moonDist) * step(0.0, e);
                    color += float3(0.5, 0.55, 0.8) * exp(-moonDist * 18.0) * 0.25 * _Moon;
                    color = lerp(color, float3(0.92, 0.94, 1.0) * 1.3, moonMask * _Moon);
                }

                // Montanhas em duas camadas; a de longe se mistura com o horizonte.
                if (_MountainHeight > 0.0001)
                {
                    float u = atan2(dir.x, dir.z) / (2.0 * PI) + 0.5;
                    float side = lerp(_MountainSides.x, _MountainSides.y, step(0.0, dir.x));
                    float farRidge = (0.35 + 0.65 * Ridge(u, 23.0, 3.1)) * _MountainHeight * side;
                    float nearRidge = (0.15 + 0.6 * Ridge(u, 57.0, 9.7)) * _MountainHeight * 0.75 * side;
                    if (e < farRidge && e > -0.02)
                        color = _MountainFarColor.rgb;
                    if (e < nearRidge && e > -0.02)
                        color = _MountainColor.rgb;

                    float top = max(farRidge, nearRidge);
                    float rim = smoothstep(0.004, 0.0, abs(e - top)) * step(0.0005, top);
                    color += _MountainRim.rgb * rim;
                }

                return float4(color, 1.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}

// Agua del lago y de la fuente.
// Dos capas de ondas (normal map generado por código) que se desplazan en direcciones distintas,
// Fresnel: mirando hacia abajo se ve el fondo; en ángulo rasante el agua refleja el cielo
// (la reflexión sale del cielo o de la sonda de reflejo más cercana, con la iluminación Standard).
// Las UV salen de la posición en el mundo, así que da igual la malla o la escala del objeto.
Shader "GolfClub/Agua"
{
    Properties
    {
        _ShallowColor ("Color poco profundo", Color) = (0.16, 0.3, 0.27, 1)
        _DeepColor ("Color profundo", Color) = (0.04, 0.12, 0.14, 1)
        _WaveTex ("Ondas (normal en RGB)", 2D) = "bump" {}
        _WaveScale ("Metros por repeticion", Float) = 6
        _WaveStrength ("Fuerza de las ondas", Range(0, 2)) = 0.6
        _WaveSpeed ("Velocidad", Float) = 0.04
        _MinAlpha ("Transparencia mirando abajo", Range(0, 1)) = 0.55
        _Glossiness ("Smoothness", Range(0, 1)) = 0.95
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 300
        ZWrite Off

        CGPROGRAM
        #pragma surface surf Standard alpha:premul vertex:vert
        #pragma target 3.0

        sampler2D _WaveTex;
        fixed4 _ShallowColor, _DeepColor;
        float _WaveScale, _WaveStrength, _WaveSpeed;
        half _MinAlpha, _Glossiness;

        struct Input
        {
            float3 worldPos;
            float3 viewDir;
        };

        void vert(inout appdata_full v)
        {
            // Normal y tangente fijas hacia arriba: así la normal de las ondas está en el plano XZ del mundo
            v.normal = float3(0, 1, 0);
            v.tangent = float4(1, 0, 0, -1);
        }

        half3 Wave(float2 uv)
        {
            return tex2D(_WaveTex, uv).rgb * 2 - 1;
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 p = IN.worldPos.xz / _WaveScale;
            float t = _Time.y * _WaveSpeed;
            half3 a = Wave(p + float2(t, t * 0.6));
            half3 b = Wave(p * 1.7 + float2(-t * 0.8, t * 1.1) + 0.37);
            half3 n = normalize(half3((a.xy + b.xy) * _WaveStrength, 1));
            o.Normal = n;

            // viewDir está en espacio tangente (z = arriba)
            half facing = saturate(dot(normalize(IN.viewDir), half3(0, 0, 1)));
            half fresnel = pow(1 - facing, 4);

            o.Albedo = lerp(_ShallowColor.rgb, _DeepColor.rgb, 1 - facing);
            o.Metallic = 0;
            o.Smoothness = _Glossiness;
            o.Alpha = lerp(_MinAlpha, 1, saturate(fresnel * 1.4 + (1 - facing) * 0.3));
        }
        ENDCG
    }
    FallBack "Transparent/Diffuse"
}

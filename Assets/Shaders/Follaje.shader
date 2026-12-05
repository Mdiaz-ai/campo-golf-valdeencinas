// Hojas de los árboles: tarjetas con recorte alfa, sin culling (se ven por las dos caras),
// iluminación "envolvente" con algo de luz a contraluz y un balanceo suave con el viento.
// Las normales de la malla apuntan hacia fuera de la copa (las pone el generador de árboles),
// así la copa se ilumina como un volumen y no como un montón de planos sueltos.
Shader "GolfClub/Follaje"
{
    Properties
    {
        _Color ("Tinte", Color) = (1,1,1,1)
        _MainTex ("Hojas (RGBA)", 2D) = "white" {}
        _Cutoff ("Recorte alfa", Range(0,1)) = 0.45
        _Wrap ("Luz envolvente", Range(0,1)) = 0.5
        _Translucency ("Contraluz", Range(0,1)) = 0.35
        _WindStrength ("Viento (m)", Float) = 0.06
        _WindSpeed ("Velocidad viento", Float) = 1.3
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        Cull Off
        LOD 200

        CGPROGRAM
        #pragma surface surf Foliage vertex:vert alphatest:_Cutoff addshadow
        #pragma target 3.0
        #pragma multi_compile_instancing

        sampler2D _MainTex;
        fixed4 _Color;
        half _Wrap, _Translucency;
        float _WindStrength, _WindSpeed;

        struct Input
        {
            float2 uv_MainTex;
            fixed4 color : COLOR;   // rgb: variación de tono por racimo, a: cuánto se mueve
        };

        void vert(inout appdata_full v)
        {
            float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
            float t = _Time.y * _WindSpeed;
            float sway = sin(t + wp.x * 0.35 + wp.z * 0.21) + 0.5 * sin(t * 2.3 + wp.z * 0.9);
            float3 offset = float3(sway, 0.15 * sway, 0.6 * cos(t * 1.7 + wp.x * 0.4)) * _WindStrength * v.color.a;
            v.vertex.xyz += mul((float3x3)unity_WorldToObject, offset);
        }

        half4 LightingFoliage(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half ndl = dot(s.Normal, lightDir);
            half diff = saturate((ndl + _Wrap) / (1.0 + _Wrap));
            // Contraluz: cuando miras hacia el sol a través de la copa
            half back = saturate(dot(viewDir, -lightDir)) * saturate(-ndl + 0.3) * _Translucency;
            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * (diff + back) * atten;
            c.a = s.Alpha;
            return c;
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 tex = tex2D(_MainTex, IN.uv_MainTex);
            o.Albedo = tex.rgb * _Color.rgb * IN.color.rgb;
            o.Alpha = tex.a;
        }
        ENDCG
    }
    FallBack "Legacy Shaders/Transparent/Cutout/VertexLit"
}

// Postproceso propio (una sola pasada, funciona en WebGL):
// exposición -> tone mapping ACES (aprox. de Narkowicz) -> contraste, saturación y temperatura -> viñeta.
// La cámara renderiza en HDR, así el sol y el cielo no se "queman" en blanco plano.
Shader "Hidden/GolfClub/Etalonado"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            half _Exposure, _Contrast, _Saturation, _Vignette;
            half3 _Tint;

            half3 ACES(half3 x)
            {
                const half a = 2.51, b = 0.03, c = 2.43, d = 0.59, e = 0.14;
                return saturate((x * (a * x + b)) / (x * (c * x + d) + e));
            }

            half4 frag(v2f_img i) : SV_Target
            {
                half4 src = tex2D(_MainTex, i.uv);
                half3 col = src.rgb * _Exposure * _Tint;
                col = ACES(col);

                // Contraste alrededor del gris medio (en espacio lineal) y saturación
                half luma = dot(col, half3(0.2126, 0.7152, 0.0722));
                col = lerp(luma.xxx, col, _Saturation);
                col = saturate((col - 0.18) * _Contrast + 0.18);

                // Viñeta suave
                float2 d = i.uv - 0.5;
                d.x *= _ScreenParams.x / _ScreenParams.y;
                col *= 1.0 - _Vignette * smoothstep(0.35, 1.0, length(d) * 1.25);

                return half4(col, src.a);
            }
            ENDCG
        }
    }
}

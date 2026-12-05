// Shader Standard con proyección triplanar en espacio de objeto (escalado a metros).
// Los prefabs están hechos con primitivas de distintos tamaños: con las UV normales del cubo
// la textura se estira. Aquí la textura se repite cada _TileSize metros en cualquier pieza,
// y como va en espacio de objeto no "resbala" cuando una puerta o una taquilla se mueve.
Shader "GolfClub/Triplanar"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Intensidad normal", Float) = 1
        _TileSize ("Metros por repeticion", Float) = 2
        _Glossiness ("Smoothness", Range(0,1)) = 0.2
        _Metallic ("Metallic", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert addshadow
        #pragma target 3.0
        #pragma multi_compile_instancing
        #include "UnityStandardUtils.cginc"

        sampler2D _MainTex;
        sampler2D _BumpMap;
        half _BumpScale;
        float _TileSize;
        half _Glossiness;
        half _Metallic;

        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
        UNITY_INSTANCING_BUFFER_END(Props)

        struct Input
        {
            float3 objPos;      // posición en objeto, ya en metros
            float3 objNormal;
            float4 objTangent;
        };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 scale = float3(length(unity_ObjectToWorld._m00_m10_m20),
                                  length(unity_ObjectToWorld._m01_m11_m21),
                                  length(unity_ObjectToWorld._m02_m12_m22));
            o.objPos = v.vertex.xyz * scale;
            o.objNormal = v.normal;
            o.objTangent = v.tangent;
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 n = normalize(IN.objNormal);
            float3 blend = pow(abs(n), 4.0);
            blend /= max(dot(blend, 1.0), 1e-4);

            float3 p = IN.objPos / _TileSize;
            float2 uvX = p.zy, uvY = p.xz, uvZ = p.xy;

            fixed4 col = tex2D(_MainTex, uvX) * blend.x
                       + tex2D(_MainTex, uvY) * blend.y
                       + tex2D(_MainTex, uvZ) * blend.z;
            fixed4 tint = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
            o.Albedo = col.rgb * tint.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = 1;

            // Normales triplanares (mezcla "whiteout") en espacio de objeto...
            half3 tX = UnpackScaleNormal(tex2D(_BumpMap, uvX), _BumpScale);
            half3 tY = UnpackScaleNormal(tex2D(_BumpMap, uvY), _BumpScale);
            half3 tZ = UnpackScaleNormal(tex2D(_BumpMap, uvZ), _BumpScale);
            tX = half3(tX.xy + n.zy, abs(tX.z) * n.x);
            tY = half3(tY.xy + n.xz, abs(tY.z) * n.y);
            tZ = half3(tZ.xy + n.xy, abs(tZ.z) * n.z);
            float3 nObj = normalize(tX.zyx * blend.x + tY.xzy * blend.y + tZ.xyz * blend.z);

            // ...y de ahí al espacio tangente que espera la función de superficie.
            float3 t = normalize(IN.objTangent.xyz);
            float3 b = cross(n, t) * IN.objTangent.w;
            o.Normal = normalize(float3(dot(nObj, t), dot(nObj, b), dot(nObj, n)));
        }
        ENDCG
    }
    FallBack "Standard"
}

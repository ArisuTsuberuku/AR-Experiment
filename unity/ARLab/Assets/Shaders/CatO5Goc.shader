// Cắt 1 ô từ video lưới 5 góc (3x2) để phát trên RenderTexture hoặc áp trực tiếp lên tấm màn chiếu 3D ("Ghép AR").
Shader "ARLab/CatO5Goc"
{
    Properties
    {
        _MainTex ("Video lưới 3x2", 2D) = "black" {}
        _TileRect ("Vùng ô (uMin, vMin, uSize, vSize)", Vector) = (0, 0.5, 0.3333333, 0.5)
        _Alpha ("Độ mờ", Range(0, 1)) = 1.0
        // 4 = LessEqual (bị mô hình 3D che như vật thật); 8 = Always (video luôn vẽ đè lên mô hình 3D).
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "CatO5Goc"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest [_ZTest]
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _TileRect;
                half _Alpha;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                float2 baseUv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.uv = _TileRect.xy + baseUv * _TileRect.zw;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                return half4(c.rgb, _Alpha);
            }
            ENDHLSL
        }
    }
}

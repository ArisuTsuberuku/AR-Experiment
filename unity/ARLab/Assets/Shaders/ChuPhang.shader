// Màu phẳng, không chiếu sáng, có che khuất theo chiều sâu: vòng phương hướng và chữ nằm trên mặt bàn.
// Màu = _Color × màu đỉnh (TextMesh.color, LineRenderer.startColor). _MainTex chỉ lấy kênh alpha (texture chữ của Font động là Alpha8); để trống thì là màu đặc.
// Không dùng "GUI/Text Shader" của TextMesh vì nó luôn vẽ đè lên mô hình.
Shader "ARLab/ChuPhang"
{
    Properties
    {
        _MainTex ("Chữ (alpha)", 2D) = "white" {}
        _Color ("Màu", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "ChuPhang"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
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
                half4 _Color;
            CBUFFER_END

            struct VaoDinh { float4 viTri : POSITION; float2 uv : TEXCOORD0; half4 mau : COLOR; };
            struct RaDinh { float4 viTriCS : SV_POSITION; float2 uv : TEXCOORD0; half4 mau : COLOR; };

            RaDinh vert(VaoDinh i)
            {
                RaDinh o;
                o.viTriCS = TransformObjectToHClip(i.viTri.xyz);
                o.uv = TRANSFORM_TEX(i.uv, _MainTex);
                o.mau = i.mau * _Color;
                return o;
            }

            half4 frag(RaDinh i) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a;
                return half4(i.mau.rgb, i.mau.a * a);
            }
            ENDHLSL
        }
    }
}

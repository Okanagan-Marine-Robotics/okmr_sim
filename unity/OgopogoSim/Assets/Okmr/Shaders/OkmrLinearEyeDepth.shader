Shader "Hidden/Okmr/LinearEyeDepth"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                float eyeDepth : TEXCOORD0;
            };

            v2f vert(appdata input)
            {
                v2f output;
                output.position = UnityObjectToClipPos(input.vertex);
                float3 viewPosition = UnityObjectToViewPos(input.vertex);
                output.eyeDepth = -viewPosition.z;
                return output;
            }

            float4 frag(v2f input) : SV_Target
            {
                return float4(input.eyeDepth, 0.0, 0.0, 1.0);
            }
            ENDCG
        }
    }
}

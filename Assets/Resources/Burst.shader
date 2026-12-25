Shader "TrainingTrack/ParticleBurst"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            struct ParticleVertex
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct FragmentData
            {
                float4 position : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            FragmentData Vert(ParticleVertex input)
            {
                FragmentData output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            fixed4 Frag(FragmentData input) : SV_Target
            {
                fixed4 color = input.color;
                color.a *= 1.0 - smoothstep(.18, .5, length(input.uv - .5));
                return color;
            }
            ENDCG
        }
    }
}

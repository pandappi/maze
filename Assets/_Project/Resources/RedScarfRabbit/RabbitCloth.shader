Shader "Polarity/Painted Rabbit"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Vertex { float4 position : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct Fragment { float4 position : SV_POSITION; half3 normal : TEXCOORD0; half3 color : COLOR; };

            Fragment vert(Vertex input)
            {
                Fragment output;
                output.position = UnityObjectToClipPos(input.position);
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.color = input.color.rgb;
                return output;
            }

            fixed4 frag(Fragment input) : SV_Target
            {
                half3 normal = normalize(input.normal);
                half diffuse = dot(normal, normalize(half3(-0.36, 0.80, 0.48)));
                half key = smoothstep(-0.22, 0.12, diffuse);
                half sky = saturate(normal.y * 0.5 + 0.5);
                half3 shade = lerp(half3(0.73, 0.67, 0.70), half3(0.97, 0.96, 0.92), key);
                half3 color = input.color * (shade + 0.045 * sky);
                #ifndef UNITY_COLORSPACE_GAMMA
                    color = GammaToLinearSpace(color);
                #endif
                return fixed4(color, 1);
            }
            ENDCG
        }
    }
}

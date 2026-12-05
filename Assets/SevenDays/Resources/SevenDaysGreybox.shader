Shader "SevenDays/Greybox"
{
    Properties { _Color ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            float4 _Color, _SDTint, _SDLightPos, _SDLightDir;
            float _SDAmbient, _SDTorch;
            struct input { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 clip : SV_POSITION; float3 pos : TEXCOORD0; float3 n : TEXCOORD1; };
            v2f vert(input v)
            {
                v2f o; o.clip = UnityObjectToClipPos(v.vertex);
                o.pos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float3 beam = i.pos - _SDLightPos.xyz;
                float dist = max(length(beam), .01);
                float cone = smoothstep(.91, .99, dot(beam / dist, _SDLightDir.xyz));
                float side = .69 + .31*saturate(dot(normalize(i.n),normalize(float3(.35,.9,-.34))));
                float torch = _SDTorch * cone * saturate(1 - dist/12);
                float3 shade = _SDTint.rgb * (_SDAmbient * side) + torch * float3(1,.88,.68);
                return float4(_Color.rgb * shade,1);
            }
            ENDCG
        }
    }
    Fallback Off
}

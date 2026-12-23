// Durchscheinend: geplante Gebäude, Vorschau beim Platzieren, Schatten und Wasserlinien.
Shader "Errlings/Ghost"
{
    Properties { _Tint ("Tint", Color) = (0.7,0.8,1,0.35) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            fixed4 _Tint;
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float3 world : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = v.color;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float dash = step(0.55, frac((i.world.x + i.world.y * 1.3 + i.world.z) * 5.0));
                fixed4 c = i.color * _Tint;
                c.a *= 0.75 + dash * 0.5;
                return c;
            }
            ENDCG
        }
    }
}

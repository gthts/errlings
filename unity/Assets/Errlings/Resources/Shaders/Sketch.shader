// Handzeichen-Stil: Pastellfarbe aus den Eckpunkten, Stufenlicht, Schraffur im Schatten, Tuschekontur.
Shader "Errlings/Sketch"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Outline ("Konturbreite", Float) = 0.025
        _Hatch ("Schraffurstärke", Range(0,1)) = 0.55
        _ClipHeight ("Schnitthöhe", Float) = 10000
        _Sway ("Wiegen im Wind", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }

        CGINCLUDE
        #include "UnityCG.cginc"
        float _Outline, _Hatch, _ClipHeight, _Sway;
        fixed4 _Tint;
        float _Night; // 0 = Tag, 1 = Nacht (global)
        float hash21(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
        float vnoise(float2 p)
        {
            float2 i = floor(p), f = frac(p);
            f = f * f * (3 - 2 * f);
            return lerp(lerp(hash21(i), hash21(i + float2(1,0)), f.x), lerp(hash21(i + float2(0,1)), hash21(i + 1), f.x), f.y);
        }
        // Bäume: je höher über dem Fuß, desto weiter der Ausschlag; jeder Baum hat seinen eigenen Takt.
        float3 sway(float3 w)
        {
            float3 root = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
            float h = max(0, w.y - root.y);
            float phase = dot(root.xz, float2(0.71, 1.13));
            float gust = 0.7 + 0.3 * sin(_Time.y * 0.37 + root.x * 0.2);
            w.xz += float2(sin(_Time.y * 1.6 + phase), 0.6 * sin(_Time.y * 1.15 + phase * 1.7)) * (h * h * _Sway * gust);
            return w;
        }
        // Leicht zittrige Striche entlang einer Richtung; blendet aus, wenn sie feiner als ein Pixel würden.
        float strokes(float3 w, float3 dir, float freq)
        {
            float t = dot(w, dir) * freq + vnoise(w.xz * 3.1 + w.y * 2.0) * 0.7;
            float aa = fwidth(dot(w, dir) * freq);
            float line_ = smoothstep(0.28 + aa, 0.28 - aa, abs(frac(t) - 0.5));
            line_ *= step(0.25, vnoise(w.xz * 1.7 + 11.0));
            return line_ * saturate(1.6 - aa * 3.0);
        }
        ENDCG

        Pass
        {
            Name "OUTLINE"
            Cull Front
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct appdata { float4 vertex : POSITION; float3 smooth : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 n = UnityObjectToWorldDir(v.smooth);
                float3 p = v.vertex.xyz;
                float wob = 0.3 + 1.5 * vnoise(p.xz * 8.0 + p.y * 6.0);
                w += n * _Outline * wob * step(0.001, dot(v.smooth, v.smooth));
                w = sway(w);
                o.world = w;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                clip(_ClipHeight - i.world.y);
                return fixed4(0.29, 0.23, 0.27, 1);
            }
            ENDCG
        }

        Pass
        {
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            // local: Modellkoordinaten, damit Striche und Körnung an bewegten Figuren haften
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float3 normal : TEXCOORD0; float3 world : TEXCOORD1; float3 local : TEXCOORD2; };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.world = sway(mul(unity_ObjectToWorld, v.vertex).xyz);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                o.local = v.vertex.xyz;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                clip(_ClipHeight - i.world.y);
                float3 n = normalize(i.normal);
                float light = dot(n, normalize(float3(-0.45, 0.8, -0.4)));
                float3 p = i.local;
                // Pinselauftrag: die Grenzen zwischen Licht und Schatten fransen aus.
                light += (vnoise(p.xz * 11.0 + p.y * 9.0) - 0.5) * 0.22;
                float3 col = i.color.rgb * _Tint.rgb;
                float shade = 0.82 + 0.13 * smoothstep(0.06, 0.18, light) + 0.11 * smoothstep(0.5, 0.62, light);
                col *= lerp(float3(shade, shade, shade), float3(shade * 0.96, shade * 0.93, shade * 1.04), saturate((0.55 - light) * 2));
                // wolkige Farbdichte wie beim Aquarell
                col *= 0.93 + 0.14 * vnoise(p.xy * 4.3 + p.z * 3.7);
                float3 ink = col * float3(0.66, 0.6, 0.72);
                float h = strokes(p, float3(0.7, 0.7, 0.2), 15.0) * 0.6 * (1 - smoothstep(0.35, 0.6, light));
                h = max(h, strokes(p, float3(-0.6, 0.55, 0.55), 15.0) * (1 - smoothstep(0.0, 0.2, light)));
                col = lerp(col, ink, h * _Hatch);
                // Papierkörnung
                col *= 0.965 + 0.07 * vnoise(p.xz * 30.0 + p.y * 23.0);
                // Nachts kühler und gedämpft, aber nie dunkel.
                col *= lerp(float3(1, 1, 1), float3(0.6, 0.65, 0.87), _Night);
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}

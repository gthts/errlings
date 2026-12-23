// Gemalter Boden: Die Geländearten kommen aus einer weichgezeichneten Feldkarte, die Grenzen werden je
// Bildpunkt berechnet. So entstehen geschwungene Ufer mit Tuschestrich statt Kacheln.
Shader "Errlings/Ground"
{
    Properties { _Field ("Geländefelder (Wasser, Sand, Wiese, Hügel)", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _Field;
            float _Night; // 0 = Tag, 1 = Nacht (global)
            float4 _Size; // Kartenbreite, -höhe in Feldern
            float4 _Grass, _Meadow, _Hill, _Sand, _Water, _Deep, _Ink, _White;

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.world = mul(unity_ObjectToWorld, vertex).xyz;
                return o;
            }

            float hash21(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1,0)), f.x), lerp(hash21(i + float2(0,1)), hash21(i + 1), f.x), f.y);
            }

            float segment(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a, ba = b - a;
                return length(pa - ba * saturate(dot(pa, ba) / dot(ba, ba)));
            }

            // Tuschelinie entlang der Höhenlinie v = 0.5; aa = Breite eines Bildpunkts im Feld.
            float contour(float v, float aa, float width)
            {
                return 1 - smoothstep(width, width + 1.5, abs(v - 0.5) / max(aa, 1e-4));
            }

            // Grasbüschel: drei gebogene Striche in zufällig besetzten Rasterzellen.
            float tuft(float2 p, float density, float aa)
            {
                float2 cell = floor(p / 0.55);
                if (hash21(cell + 3.7) > density) return 0;
                float2 q = p - (cell + 0.3 + 0.4 * float2(hash21(cell), hash21(cell + 9.1))) * 0.55;
                float d = min(segment(q, float2(-0.02, 0), float2(-0.07, 0.09)), segment(q, float2(0, 0), float2(0.005, 0.12)));
                d = min(d, segment(q, float2(0.02, 0), float2(0.075, 0.08)));
                return (1 - smoothstep(0.008, 0.008 + aa * 1.5, d)) * saturate(1.5 - aa * 40);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 w = i.world.xz;
                // Zittrige Hand: die Abfrage wird leicht verbogen.
                float2 bend = float2(vnoise(w * 1.9), vnoise(w * 1.9 + 17)) - 0.5;
                bend += 0.35 * (float2(vnoise(w * 6.5), vnoise(w * 6.5 + 5)) - 0.5);
                float2 p = w + bend * 0.42;
                float4 f = tex2D(_Field, p / _Size.xy);
                float water = f.r, beach = f.r + f.g, meadow = f.b, hill = f.a;
                float aaW = fwidth(water), aaB = fwidth(beach), aaM = fwidth(meadow), aaH = fwidth(hill);
                float px = length(fwidth(w)) * 0.7;

                float3 col = _Grass.rgb;
                col = lerp(col, _Meadow.rgb, smoothstep(0.5 - aaM, 0.5 + aaM, meadow));
                col = lerp(col, _Hill.rgb, smoothstep(0.5 - aaH, 0.5 + aaH, hill));
                float onSand = smoothstep(0.5 - aaB, 0.5 + aaB, beach);
                col = lerp(col, _Sand.rgb, onSand);

                // Aquarell: wolkige Farbdichte und dunklerer Pigmentrand an den Grenzen.
                col *= 0.93 + 0.14 * vnoise(w * 0.55) + 0.06 * vnoise(w * 2.3 + 4) - 0.03;
                float rim = max(max(1 - saturate(abs(meadow - 0.56) * 9), 1 - saturate(abs(hill - 0.56) * 9)), 1 - saturate(abs(beach - 0.56) * 9));
                col *= 1 - 0.09 * rim;

                float3 line_ = col * float3(0.62, 0.58, 0.62);
                float green = (1 - onSand) * (1 - step(0.5, hill));
                col = lerp(col, line_, tuft(w, step(0.5, meadow) > 0 ? 0.75 : 0.3, px) * green);
                // Blüten auf den Wiesen
                float2 fc = floor(w / 0.4);
                if (hash21(fc + 21) < 0.16 && meadow > 0.55 && onSand < 0.5)
                {
                    float d = length(w - (fc + 0.25 + 0.5 * float2(hash21(fc + 1), hash21(fc + 2))) * 0.4);
                    float3 petal = hash21(fc + 5) < 0.5 ? _White.rgb : float3(0.82, 0.72, 0.9);
                    col = lerp(col, petal, 1 - smoothstep(0.035, 0.035 + px, d));
                    col = lerp(col, float3(0.95, 0.8, 0.4), 1 - smoothstep(0.012, 0.012 + px, d));
                }
                // Hügel: geschwungene Schraffur
                float hatch = abs(frac((w.x + w.y) * 4.2 + vnoise(w * 1.6) * 1.8) - 0.5);
                col = lerp(col, line_, smoothstep(0.16, 0.06, hatch) * step(0.6, hill) * step(0.55, vnoise(w * 1.3 + 30)) * 0.6 * (1 - onSand));
                // Sandkörner
                col = lerp(col, line_, step(0.86, vnoise(w * 13)) * onSand * 0.35);

                // Grenzstriche zwischen den Arten
                float ink = max(contour(hill, aaH, 0.6), contour(beach, aaB, 0.6)) * (0.45 + 0.4 * vnoise(w * 3));
                ink = max(ink, contour(meadow, aaM, 0.3) * 0.3 * step(0.5, vnoise(w * 2.2 + 8)));
                col = lerp(col, _Ink.rgb, ink * 0.55);

                // Wasser
                float wet = smoothstep(0.5 - aaW, 0.5 + aaW, water);
                if (wet > 0)
                {
                    float3 sea = lerp(_Water.rgb, _Deep.rgb, saturate((water - 0.6) * 2.2 + vnoise(w * 0.5) - 0.3));
                    sea *= 0.95 + 0.1 * vnoise(w * 1.4 + 2);
                    // Uferschaum: zwei wandernde Ringe
                    float swell = sin(_Time.y * 1.4 + vnoise(w * 0.8) * 6) * 0.015;
                    float foam = 1 - smoothstep(0.012, 0.012 + aaW, abs(water - 0.6 - swell));
                    foam = max(foam, (1 - smoothstep(0.008, 0.008 + aaW, abs(water - 0.76 - swell))) * step(0.45, vnoise(w * 4)));
                    sea = lerp(sea, _White.rgb, foam * 0.9);
                    // Wellenstriche
                    float row = w.y * 1.9 + sin(w.x * 5 + _Time.y) * 0.09 + _Time.y * 0.06;
                    float stroke = step(0.62, vnoise(float2(w.x * 1.6 - _Time.y * 0.12, floor(row) * 7.3)));
                    float ripple = (1 - smoothstep(0.035, 0.035 + fwidth(row), abs(frac(row) - 0.5))) * stroke * step(0.86, water);
                    sea = lerp(sea, _White.rgb, ripple * 0.8);
                    col = lerp(col, sea, wet);
                }
                col = lerp(col, _Ink.rgb, contour(water, aaW, 0.9) * 0.75);

                // Papierkörnung
                col *= 0.96 + 0.08 * vnoise(w * 14);
                // Nachts kühler und gedämpft, aber nie dunkel.
                col *= lerp(float3(1, 1, 1), float3(0.6, 0.65, 0.87), _Night);
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}

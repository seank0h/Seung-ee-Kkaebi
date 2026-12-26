// Dokkaebi-bul, the ghost fire of Korean folklore. Bends a sphere into a flickering flame.
// The object itself never moves, so its touch volume stays where it is.
Shader "Seungee/Wisp"
{
    Properties
    {
        _CoreColor ("Core", Color) = (0.85,1,0.95,1)
        _Color ("Flame", Color) = (0.1,0.85,0.8,1)
        _EdgeColor ("Edge", Color) = (0.05,0.2,0.6,1)
        _Height ("Flame height", Range(0, 2)) = 1.15
        _Speed ("Flicker speed", Range(0, 4)) = 1.2
        _Size ("Size", Range(0.3, 1)) = 0.72
        _Seed ("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _CoreColor, _Color, _EdgeColor;
            float _Height, _Speed, _Size, _Seed;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 local : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 view : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float hash (float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float noise (float3 x)
            {
                float3 i = floor(x), f = frac(x);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(hash(i), hash(i + float3(1,0,0)), f.x), lerp(hash(i + float3(0,1,0)), hash(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(hash(i + float3(0,0,1)), hash(i + float3(1,0,1)), f.x), lerp(hash(i + float3(0,1,1)), hash(i + float3(1,1,1)), f.x), f.y), f.z);
            }

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float t = _Time.y * _Speed + _Seed;
                float3 p = v.vertex.xyz;
                float top = saturate(p.y + 0.5);          // 0 at the bottom, 1 at the tip
                float taper = top * top;
                p.xz *= 1 - 0.72 * pow(top, 1.6);
                p.y += taper * _Height * (0.85 + 0.15 * sin(t * 3.1));
                p.x += sin(t * 2.3 + top * 4) * 0.2 * taper;
                p.z += cos(t * 1.9 + top * 3) * 0.2 * taper;
                p += v.normal * (noise(p * 4 - float3(0, t * 2.2, 0)) - 0.5) * 0.14;
                p *= _Size;
                p.y += sin(t * 0.9) * 0.04 - 0.12;
                o.local = float3(v.vertex.x, top, v.vertex.z);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.view = WorldSpaceViewDir(float4(p, 1));
                o.pos = UnityObjectToClipPos(float4(p, 1));
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float t = _Time.y * _Speed + _Seed;
                float facing = saturate(dot(normalize(i.normal), normalize(i.view)));
                float lick = noise(i.local * float3(6, 4, 6) - float3(0, t * 2.6, 0)) * 0.65
                           + noise(i.local * float3(13, 8, 13) - float3(0, t * 4.4, 0)) * 0.35;
                float y = i.local.y;
                // Body: solid in the middle, dissolving towards the silhouette and more so towards the tip.
                float body = facing * 1.35 - y * y * 0.35 + (lick - 0.5) * (0.7 + 1.1 * y);
                float a = smoothstep(0.12, 0.75, body);
                float heat = saturate(body * 0.95 - y * 0.45);
                fixed3 c = lerp(_EdgeColor.rgb, _Color.rgb, smoothstep(0.05, 0.45, heat));
                c = lerp(c, _CoreColor.rgb, smoothstep(0.55, 1.0, heat));
                // A little additive light around the edge makes it glow.
                fixed3 glow = _Color.rgb * smoothstep(0.0, 0.5, facing) * (1 - a) * 0.35;
                return fixed4(c * a + glow, a * 0.95);
            }
            ENDCG
        }
    }
}
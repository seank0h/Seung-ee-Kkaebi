// Kkaebi as the mobile player sees it. The first pass fills depth only, so that the see-through ghost does not
// show its own inside.
Shader "Seungee/Kkaebi"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint (alpha = visibility)", Color) = (1,1,1,1)
        _RimColor ("Glow", Color) = (0.2,0.9,0.9,1)
        _RimPower ("Glow width", Range(0.5, 8)) = 3
        _Lift ("Own colour against scene light", Range(0, 1)) = 0.6
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }

        Pass
        {
            ZWrite On
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                return o;
            }
            fixed4 frag () : SV_Target { return 0; }
            ENDCG
        }

        ZWrite Off
        CGPROGRAM
        #pragma surface surf Lambert alpha:fade
        sampler2D _MainTex;
        fixed4 _Color, _RimColor;
        half _RimPower, _Lift;
        struct Input { float2 uv_MainTex; float3 viewDir; };
        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed3 c = tex2D(_MainTex, IN.uv_MainTex).rgb * _Color.rgb;
            half rim = pow(1 - saturate(dot(normalize(IN.viewDir), o.Normal)), _RimPower);
            o.Albedo = c * (1 - _Lift);
            o.Emission = c * _Lift + _RimColor.rgb * rim * _RimColor.a;
            o.Alpha = saturate(_Color.a + rim * _RimColor.a * 0.5);
        }
        ENDCG
    }
    // Casts the shadow.
    Fallback "Legacy Shaders/VertexLit"
}
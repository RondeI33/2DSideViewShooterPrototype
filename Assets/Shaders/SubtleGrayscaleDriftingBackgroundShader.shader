Shader "CuteGoreShooter/SubtleGrayscaleDriftingBackgroundShader"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _GrayTint ("Gray Tint", Color) = (0.32, 0.34, 0.38, 1)
        _Opacity ("Opacity", Range(0, 1)) = 0.35
        _Scale ("Scale", Float) = 1
        _Contrast ("Contrast", Float) = 1
        _Density ("Shape Density", Float) = 1
        _MotionOffset ("Motion Offset", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        Lighting Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _GrayTint;
            sampler2D _MainTex;
            float _Opacity;
            float _Scale;
            float _Contrast;
            float _Density;
            float4 _MotionOffset;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            float hash(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            float smoothCell(float2 uv, float density)
            {
                float2 grid = uv * max(1.0, density * 9.0);
                float2 id = floor(grid);
                float2 local = frac(grid) - 0.5;
                float radius = lerp(0.14, 0.36, hash(id));
                float d = length(local);
                return smoothstep(radius, radius - 0.08, d);
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = (i.uv - 0.5) * max(0.1, _Scale) + 0.5 + _MotionOffset.xy;
                float a = smoothCell(uv, _Density);
                float b = smoothCell(uv * 0.53 + float2(4.1, 2.7), _Density * 0.7);
                float value = saturate((a * 0.7 + b * 0.35) * _Contrast);
                fixed4 tex = tex2D(_MainTex, i.uv);
                fixed4 col = fixed4(_GrayTint.rgb * (0.45 + value * 0.55), _Opacity * value) * i.color * tex.a;
                return col;
            }
            ENDCG
        }
    }
}

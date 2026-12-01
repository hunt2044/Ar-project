// Built-in Render Pipeline. (URP/HDRP can viet lai theo HLSL cua pipeline do.)
// Y tuong: moi pixel -> doc ID nuoc tu ID map -> tra mau trong palette 256x1.
//   palette alpha = 0  -> nuoc chua bat (hien nen xam)
//   palette alpha = 1  -> hien mau cua layer, ve vien quoc gia, highlight khi duoc chon
Shader "ARGlobe/Choropleth"
{
    Properties
    {
        _BaseTex ("Base (gray + region borders)", 2D) = "white" {}
        _IdTex ("ID map (R = country id)", 2D) = "black" {}
        _Palette ("Palette 256x1", 2D) = "black" {}
        _BorderColor ("Country border color", Color) = (1,1,1,1)
        _BorderWidth ("Country border width (texels)", Float) = 1.5
        _Highlight ("Highlight country id (-1 = none)", Float) = -1
        _ParallelsOn ("Draw main parallels (0/1)", Float) = 0
        _ParallelColor ("Parallel color", Color) = (1,0.85,0.3,1)
        _Parallel0 ("Parallel 0 latitude (deg)", Float) = 0
        _Parallel1 ("Parallel 1 latitude (deg)", Float) = 23.44
        _Parallel2 ("Parallel 2 latitude (deg)", Float) = -23.44
        _Parallel3 ("Parallel 3 latitude (deg)", Float) = 66.56
        _Parallel4 ("Parallel 4 latitude (deg)", Float) = -66.56
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _BaseTex;
            sampler2D _IdTex;
            sampler2D _Palette;
            float4 _IdTex_TexelSize;   // Unity tu dien (x = 1/width, y = 1/height)
            fixed4 _BorderColor;
            fixed4 _ParallelColor;
            float _BorderWidth;
            float _Highlight;
            float _ParallelsOn;
            float _Parallel0;
            float _Parallel1;
            float _Parallel2;
            float _Parallel3;
            float _Parallel4;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            float IdAt (float2 uv)
            {
                return floor(tex2D(_IdTex, uv).r * 255.0 + 0.5);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed3 col = tex2D(_BaseTex, i.uv).rgb;
                float id = IdAt(i.uv);
                fixed4 pal = tex2D(_Palette, float2((id + 0.5) / 256.0, 0.5));

                if (id > 0.5 && pal.a > 0.5)
                {
                    col = pal.rgb;

                    // vien quoc gia: pixel ben canh co ID khac -> la bien
                    float2 d = _IdTex_TexelSize.xy * _BorderWidth;
                    float edge = 0.0;
                    edge = max(edge, abs(IdAt(i.uv + float2( d.x, 0.0)) - id) > 0.5 ? 1.0 : 0.0);
                    edge = max(edge, abs(IdAt(i.uv + float2(-d.x, 0.0)) - id) > 0.5 ? 1.0 : 0.0);
                    edge = max(edge, abs(IdAt(i.uv + float2(0.0,  d.y)) - id) > 0.5 ? 1.0 : 0.0);
                    edge = max(edge, abs(IdAt(i.uv + float2(0.0, -d.y)) - id) > 0.5 ? 1.0 : 0.0);
                    col = lerp(col, _BorderColor.rgb, edge * 0.85);

                    // nuoc dang duoc chon sang len
                    float hl = 1.0 - saturate(abs(id - _Highlight));
                    col = lerp(col, fixed3(1, 1, 1), hl * 0.45);
                }

                // vi tuyen chinh: lay 5 vĩ tu regions.json (0, +-23.44, +-66.56)
                if (_ParallelsOn > 0.5)
                {
                    float lat = (i.uv.y - 0.5) * 180.0;   // gia dinh v=1 la Bac cuc
                    float w = fwidth(lat) * 1.2;
                    float d0 = abs(lat - _Parallel0);
                    float d1 = abs(lat - _Parallel1);
                    float d2 = abs(lat - _Parallel2);
                    float d3 = abs(lat - _Parallel3);
                    float d4 = abs(lat - _Parallel4);
                    float dist = min(min(min(min(d0, d1), d2), d3), d4);
                    float m = 1.0 - smoothstep(w, w * 2.0, dist);
                    col = lerp(col, _ParallelColor.rgb, m * 0.9);
                }

                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}

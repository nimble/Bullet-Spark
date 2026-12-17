Shader "BulletSpark/Prism"
{
    Properties
    {
        _Flash ("Flash", Range(0,1)) = 0
        _View ("View model", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Vertex { float4 pos : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct Pixel { float4 pos : SV_POSITION; fixed3 color : COLOR0; };
            float _Flash, _View;
            Pixel vert(Vertex v)
            {
                Pixel o;
                float3 wp = mul(unity_ObjectToWorld, v.pos).xyz;
                o.pos = UnityObjectToClipPos(v.pos);
                float3 n = UnityObjectToWorldNormal(v.normal);
                half light = saturate(dot(n, normalize(float3(-0.6, 0.74, 0.28))));
                half3 shade = half3(.57,.62,.8) + n.y*.10 + light*half3(.54,.44,.26);
                half3 paint = v.color.rgb * lerp(shade, half3(1,1,1), v.color.a);
                float fog = smoothstep(14., 81., distance(wp, _WorldSpaceCameraPos));
                o.color = lerp(lerp(paint, half3(.94,.70,.78), .86*fog), half3(1,.98,.9), _Flash);
                // Give the cuff its own near-depth range while keeping perspective and self-occlusion.
                if (_View > .5)
                    o.pos.z = lerp(o.pos.z, UNITY_NEAR_CLIP_VALUE * o.pos.w, .96);
                return o;
            }
            fixed4 frag(Pixel i) : SV_Target { return fixed4(i.color,1); }
            ENDCG
        }
    }
}

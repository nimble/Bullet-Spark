Shader "BulletSpark/Afterglow"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Pixel { float4 pos : SV_POSITION; float3 ray : TEXCOORD0; };
            Pixel vert(float4 pos : POSITION)
            {
                Pixel o;
                o.pos = UnityObjectToClipPos(pos);
                o.ray = pos.xyz;
                return o;
            }
            fixed4 frag(Pixel i) : SV_Target
            {
                float3 d = normalize(i.ray);
                float t = smoothstep(-.05,.62,d.y);
                half3 sky = lerp(half3(1,.72,.64), half3(.23,.36,.75), t);
                float sunD = distance(d, normalize(float3(-.68,.29,1.)));
                sky += half3(.3,.19,.07) * saturate(1.-sunD*2.);
                sky = lerp(sky, half3(1,.96,.76), 1.-smoothstep(.083,.086,sunD));
                float band = d.y + .024*sin(18.*d.x + 9.*d.z) + .009*sin(41.*d.z);
                float cloud = 1.-smoothstep(.01,.078,band);
                sky = lerp(sky,half3(.99,.8,.83),cloud*.78);
                return fixed4(sky,1);
            }
            ENDCG
        }
    }
}

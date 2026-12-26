Shader "HP3/WeatherHorizon"
{
    Properties {
        _Strength ("Haze", Range(0,1)) = 0
        _CloudEdge ("Blend distant clouds", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Front ZWrite Off ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Strength, _CloudEdge;
            struct Varyings { float4 pos : SV_POSITION; float3 ray : TEXCOORD0; };
            Varyings vert(float3 positionOS : POSITION)
            {
                Varyings o;
                o.ray = positionOS;
                o.pos = TransformWorldToHClip(GetCameraPositionWS() + positionOS);
                o.pos.z = UNITY_RAW_FAR_CLIP_VALUE * o.pos.w;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 dir = normalize(i.ray);
                float height = dir.y;
                float haze = 1 - smoothstep(0.075, 0.29, height);
                if (_CloudEdge > .5)
                {
                    float ripple = .018*sin(14*dir.x+5*dir.z) + .009*sin(26*dir.z-11*dir.x);
                    haze = 1-smoothstep(.115,.34,height+ripple);
                }
                return half4(unity_FogColor.rgb, haze * _Strength);
            }
            ENDHLSL
        }
    }
}

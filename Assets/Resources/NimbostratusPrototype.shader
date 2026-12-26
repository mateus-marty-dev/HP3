Shader "HP3/NimbostratusPrototype"
{
    Properties
    {
        _Fade ("Coverage", Range(0,1)) = 1
        // sRGB equivalents of the original linear Overcast 1 colours.
        _ShadowColor ("ShadowColor", Color) = (0.36236147,0.41277744,0.49231847,1)
        _LightColor ("LightColor", Color) = (0.77357305,0.80946815,0.85969598,1)
        _WindSpeed ("WindSpeed", Range(0,4)) = 1
        [HideInInspector] _Tower ("Cumulonimbus", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            // The whole volume belongs behind opaque scenery, including on URP without a depth texture.
            Cull Front ZWrite Off ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            cbuffer UnityPerMaterial
            {
                float4 _ShadowColor;
                float4 _LightColor;
                float _Fade;
                float _WindSpeed;
                float _Tower;
            };
            struct Varyings {
                float4 pos : SV_POSITION;
                float3 local : TEXCOORD0;
                nointerpolation float4 shape : TEXCOORD1;
                nointerpolation float4 tuning : TEXCOORD2;
            };
            Varyings vert(float3 p : POSITION)
            {
                Varyings o;
                o.local = p;
                o.pos = TransformObjectToHClip(p);
                // Derive a stable variation from the bank's anchor, also in Scene view.
                float3 anchor = TransformObjectToWorld(float3(0,0,0));
                float seed = dot(anchor, float3(.0371,.119,.0773));
                o.shape = frac(seed*float4(1.17,3.31,5.73,8.13));
                float height = length(mul((float3x3)GetObjectToWorldMatrix(),float3(0,1,0)));
                // Steps, opacity, extinction, wind. Thin wisps need no second light sample.
                o.tuning = height < 6 ? float4(10,.54,.21,1.65) :
                           height < 10 ? float4(14,.79,.28,1.28) :
                           height < 13 ? float4(22,.90,.26,1.08) : float4(32,.94,.30,.91);
                return o;
            }

            float4 hash4(float4 v)
            {
                v = frac(v * 0.1031);
                v *= v + 33.33;
                return frac(v * (v + v));
            }

            float mist(float3 p)
            {
                float3 f = frac(p);
                f = f*f*(3.0-2.0*f);
                float seed = dot(floor(p), float3(1,57,113));
                float4 corners = seed + float4(0,1,57,58);
                float4 n = lerp(hash4(corners),hash4(corners+113),f.z);
                float2 row = lerp(n.xy,n.zw,f.y);
                return lerp(row.x,row.y,f.x);
            }

            float lobe(float3 p, float3 center, float3 radius)
            {
                float3 q = (p-center)/radius;
                return 1-dot(q,q);
            }

            float density(float3 p, float4 variation, float4 tuning)
            {
                float edge = 1-smoothstep(.80,.99,max(abs(p.x),max(abs(p.y),abs(p.z))));
                if (edge <= 0) return 0;
                float4 v = variation*2-1;
                if (_Tower > .5)
                {
                    // Broad low shelf, rising convective cells and a downwind anvil.
                    float3 u = p;
                    u.x -= .11*v.x + .13*p.y;
                    u.z += .15*v.z*p.y;
                    float body = lobe(p,float3(0,-.73,0),float3(.91,.20,.78));
                    body = max(body,lobe(u,float3(-.1,-.02,0),float3(.40,.87,.63)));
                    body = max(body,lobe(u,float3(.23,-.28,.16*v.y),float3(.28,.58,.53)));
                    body = max(body,lobe(u,float3(-.42,.03,.23*v.w),float3(.22,.51,.42)));
                    body = max(body,lobe(p,float3(.09,.69,0),float3(.83,.20,.76)));
                    if (body < -.85) return 0;
                    float3 n = u*float3(5,4,3)+variation.xyz*27;
                    n.xz += _Time.y*_WindSpeed*float2(.027,.009);
                    float detail = .66*mist(n)+.34*mist(n*2.6);
                    return edge*smoothstep(-.16,.41,body+1.35*(detail-.52));
                }
                p.z += v.x*(p.x*p.x-.25)*.72 + v.z*p.x*.28;
                p.y += .24*v.y*p.x + .16*v.w*p.z;
                float3 q = p * float3(5.7,1.65,3.1) + variation.xyz*27;
                q.xz += (_Time.y * _WindSpeed) * float2(.024,.009)*tuning.w*(1+.22*v.w);
                if (tuning.x < 11)
                {
                    float strand = lobe(p,float3(0,0,0),float3(.92,.57,.53));
                    return edge*smoothstep(-.22,.61,strand+2.2*(mist(q*float3(.49,1,1.6))-.62));
                }
                float d = lobe(p,float3(0,.15,0),float3(.86,.53,.59+.17*v.y));
                if (tuning.x < 16)
                {
                    d = max(d,lobe(p,float3(.39*v.x,-.18,.32*v.z),float3(.42,.56,.49)));
                    return edge*smoothstep(-.2,.42,d+1.7*(mist(q)*.68+mist(q*2.3)*.32-.56));
                }
                p.x += .15*v.z;
                p.y *= 1+.29*v.x;
                d = max(d,lobe(p,float3(-.46,-.04,.16),float3(.39,.51,.58)));
                d = max(d,lobe(p,float3(-.14,-.12,.33),float3(.31,.54,.46)));
                d = max(d,lobe(p,float3(.26,-.01,.21),float3(.38,.65,.55)));
                d = max(d,lobe(p,float3(.60,.03,-.07),float3(.28,.44,.48)));
                d = max(d,lobe(p,float3(-.57,-.22,.49),float3(.26,.32,.27)));
                d = max(d,lobe(p,float3(.07,-.29,.53),float3(.22,.39,.26)));
                d = max(d,lobe(p,float3(.48,-.23,.34),float3(.24,.30,.32)));
                if (d < -1.0) return 0;
                float billow = mist(q)*.50 + mist(q*2.37+3.4)*.34 + mist(q*5.6)*.16;
                float underside = 1-smoothstep(-.55,.08,p.y);
                return smoothstep(-.19,.36,d+(billow-.52)*(1.30+.65*underside))
                    * edge;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 origin = TransformWorldToObject(GetCameraPositionWS());
                float3 ray = i.local-origin;
                float3 invRay = rcp(sign(ray+1e-8)*max(abs(ray),1e-6));
                float3 nearBox = min((-.5-origin)*invRay,(.5-origin)*invRay);
                float entry = max(0,max(nearBox.x,max(nearBox.y,nearBox.z)));
                float3 stepRay = ray * ((1.0-entry)/i.tuning.x);
                float3 p = origin+ray*entry+stepRay*.5;
                float ds = length(mul((float3x3)GetObjectToWorldMatrix(),stepRay));
                float alpha = 0, light = 0;
                [loop] for(int k=0;k<(int)i.tuning.x;k++)
                {
                    float d = density(2*p,i.shape,i.tuning);
                    if(d>.001)
                    {
                        float merge = _Tower > .5 ? 1 : 1-smoothstep(.02,.34,p.y);
                        float cover = (1-alpha)*(1-exp(-d*merge*ds*i.tuning.z*(.84+.32*i.shape.z)));
                        float shade = d*.72;
                        if(i.tuning.x>15) shade = density(2*p+float3(-.061,.23,.054),i.shape,i.tuning);
                        light += cover*saturate(.48+p.y*.82+.56*(d-shade)-.15*shade);
                        alpha += cover;
                        if(alpha>.985) break;
                    }
                    p += stepRay;
                }
                float3 col = lerp(_ShadowColor.rgb,_LightColor.rgb,light/max(alpha,.001));
                return half4(col,alpha*_Fade*i.tuning.y*(.90+.1*i.shape.y));
            }
            ENDHLSL
        }
    }
}

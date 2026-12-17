// HexHero terrain sheet shader (URP).
// Two modes, chosen per terrain with "Random Pick":
//  - OFF (carpet): each pixel picks its colour from the sheet using its WORLD position (X/Z),
//    so neighbouring hexes of the same terrain join up seamlessly.
//  - ON (random):  each hex picks its own random spot on the sheet plus a random 60° turn,
//    based on where the hex sits, so the same tile always looks the same but no pattern repeats.
// Materials are created from code by TerrainRenderer; you don't need to make one by hand.
Shader "HexHero/TerrainSheet"
{
    Properties
    {
        [MainTexture] _BaseMap ("Sheet", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _SheetWorldSize ("Sheet World Size", Float) = 12
        _SheetOffset ("Sheet Offset (XZ)", Vector) = (0, 0, 0, 0)
        [Toggle] _RandomPick ("Random Pick", Float) = 0
        _RandomSeed ("Random Seed", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float _SheetWorldSize;
            float4 _SheetOffset;
            float _RandomPick;
            float _RandomSeed;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Unlit"
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fogFactor : TEXCOORD1;
                // Worked out once per hex in the vertex shader. "nointerpolation" keeps them exactly
                // the same for every pixel of the tile (otherwise tiny precision errors cause speckles).
                nointerpolation float3 centerWS : TEXCOORD2;   // centre of this hex
                nointerpolation float3 pick : TEXCOORD3;       // x,y = random spot on the sheet, z = turn angle
            };

            // Small hash: turns a position into a stable pseudo-random number in [0, 1).
            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs p = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = p.positionCS;
                OUT.positionWS = p.positionWS;
                OUT.fogFactor = ComputeFogFactor(p.positionCS.z);
                OUT.centerWS = TransformObjectToWorld(float3(0, 0, 0));

                // Random pick for this hex (each hex is drawn as its own object, so its origin is its centre).
                float2 cell = round(OUT.centerWS.xz * 10.0) + _RandomSeed * 17.0;
                float turn = floor(Hash21(cell) * 6.0) * (PI / 3.0);   // 0°, 60°, 120° ... 300°
                OUT.pick = float3(Hash21(cell + 31.7), Hash21(cell + 71.3), turn);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float size = max(_SheetWorldSize, 0.0001);
                float2 uv = (IN.positionWS.xz + _SheetOffset.xy) / size;

                if (_RandomPick > 0.5)
                {
                    float2 local = IN.positionWS.xz - IN.centerWS.xz;
                    float s = sin(IN.pick.z), c = cos(IN.pick.z);
                    local = float2(c * local.x - s * local.y, s * local.x + c * local.y);

                    uv = local / size + IN.pick.xy;
                }

                half4 col = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;
                col.rgb = MixFog(col.rgb, IN.fogFactor);
                return half4(col.rgb, 1);
            }
            ENDHLSL
        }

        // Writes depth so URP's depth texture / depth priming treat the tiles correctly.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            Cull Off
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth

            struct AttributesDepth
            {
                float4 positionOS : POSITION;
            };

            struct VaryingsDepth
            {
                float4 positionCS : SV_POSITION;
            };

            VaryingsDepth vertDepth(AttributesDepth IN)
            {
                VaryingsDepth OUT;
                OUT.positionCS = GetVertexPositionInputs(IN.positionOS.xyz).positionCS;
                return OUT;
            }

            half fragDepth(VaryingsDepth IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}

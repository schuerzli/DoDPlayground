Shader "Unlit/InstanceTestShader"
{
    Properties
    {
        _Tint    ("Tint", Color) = (1, 1, 1, 1)
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            // make fog work
            #pragma multi_compile_fog

            #define UNITY_INDIRECT_DRAW_ARGS IndirectDrawIndexedArgs
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                uint instanceID : SV_InstanceID; // Required for indirect instancing
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                UNITY_FOG_COORDS(1)
                //float3 normal : NORMAL;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Tint;

            StructuredBuffer<float3> _Positions;
            StructuredBuffer<float>  _Sizes;
            
            UNITY_INSTANCING_BUFFER_START(PerInstanceData)
            UNITY_INSTANCING_BUFFER_END(PerInstanceData)
            
            // https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Graphics.RenderMeshIndirect.html
            v2f vert(appdata v) 
            {
                float3 instancePos = _Positions[v.instanceID];
                //// Apply transformation to mesh vertices (get from vertexID)
                //// Example: add instance position to mesh vertex
                //float3 vertexPos = ...; // lookup vertex from vertexID
                //vertexPos += pos;
                //return UnityObjectToClipPos(float4(vertexPos, 1.0));

                v2f o; 

                // Apply position offset
                //float4 worldPos = mul(unity_ObjectToWorld, v.vertex + float4(instancePos, 0));
                float3 worldPos = (v.vertex.xyz * _Sizes[v.instanceID]) + instancePos;
                o.vertex = UnityObjectToClipPos(float4(worldPos, 1.0));
                o.uv = v.uv;
                //o.normal = normalize(mul((float3x3)unity_ObjectToWorld, v.normal));

                //float3 vertexPos = v.vertex; // however your vertex lookup is handled
                ////float3 vertexPos = GetVertexPosition(vertexID); // however your vertex lookup is handled
                ////o.vertex = UnityObjectToClipPos(float4(vertexPos, 1.0));
                //o.vertex = float4(vertexPos, 0) + float4(instancePos, 0);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                UNITY_TRANSFER_FOG(o, o.vertex);
                return o;
            }
            //v2f vert (appdata v)
            /*{
                InitIndirectDrawArgs(0);

                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                UNITY_TRANSFER_FOG(o,o.vertex);
                return o;
            }*/

            fixed4 frag (v2f i) : SV_Target
            {
                // sample the texture
                fixed4 col = tex2D(_MainTex, i.uv) * _Tint;
                // apply fog
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
}

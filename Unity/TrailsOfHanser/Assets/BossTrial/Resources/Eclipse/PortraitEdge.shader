Shader "Hanser/BossTrial/PortraitEdge"
{
    Properties
    {
        _MainTex ("Illustration", 2D) = "white" {}
        _Opacity ("Opacity", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        ZTest Always ZWrite Off Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Opacity;
            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct Varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };

            Varying vert(Vertex v)
            {
                Varying o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.uv=v.uv;
                return o;
            }
            fixed4 frag(Varying i) : SV_Target
            {
                fixed4 col=tex2D(_MainTex,i.uv);
                float rim=1.0-smoothstep(.86,1.0,i.uv.x);
                float baseFade=smoothstep(.13,.43,i.uv.y);
                col.a *= _Opacity * rim * baseFade;
                return col;
            }
            ENDCG
        }
    }
}

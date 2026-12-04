// Flat see-through shape of a model, used while choosing where to drop a card.
Shader "TrashRoyale/Silhouette"
{
    Properties
    {
        _MainTex ("Cutout", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,0.6)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off

        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        fixed4 _Color;
        struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
        v2f vert (appdata_base v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.uv = v.texcoord.xy;
            return o;
        }
        ENDCG

        // Depth first, so overlapping body parts do not add up.
        Pass
        {
            ZWrite On
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target
            {
                clip(tex2D(_MainTex, i.uv).a - 0.5);
                return 0;
            }
            ENDCG
        }
        Pass
        {
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target
            {
                clip(tex2D(_MainTex, i.uv).a - 0.5);
                return _Color;
            }
            ENDCG
        }
    }
}

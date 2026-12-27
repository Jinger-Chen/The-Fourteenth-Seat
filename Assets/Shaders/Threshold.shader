Shader "Rotunda/Threshold"
{
    Properties
    {
        _MainTex ("Destination", 2D) = "white" {}
        _Opening ("Opening height", Float) = 2.065
        _Pitch ("Arrival pitch", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Pitch, _Opening;
            struct OutData { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 screen : TEXCOORD1; };
            OutData vert(appdata_base v)
            {
                OutData o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord;
                o.screen=ComputeScreenPos(o.pos);
                return o;
            }
            half4 frag(OutData i) : SV_Target
            {
                float2 uv=i.screen.xy/i.screen.w;
                return half4(tex2D(_MainTex,uv).rgb,1);
            }
            ENDCG
        }
    }
}

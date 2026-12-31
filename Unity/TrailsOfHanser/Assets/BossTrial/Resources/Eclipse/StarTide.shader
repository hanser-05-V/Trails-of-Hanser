Shader "Hanser/BossTrial/StarTide"
{
    Properties
    {
        _MainTex ("Portrait", 2D) = "white" {}
        _Tint ("Light", Color) = (1,1,1,1)
        _Face ("Portrait offset and scale", Vector) = (0,0,1,1)
        _Cut ("Left, right, slope, clock", Vector) = (0,1600,0,0)
        _Timing ("Reveal, rim, opacity, mode", Vector) = (1,1,1,0)
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        ZWrite Off ZTest Always Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Tint, _Face, _Cut, _Timing;
            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct Varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Varying vert(Vertex v)
            {
                Varying o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.uv=v.uv;
                return o;
            }
            float hash1(float a) { return frac(sin(a*73.753+12.12)*1481.379); }
            float hatch(float2 p, float t)
            {
                float k=floor(p.y/4.0);
                float w=hash1(k);
                float x=frac(p.x*.00062-t*(.67+w*.73)+hash1(k+13));
                return smoothstep(.58,.99,x)*step(.67,w)*smoothstep(.22,.49,abs(frac(p.y*.25)-.5));
            }
            fixed4 frag(Varying i) : SV_Target
            {
                float2 p=float2(i.uv.x,1-i.uv.y)*float2(1600,900);
                float t=_Cut.w;
                float3 tint=_Tint.rgb;
                float pane=p.x+(p.y-450)*_Cut.z;
                float edge=min(pane-_Cut.x,_Cut.y-pane);
                clip(edge);
                float2 xy=(p-_Face.xy)*_Face.zw+.5;
                float2 uv=float2(xy.x,1-xy.y);
                float solo=_Timing.w;
                float2 delta=(p-_Face.xy)/float2(870,630);
                float y=p.y+p.x*.262;
                float energy=pow(saturate(1.0-dot(delta,delta)*.37),4.0);
                float sweep=saturate(.6+.4*sin(.012*y+t*4));
                float3 bg=lerp(float3(.014,.022,.086),tint*(.34+.22*sweep),energy);
                float2 streak=float2(p.x,y);
                bg+=tint*(hatch(streak,t)*.34+hatch(streak*.42,t*1.48)*.15);
                float rays=frac(y*.0019-t*.15);
                bg+=tint*(.24*pow(rays,9)+.31*pow(rays,66));
                float d=length((p-_Face.xy)+float2(-85,67));
                bg+=tint*.4*(1-smoothstep(2,5,abs(frac((d-58*t)*.002)-.9)*380));
                bg+=tint*.052*step(.75,frac((p.y+p.x)*.11));
                float dots=1-smoothstep(.1,.38,length(frac(p*.091)-.5));
                bg+=tint*dots*.17*smoothstep(340,670,d);
                float4 art=tex2D(_MainTex,saturate(uv));
                float2 bounds=min(xy,1-xy);
                float mask=smoothstep(0,.018,min(bounds.x,bounds.y));
                float rim=tex2D(_MainTex,saturate(uv+float2(.003,.003))).a*mask;
                float3 rgb=art.rgb*1.045;
                rgb=(rgb-.42)*1.055+.42+tint*.024;
                rgb+=tint*pow(saturate((p.y+43)/950),4)*.15;
                bg=lerp(bg,tint*1.27,rim);
                float3 col=lerp(bg,rgb,art.a*mask);
                float smoke=smoothstep(500,900,p.y);
                col=lerp(col,float3(.013,.018,.079),smoke*.87);
                col*=1-.42*smoothstep(1190,1770,p.x)*solo;
                col+=tint*pow(1-saturate(edge/66),3)*.8;
                col+=1.6*(1-smoothstep(1,4,edge));
                col+=_Timing.y*(.47*tint+.23);
                float flare=abs(y-(_Timing.x*1890-270));
                col+=tint*(1-smoothstep(0,110,flare))*.25;
                return float4(col,_Timing.z);
            }
            ENDCG
        }
    }
}

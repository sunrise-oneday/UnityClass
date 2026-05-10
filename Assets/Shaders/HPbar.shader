Shader "Unlit/HPbar"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _CurrentHP ("Current HP", Range(0,1)) = 1
        _BorderSize ("Border Size", Range(0,0.5)) = 0.01
        _FlashSpeed ("Flash Speed", Range(0,10)) = 5
    }
    SubShader
    {
        Tags { "RenderType"="Transparent"
                "RenderPipeline" = "UniversalPipeline"
                "Queue" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _CurrentHP;
                float _BorderSize;
                float4 _MainTex_ST;
                float _FlashSpeed;
            CBUFFER_END
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct VertexInput{
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };
            struct VertexOutput{
                float4 posCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float flash : TEXCOORD1;
            };
        ENDHLSL

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            VertexOutput vert(VertexInput v){
                VertexOutput o;
                o.posCS = TransformObjectToHClip(v.vertex);
                o.uv = v.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                o.flash = cos(_Time.y * _FlashSpeed) * 0.5 +0.5;
                return o;
            }
            
            real4 frag(VertexOutput i) : SV_Target{
                //画出椭圆胶囊血槽形状  遮罩
                float2 coord = i.uv;
                coord.x *= 8;
                float2 pointOnLineSeg = float2(clamp(coord.x, 0.5, 7.5), 0.5) ; 
                // 定义血槽中心的水平线段轨道，X轴范围限制在 0.5 到 7.5 之间，Y固定为 0.5

                //当 distance = 0.5 时，sdf = 0；
                //当 distance < 0.5 时，sdf < 0（形状内部）；
                //当 distance > 0.5 时，sdf > 0（形状外部）。
                float sdf = distance(coord, pointOnLineSeg) * 2 -1; //所以，sdf < 0 的区域就是胶囊的内部。这个胶囊的“半径”是 0.5。


                // 【修改点】：移除 clip(-sdf)，改为计算形状的Alpha遮罩
                // sdf <= 0 时（在胶囊体内） shapeMask 为 1，否则为 0
                float shapeMask = step(sdf, 0.0);   //把一个四四方方的矩形，裁剪成两头圆润的胶囊体。

                // 【核心逻辑】：向内收缩生成内部核心区域的遮罩
                float borderSdf = sdf + _BorderSize;
                float borderMask = step(0,-borderSdf);
                // sdf 加上正数，意味着原本等于 0 的边缘，现在必须往里走才能等于 0。
                // 所以：
                // borderMask = 1 的区域：血条的【内部核心区域】（不含边框）。
                // borderMask = 0 的区域：【边框区域】以及【胶囊外部】。

                float healthbarMask = _CurrentHP > i.uv.x ;
                // 进度遮罩：当前像素的 uv.x 如果小于当前血量比例 _CurrentHP，则返回1（有血），否则返回0（没血）。
                float3 healthColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(_CurrentHP,i.uv.y));
                float flash = i.flash;
                if(_CurrentHP < 0.2){
                    healthColor *= flash;
                }
                float fianlAlpha = max(healthbarMask , 1-borderMask) * shapeMask; 
                /// 逻辑推导：
                // 1. (1 - borderMask)：把上面的遮罩反转。结果为 1 的区域 = 【边框】 + 【外部】。
                // 2. max(healthbarMask, 1 - borderMask)：
                //    只要“有血”（进度内）或者“是边框+外部”，Alpha 就是 1（实心）。
                //    只有“没血”且“在核心内部”的区域，Alpha 才是 0（透明）。
                // 3. 最后乘以 shapeMask：
                //    把多余的【外部】区域直接强行乘 0 切掉！
                //    完美保留了：内部有血区域(实心) + 空血区域(透明) + 边缘一圈(实心黑框)。
                
                return real4(healthColor * healthbarMask * borderMask,fianlAlpha); 
                // 为什么边框会是黑色的？
                // 因为 borderMask 在边框区域是 0。
                // 当 RGB 颜色乘以 borderMask 时，边框区域的颜色被强制变成了 (0,0,0) 纯黑！
                // 再配合上面 finalAlpha 在边框处等于 1（不透明），最终就显现出了实心的黑边。
            }
            
            
            ENDHLSL
        }
    }
}

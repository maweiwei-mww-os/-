Shader "Hidden/ShaderLabCourse/TidalEye/Firmament"
{
    SubShader
    {
        Cull Off
        HLSLINCLUDE
        #pragma target 4.0
        #include "TradeWind/Illustration.hlsl"
        #include "TradeWind/Breakers.hlsl"
        #include "TradeWind/LightVeil.hlsl"
        ENDHLSL
        Pass
        {
            Name "Sun plate"
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #pragma vertex sunVert
            #pragma fragment sunFrag
            ENDHLSL
        }
        Pass
        {
            Name "Reflected pigment"
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #pragma vertex mirrorVert
            #pragma fragment glass
            ENDHLSL
        }
        Pass
        {
            Name "Cumulus"
            ZTest LEqual ZWrite Off
            HLSLPROGRAM
            #pragma vertex horizonVert
            #pragma fragment firmament
            ENDHLSL
        }
        Pass
        {
            Name "Pigment"
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #pragma vertex inkVert
            #pragma fragment pigment
            ENDHLSL
        }
        Pass
        {
            Name "Wind sea"
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #pragma vertex waveVert
            #pragma fragment breakers
            ENDHLSL
        }
        Pass
        {
            Name "Occluded light shafts and highlights"
            ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma vertex skyVert
            #pragma fragment sunVeil
            ENDHLSL
        }
        Pass
        {
            Name "Filtration"
            ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma vertex skyVert
            #pragma fragment blurVeil
            ENDHLSL
        }
        Pass
        {
            Name "Canyon shadow"
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #include "TradeWind/SunLand.hlsl"
            #pragma vertex cragShadow
            #pragma fragment sunFrag
            ENDHLSL
        }
        Pass
        {
            Name "Corona"
            ZTest Always ZWrite Off
            HLSLPROGRAM
            #include "TradeWind/SunLand.hlsl"
            #pragma vertex skyVert
            #pragma fragment dawn
            ENDHLSL
        }
        Pass
        {
            Name "Forest surfaces"
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #include "TradeWind/SunLand.hlsl"
            #pragma vertex cragVert
            #pragma fragment cragFrag
            ENDHLSL
        }
        Pass
        {
            Name "Tileable mineral relief"
            ZTest Always ZWrite Off
            HLSLPROGRAM
            #include "TradeWind/SunLand.hlsl"
            #pragma vertex skyVert
            #pragma fragment bedrock
            ENDHLSL
        }
        Pass
        {
            Name "Moon shafts"
            ZTest Always ZWrite Off
            HLSLPROGRAM
            #include "TradeWind/SunLand.hlsl"
            #pragma vertex skyVert
            #pragma fragment moonVeil
            ENDHLSL
        }
        Pass
        {
            Name "Bioluminescent spores"
            ZTest LEqual ZWrite Off Blend One One ColorMask RGB
            HLSLPROGRAM
            #include "TradeWind/SunLand.hlsl"
            #pragma vertex driftVert
            #pragma fragment driftFrag
            ENDHLSL
        }
        Pass
        {
            Name "Board spray and litter"
            ZTest LEqual ZWrite Off Blend SrcAlpha OneMinusSrcAlpha ColorMask RGB
            HLSLPROGRAM
            #include "TradeWind/SunLand.hlsl"
            #include "TradeWind/Slipstream.hlsl"
            #pragma vertex litterVert
            #pragma fragment litterFrag
            ENDHLSL
        }
        Pass
        {
            Name "Wild flight"
            ZTest LEqual ZWrite Off Blend SrcAlpha OneMinusSrcAlpha ColorMask RGB
            HLSLPROGRAM
            #include "TradeWind/SunLand.hlsl"
            #include "TradeWind/WildFlight.hlsl"
            #pragma vertex quillVert
            #pragma fragment quillFrag
            ENDHLSL
        }
        Pass
        {
            Name "Living reef"
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #include "TradeWind/ReefLight.hlsl"
            #pragma vertex reefVert
            #pragma fragment reefFrag
            ENDHLSL
        }
        Pass
        {
            Name "Schools"
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma multi_compile_instancing
            #pragma instancing_options procedural:setupReefInstance
            #define REEF_FISH_PASS
            #include "TradeWind/ReefLight.hlsl"
            #pragma vertex fishVert
            #pragma fragment reefFrag
            ENDHLSL
        }
        Pass
        {
            Name "Water column"
            ZTest Always ZWrite Off
            HLSLPROGRAM
            #include "TradeWind/ReefLight.hlsl"
            #pragma vertex skyVert
            #pragma fragment waterColumn
            ENDHLSL
        }
        Pass
        {
            Name "Suspension"
            ZTest LEqual ZWrite Off Blend SrcAlpha OneMinusSrcAlpha ColorMask RGB
            HLSLPROGRAM
            #include "TradeWind/ReefLight.hlsl"
            #pragma vertex moteVert
            #pragma fragment moteFrag
            ENDHLSL
        }
        Pass
        {
            Name "Reef shadow"
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #include "TradeWind/ReefLight.hlsl"
            #pragma vertex reefSun
            #pragma fragment sunFrag
            ENDHLSL
        }
        Pass
        {
            Name "Cloud radiance"
            ZTest Always ZWrite Off
            HLSLPROGRAM
            #include "TradeWind/Cumulus.hlsl"
            #pragma vertex skyVert
            #pragma fragment cloudMarch
            ENDHLSL
        }
        Pass
        {
            Name "Cloud penumbra"
            ZTest Always ZWrite Off
            HLSLPROGRAM
            #include "TradeWind/Cumulus.hlsl"
            #pragma vertex skyVert
            #pragma fragment cloudProjection
            ENDHLSL
        }
        Pass
        {
            Name "Through the clouds"
            ZTest Always ZWrite Off
            HLSLPROGRAM
            #include "TradeWind/Cumulus.hlsl"
            #pragma vertex skyVert
            #pragma fragment cloudComposite
            ENDHLSL
        }
        Pass
        {
            Name "Leviathan silhouette"
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #include "TradeWind/WhaleSkin.hlsl"
            #pragma vertex whaleSun
            #pragma fragment sunFrag
            ENDHLSL
        }
        Pass
        {
            Name "Leviathan mirror"
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #include "TradeWind/WhaleSkin.hlsl"
            #pragma vertex whaleMirror
            #pragma fragment whaleGlass
            ENDHLSL
        }
        Pass
        {
            Name "Leviathan skin"
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #include "TradeWind/WhaleSkin.hlsl"
            #pragma vertex whaleVert
            #pragma fragment whaleFrag
            ENDHLSL
        }
        Pass
        {
            Name "Breach"
            ZTest LEqual ZWrite Off Blend One OneMinusSrcAlpha ColorMask RGB
            HLSLPROGRAM
            #include "TradeWind/BreachSpray.hlsl"
            #pragma vertex breachVert
            #pragma fragment breachFrag
            ENDHLSL
        }
        Pass
        {
            Name "Bell / back membrane"
            ZTest LEqual ZWrite Off Blend One OneMinusSrcAlpha ColorMask RGB
            HLSLPROGRAM
            #include "TradeWind/BellGarden.hlsl"
            #pragma vertex bellVert
            #pragma fragment bellBack
            ENDHLSL
        }
        Pass
        {
            Name "Bell / sensory filaments"
            ZTest LEqual ZWrite Off Blend One OneMinusSrcAlpha ColorMask RGB
            HLSLPROGRAM
            #include "TradeWind/BellGarden.hlsl"
            #pragma vertex bellThreads
            #pragma fragment bellStrand
            ENDHLSL
        }
        Pass
        {
            Name "Bell / oral arms"
            ZTest LEqual ZWrite Off Blend One OneMinusSrcAlpha ColorMask RGB
            HLSLPROGRAM
            #include "TradeWind/BellGarden.hlsl"
            #pragma vertex bellOral
            #pragma fragment bellLace
            ENDHLSL
        }
        Pass
        {
            Name "Bell / front membrane"
            ZTest LEqual ZWrite Off Blend One OneMinusSrcAlpha ColorMask RGB
            HLSLPROGRAM
            #include "TradeWind/BellGarden.hlsl"
            #pragma vertex bellVert
            #pragma fragment bellFront
            ENDHLSL
        }
        Pass
        {
            Name "Bell / optical range"
            ZTest LEqual ZWrite On ColorMask A
            HLSLPROGRAM
            #include "TradeWind/BellGarden.hlsl"
            #pragma vertex bellVert
            #pragma fragment bellRange
            ENDHLSL
        }
        Pass
        {
            Name "Bell / inner rosette"
            ZTest LEqual ZWrite Off Blend One OneMinusSrcAlpha ColorMask RGB
            HLSLPROGRAM
            #include "TradeWind/BellGarden.hlsl"
            #pragma vertex bellPetal
            #pragma fragment bellRose
            ENDHLSL
        }
        // Closed primitives only. The planar mirror changes handedness.
        Pass
        {
            Name "Solid / sunlight"
            Cull Back ZTest LEqual ZWrite On
            HLSLPROGRAM
            #pragma vertex sunVert
            #pragma fragment sunFrag
            ENDHLSL
        }
        Pass
        {
            Name "Solid / water reflection"
            Cull Front ZTest LEqual ZWrite On
            HLSLPROGRAM
            #pragma vertex mirrorVert
            #pragma fragment glass
            ENDHLSL
        }
        Pass
        {
            Name "Solid / camera"
            Cull Back ZTest LEqual ZWrite On
            HLSLPROGRAM
            #pragma vertex inkVert
            #pragma fragment pigment
            ENDHLSL
        }
    }
    Fallback Off
}

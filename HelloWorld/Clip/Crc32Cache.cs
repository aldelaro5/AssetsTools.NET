using AssetsTools.NET;
using AssetsTools.NET.Extra;

namespace HelloWorld.Clip;

internal static class Crc32Cache
{
    internal static readonly Dictionary<uint, string> GameObjectFieldsByCrc32 = new()
    {
        { 2086281974U, "m_IsActive" },
        { 1777185146U, "m_Layer" },
        { 1623124761U, "m_Name" },
        { 451954741U, "m_NavMeshLayer" },
        { 784752147U, "m_ObjectHideFlags" },
        { 3098767267U, "m_StaticEditorFlags" },
        { 4033573732U, "m_Tag" },
        { 3991298846U, "m_TagString" }
    };
    
    internal static readonly Dictionary<uint, string> MeshColliderFieldsByCrc32 = new()
    {
        { 2754517309U, "m_Convex" },
        { 3662699563U, "m_CookingOptions" },
        { 3305885265U, "m_Enabled" },
        { 3045614700U, "m_ExcludeLayers.m_Bits" },
        { 3894438302U, "m_IncludeLayers.m_Bits" },
        { 1324080483U, "m_InflateMesh" },
        { 2693561734U, "m_IsTrigger" },
        { 1216416254U, "m_LayerOverridePriority" },
        { 784752147U, "m_ObjectHideFlags" },
        { 1563891518U, "m_ProvidesContacts" },
        { 3652160610U, "m_SkinWidth" },
        { 3085251597U, "m_SmoothSphereCollisions" }
    };
    
    internal static readonly Dictionary<uint, string> SpriteRendererFieldsByCrc32 = new()
    {
        { 160825866U, "m_AdaptiveModeThreshold" },
        { 3096663392U, "m_AutoUVMaxAngle" },
        { 3807316367U, "m_AutoUVMaxDistance" },
        { 2492090907U, "m_CastShadows" },
        { 304273561U, "m_Color.a" },
        { 2334886179U, "m_Color.b" },
        { 4215373228U, "m_Color.g" },
        { 2526845255U, "m_Color.r" },
        { 582923181U, "m_DrawMode" },
        { 3492487023U, "m_DynamicOccludee" },
        { 3305885265U, "m_Enabled" },
        { 555744692U, "m_FlipX" },
        { 1444465954U, "m_FlipY" },
        { 997341994U, "m_ForceMeshLod" },
        { 409045296U, "m_GlobalIlluminationMeshLod" },
        { 3993203028U, "m_IgnoreNormalsForChartDetection" },
        { 253710549U, "m_ImportantGI" },
        { 1992106158U, "m_LightmapIndex" },
        { 841854408U, "m_LightmapIndexDynamic" },
        { 4282231142U, "m_LightmapTilingOffset.w" },
        { 1870836983U, "m_LightmapTilingOffset.x" },
        { 411403361U, "m_LightmapTilingOffset.y" },
        { 2173490651U, "m_LightmapTilingOffset.z" },
        { 2687565233U, "m_LightmapTilingOffsetDynamic.w" },
        { 814735392U, "m_LightmapTilingOffsetDynamic.x" },
        { 1200148662U, "m_LightmapTilingOffsetDynamic.y" },
        { 3733029132U, "m_LightmapTilingOffsetDynamic.z" },
        { 2905961934U, "m_LightProbeUsage" },
        { 1296619009U, "m_MaskInteraction" },
        { 2805435493U, "m_MeshLodSelectionBias" },
        { 3405351453U, "m_MinimumChartSize" },
        { 685012005U, "m_MotionVectors" },
        { 784752147U, "m_ObjectHideFlags" },
        { 486082591U, "m_PreserveUVs" },
        { 2635490901U, "m_RayTraceProcedural" },
        { 2959786296U, "m_RayTracingAccelStructBuildFlags" },
        { 4271873132U, "m_RayTracingAccelStructBuildFlagsOverride" },
        { 2493195998U, "m_RayTracingMode" },
        { 3124919273U, "m_ReceiveGI" },
        { 2539813375U, "m_ReceiveShadows" },
        { 1637246784U, "m_ReflectionProbeUsage" },
        { 1232391921U, "m_RendererPriority" },
        { 1660161211U, "m_RenderingLayerMask" },
        { 4243683754U, "m_ScaleInLightmap" },
        { 1826740724U, "m_SelectedEditorRenderState" },
        { 2433208892U, "m_SelectedWireframeHidden" },
        { 4197328169U, "m_Size.x" },
        { 2368279999U, "m_Size.y" },
        { 2217663614U, "m_SmallMeshCulling" },
        { 4055368518U, "m_SortingLayer" },
        { 788081595U, "m_SortingLayerID" },
        { 3762991556U, "m_SortingOrder" },
        { 2499579054U, "m_SpriteSortPoint" },
        { 446403494U, "m_SpriteTileMode" },
        { 1232749359U, "m_StaticBatchInfo.firstSubMesh" },
        { 2034630185U, "m_StaticBatchInfo.subMeshCount" },
        { 2009803697U, "m_StaticShadowCaster" },
        { 588393066U, "m_StitchLightmapSeams" },
        { 3013145235U, "m_StitchSeams" },
        { 3057776232U, "m_UseLightProbes" },
        { 1922945733U, "m_WasSpriteAssigned" }
    };
    
    internal static readonly Dictionary<uint, string> SpriteBounceFieldsByCrc32 = new()
    {
        { 3305885265U, "m_Enabled" },
        { 405101349U, "maxx" },
        { 1864526771U, "maxy" },
        { 645904403U, "frequency" },
        { 254213878U, "speed" },
        { 3730112354U, "ydifference" },
        { 2444818553U, "basescale.x" },
        { 3871328495U, "basescale.y" },
        { 2142673237U, "basescale.z" },
        { 217717854U, "spritecolor.r" },
        { 1630009525U, "spritecolor.g" },
        { 290262074U, "spritecolor.b" },
        { 2286181760U, "spritecolor.a" },
        { 2036269594U, "facecamera" },
        { 2396665949U, "startscale" },
        { 2469446048U, "requiresflag" },
        { 4030337283U, "requiresentity" }
    };
    
    internal static readonly Dictionary<uint, string> MidPosFieldsByCrc32 = new()
    {
        { 3305885265U, "m_Enabled" },
        { 3004849243U, "start.x" },
        { 3290262733U, "start.y" },
        { 1561607543U, "start.z" },
        { 1443765454U, "end.x" },
        { 554249304U, "end.y" },
        { 3087039970U, "end.z" },
        { 2768260774U, "middle.x" },
        { 3523706416U, "middle.y" },
        { 1259220874U, "middle.z" },
        { 3150054045U, "localpos" },
        { 450077079U, "getstartandendfromlink" },
        { 355971343U, "getfromchild" },
        { 524496099U, "ismodel" },
        { 3334432796U, "parenttransform" }
    };
    
    internal static readonly Dictionary<uint, string> GameObjectPaths = new() { { 0, string.Empty } };
    
    internal static void Init(AssetsFileInstance resourcesFileInstance, AssetsManager manager)
    {
        foreach (AssetFileInfo animatorFile in resourcesFileInstance.file.GetAssetsOfType(AssetClassID.Animator))
        {
            AssetTypeValueField animator = manager.GetBaseField(resourcesFileInstance, animatorFile);
            AssetPPtr pPtr = AssetPPtr.FromField(animator["m_GameObject"]);
            if (pPtr.IsNull())
                continue;
            AssetFileInfo gameObjectFile = resourcesFileInstance.file.GetAssetInfo(pPtr.PathId);
            AssetTypeValueField gameObject = manager.GetBaseField(resourcesFileInstance, gameObjectFile);
            AddGameObjectPathsToCacheRecursive(manager, resourcesFileInstance, gameObject, "");
        }
    }

    private static void AddGameObjectPathsToCacheRecursive(
        AssetsManager manager,
        AssetsFileInstance resourcesFileInstance,
        AssetTypeValueField parentGameObject,
        string parentPath)
    {
        AssetPPtr pPtrTransform = AssetPPtr.FromField(parentGameObject["m_Component"]["Array"][0]["component"]);
        AssetFileInfo transformFile = resourcesFileInstance.file.GetAssetInfo(pPtrTransform.PathId);
        AssetTypeValueField transform = manager.GetBaseField(resourcesFileInstance, transformFile);
        foreach (AssetTypeValueField child in transform["m_Children"]["Array"])
        {
            AssetPPtr pPtrChildTransform = AssetPPtr.FromField(child);
            if (pPtrChildTransform.IsNull())
                continue;
            AssetFileInfo childTransformFile = resourcesFileInstance.file.GetAssetInfo(pPtrChildTransform.PathId);
            AssetTypeValueField childTransform = manager.GetBaseField(resourcesFileInstance, childTransformFile);
        
            AssetPPtr pPtrChildGameObject = AssetPPtr.FromField(childTransform["m_GameObject"]);
            if (pPtrChildGameObject.IsNull())
                continue;
            AssetFileInfo childGameObjectFile = resourcesFileInstance.file.GetAssetInfo(pPtrChildGameObject.PathId);
            AssetTypeValueField childGameObject = manager.GetBaseField(resourcesFileInstance, childGameObjectFile);
        
            string childName = childGameObject["m_Name"].AsString;
            string path = string.IsNullOrEmpty(parentPath)
                ? childName
                : $"{parentPath}/{childName}";
            uint pathHash = Crc32Algorithm.HashUtf8(path);
            GameObjectPaths[pathHash] = path;
            AddGameObjectPathsToCacheRecursive(manager, resourcesFileInstance, childGameObject, path);
        }
    }
}
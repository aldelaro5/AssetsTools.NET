using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using AssetsTools.NET;
using AssetsTools.NET.Extra;

namespace HelloWorld.Clip;

public static class AnimationClipDeserializer
{
    private class StreamedFrame
    {
        public required float Time { get; set; }
        public List<StreamedCurveKey> Curves { get; } = [];
    }
    
    private class StreamedCurveKey
    {
        public required uint BindingIndex { get; init; }
        public required float CoefficientX { get; init; }
        public required float CoefficientY { get; init; }
        public required float CoefficientZ { get; init; }
        public float InSlope { get; set; }
        public float OutSlope { get; set; }
        public required float Value { get; init; }
    }
    
    private static readonly Dictionary<uint, string> GameObjectFieldsByCrc32 = new()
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
    
    private static readonly Dictionary<uint, string> MeshColliderFieldsByCrc32 = new()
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
    
    private static readonly Dictionary<uint, string> SpriteRendererFieldsByCrc32 = new()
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
    
    private static readonly Dictionary<uint, string> SpriteBounceFieldsByCrc32 = new()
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
    
    private static readonly Dictionary<uint, string> MidPosFieldsByCrc32 = new()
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
    
    public static EditableAnimationClip ReadFromSerialized(
        AssetTypeValueField clip,
        AssetsManager assetsManager,
        AssetsFileInstance globalManagerAssetsFileInstance,
        Dictionary<uint, string> cachedCrc32)
    {
        EditableAnimationClip editableClip = new(clip["m_Name"].AsString);
        editableClip.Loop = clip["m_MuscleClip"]["m_LoopTime"].AsBool;
        foreach (AssetTypeValueField animationEvent in clip["m_Events"]["Array"])
        {
            EditableAnimationEvent newAnimationEvent = EditableAnimationEvent.ReadFromSerialized(animationEvent);
            editableClip.Events.Add(newAnimationEvent);
        }

        foreach (AssetTypeValueField curveBinding in clip["m_ClipBindingConstant"]["genericBindings"]["Array"])
        {
            string path = cachedCrc32[curveBinding["path"].AsUInt];
            AssetClassID typeId = (AssetClassID)curveBinding["typeID"].AsInt;
            EditableAnimationCurve editableCurve = typeId switch
            {
                AssetClassID.GameObject => new EditableAnimationFieldBoundCurve(path, GameObjectFieldsByCrc32[curveBinding["attribute"].AsUInt], FieldCurveBindingType.GameObject),
                AssetClassID.Transform => new EditableAnimationTransformCurve(path, (TransformCurveType)curveBinding["attribute"].AsUInt),
                AssetClassID.MeshCollider => new EditableAnimationFieldBoundCurve(path, MeshColliderFieldsByCrc32[curveBinding["attribute"].AsUInt], FieldCurveBindingType.MeshCollider),
                AssetClassID.MonoBehaviour => GetScriptCurve(curveBinding, path, assetsManager, globalManagerAssetsFileInstance),
                AssetClassID.SpriteRenderer => curveBinding["attribute"].AsUInt == 0
                    ? new EditableAnimationSpriteCurve(path)
                    : new EditableAnimationFieldBoundCurve(path, SpriteRendererFieldsByCrc32[curveBinding["attribute"].AsUInt], FieldCurveBindingType.SpriteRenderer),
                _ => throw new ArgumentOutOfRangeException()
            };
            editableClip.AnimationCurves.Add(editableCurve);
        }

        List<EditableAnimationCurve> curvesWithDimension = [];
        foreach (EditableAnimationCurve curve in editableClip.AnimationCurves)
        {
            curvesWithDimension.Add(curve);
            if (curve is not EditableAnimationTransformCurve)
                continue;
            curvesWithDimension.Add(curve);
            curvesWithDimension.Add(curve);
        }

        List<AssetPPtr> pPtrMapping = [];
        foreach (AssetTypeValueField pPtr in clip["m_ClipBindingConstant"]["pptrCurveMapping"]["Array"])
            pPtrMapping.Add(AssetPPtr.FromField(pPtr));

        AssetTypeValueField clipData = clip["m_MuscleClip"]["m_Clip"]["data"];
        AssetTypeValueField streamedClip = clipData["m_StreamedClip"];
        AssetTypeValueField streamedDataArray = streamedClip["data"]["Array"];
        List<StreamedFrame> frames = GetFramesInClip(streamedDataArray);
        ProcessStreamedFrames(frames, curvesWithDimension, pPtrMapping);
        ProcessConstants(clip, streamedClip, clipData, frames, curvesWithDimension, pPtrMapping);

        return editableClip;
    }

    private static List<StreamedFrame> GetFramesInClip(AssetTypeValueField streamedDataArray)
    {
        List<StreamedFrame> frames = [];
        for (int i = 0; i < streamedDataArray.Children.Count; i++)
        {
            float time = BitConverter.ToSingle(BitConverter.GetBytes(streamedDataArray[i].AsUInt), 0);
            i++;

            uint curveCount = streamedDataArray[i].AsUInt;
            StreamedFrame frame = new() { Time = time };
            for (int j = 0; j < curveCount; j++)
            {
                i++;
                uint bindingIndex = streamedDataArray[i].AsUInt;
                i++;
                float coefficientX = BitConverter.ToSingle(BitConverter.GetBytes(streamedDataArray[i].AsUInt), 0);
                i++;
                float coefficientY = BitConverter.ToSingle(BitConverter.GetBytes(streamedDataArray[i].AsUInt), 0);
                i++;
                float coefficientZ = BitConverter.ToSingle(BitConverter.GetBytes(streamedDataArray[i].AsUInt), 0);
                i++;
                float value = BitConverter.ToSingle(BitConverter.GetBytes(streamedDataArray[i].AsUInt), 0);

                StreamedCurveKey curveKey = new()
                {
                    BindingIndex = bindingIndex,
                    CoefficientX = coefficientX,
                    CoefficientY = coefficientY,
                    CoefficientZ = coefficientZ,
                    Value = value
                };
                frame.Curves.Add(curveKey);
            }
            frames.Add(frame);
        }

        return frames;
    }

    private static void ProcessStreamedFrames(List<StreamedFrame> frames, List<EditableAnimationCurve> curvesWithDimension, List<AssetPPtr> pPtrMapping)
    {
        // First frame is float.MinValue so it needs fixing
        if (frames.Count > 1)
            frames[0].Time = 0;
        // Last frame is dummy +Infinity
        int actualFrameCount = frames.Count - 1;
        for (int i = 0; i < actualFrameCount; i++)
        {
            StreamedFrame frame = frames[i];
            float time = frame.Time;
            bool isLastFrame = i == actualFrameCount - 1;
            for (int j = 0; j < frame.Curves.Count; j++)
            {
                StreamedCurveKey curveKey = frame.Curves[j];
                EditableAnimationCurve bindingWithDimension = curvesWithDimension[(int)curveKey.BindingIndex];
                switch (bindingWithDimension)
                {
                    case EditableAnimationFieldBoundCurve fieldBoundCurve:
                    {
                        if (i == 0)
                            continue;
                        StreamedCurveKey curve = frame.Curves[j];
                        if (!isLastFrame && TryGetNextFrame(
                                frames,
                                i,
                                curveKey.BindingIndex,
                                out StreamedFrame? nextFrame,
                                out int nextCurveIndex))
                        {
                            StreamedCurveKey nextCurve = nextFrame.Curves[nextCurveIndex];
                            CalculateSlopes(time, nextFrame.Time, curve, nextCurve);
                        }
                        EditableAnimationKeyframeFloat newKeyFrame = new(
                            frame.Time,
                            curve.InSlope,
                            curve.OutSlope,
                            curveKey.Value);
                        fieldBoundCurve.KeyFrames.Add(newKeyFrame);
                        break;
                    }
                    case EditableAnimationTransformCurve transformCurve:
                    {
                        if (i == 0)
                        {
                            j += 2;
                            continue;
                        }

                        List<float> inSlopes = [0, 0, 0];
                        List<float> outSlopes = [0, 0, 0];
                        List<float> values = [0, 0, 0];
                        for (int k = 0; k < 3; k++)
                        {
                            StreamedCurveKey curve = frame.Curves[j + k];
                            if (!isLastFrame && TryGetNextFrame(
                                    frames,
                                    i,
                                    curve.BindingIndex,
                                    out StreamedFrame? nextFrame,
                                    out int nextCurveIndex))
                            {
                                StreamedCurveKey nextCurve = nextFrame.Curves[nextCurveIndex];
                                CalculateSlopes(time, nextFrame.Time, curve, nextCurve);
                            }
                            inSlopes[k] = curve.InSlope;
                            outSlopes[k] = curve.OutSlope;
                            values[k] = curve.Value;
                        }
                        j += 2;

                        EditableAnimationKeyframeVector keyFrame = new(
                            time,
                            new(inSlopes[0], inSlopes[1], inSlopes[2]),
                            new(outSlopes[0], outSlopes[1], outSlopes[2]),
                            new(values[0], values[1], values[2]));
                        transformCurve.KeyFrames.Add(keyFrame);
                        break;
                    }
                    case EditableAnimationSpriteCurve spriteCurve:
                    {
                        EditableAnimationKeyframePPtr keyframePPtr = new(
                            frame.Time,
                            pPtrMapping[(int)curveKey.Value]);
                        spriteCurve.KeyFrames.Add(keyframePPtr);
                        break;
                    }
                }
            }
        }
    }

    private static EditableAnimationFieldBoundCurve GetScriptCurve(
        AssetTypeValueField curveBinding,
        string gameObjectPath,
        AssetsManager assetsManager,
        AssetsFileInstance globalManagerAssetsFileInstance)
    {
        AssetPPtr scriptPPtr = AssetPPtr.FromField(curveBinding["script"]);
        AssetFileInfo scriptFile = globalManagerAssetsFileInstance.file.GetAssetInfo(scriptPPtr.PathId);
        AssetTypeValueField script = assetsManager.GetBaseField(globalManagerAssetsFileInstance, scriptFile);
        string name = script["m_Name"].AsString;
        FieldCurveBindingType curveBindingType = (FieldCurveBindingType)Enum.Parse(typeof(FieldCurveBindingType), name);
        string fieldName = curveBindingType switch
        {
            FieldCurveBindingType.SpriteBounce => SpriteBounceFieldsByCrc32[curveBinding["attribute"].AsUInt],
            FieldCurveBindingType.MidPos => MidPosFieldsByCrc32[curveBinding["attribute"].AsUInt],
            _ => throw new ArgumentOutOfRangeException()
        };
        return new EditableAnimationFieldBoundCurve(gameObjectPath, fieldName, curveBindingType);
    }
    
    private static bool TryGetNextFrame(
        List<StreamedFrame> streamedFrames,
        int currentFrame,
        uint bindingIndex,
        [MaybeNullWhen(false)] out StreamedFrame nextFrame,
        out int nextCurveIndex)
    {
        for (int frameIndex = currentFrame + 1; frameIndex < streamedFrames.Count; frameIndex++)
        {
            nextFrame = streamedFrames[frameIndex];
            for (nextCurveIndex = 0; nextCurveIndex < nextFrame.Curves.Count; nextCurveIndex++)
            {
                StreamedCurveKey curve = nextFrame.Curves[nextCurveIndex];
                if (curve.BindingIndex == bindingIndex)
                {
                    return true;
                }
            }
        }
        nextFrame = null;
        nextCurveIndex = -1;
        return false;
    }

    private static void CalculateSlopes(float time, float nextTime, StreamedCurveKey currentKey, StreamedCurveKey nextKey)
    {
        if (currentKey.CoefficientX != 0 ||
            currentKey.CoefficientY != 0 ||
            currentKey.CoefficientZ != 0)
        {
            float dx = nextTime - time;
            currentKey.OutSlope = currentKey.CoefficientZ;
            nextKey.InSlope = 3 * currentKey.CoefficientX * (dx * dx)
                              + 2 * currentKey.CoefficientY * dx
                              + currentKey.CoefficientZ;
        }
        else
        {
            // ReSharper disable once CompareOfFloatsByEqualityOperator
            if (currentKey.Value != nextKey.Value)
                currentKey.OutSlope = float.PositiveInfinity;
        }
    }

    private static void ProcessConstants(
        AssetTypeValueField clip,
        AssetTypeValueField streamedClip,
        AssetTypeValueField clipData,
        List<StreamedFrame> frames,
        List<EditableAnimationCurve> curvesWithDimension,
        List<AssetPPtr> pPtrMapping)
    {
        AssetTypeValueField constantsData = clipData["m_ConstantClip"]["data"]["Array"];
        if (constantsData.Children.Count == 0)
            return;

        int streamedCurveCount = (int)streamedClip["curveCount"].AsUInt;
        float stopTime = clip["m_MuscleClip"]["m_StopTime"].AsFloat;
        List<float> constants = [];
        foreach (AssetTypeValueField data in constantsData)
            constants.Add(data.AsFloat);

        float lastFrameTime = GetLastConstantFrameTime(stopTime, frames, curvesWithDimension);
        for (int i = 0; i < constants.Count; i++)
        {
            EditableAnimationCurve bindingWithDimension = curvesWithDimension[i + streamedCurveCount];
            int frameCount = lastFrameTime == 0f ? 1 : 2;
            float frameTime = 0f;
            for (int j = 0; j < frameCount; j++)
            {
                switch (bindingWithDimension)
                {
                    case EditableAnimationFieldBoundCurve fieldBoundCurve:
                    {
                        float value = constants[i];
                        EditableAnimationKeyframeFloat newKeyFrame = new(
                            frameTime,
                            0,
                            0,
                            value);
                        fieldBoundCurve.KeyFrames.Add(newKeyFrame);
                        break;
                    }
                    case EditableAnimationSpriteCurve spriteCurve:
                    {
                        float value = constants[i];
                        EditableAnimationKeyframePPtr keyframePPtr = new(
                            frameTime,
                            pPtrMapping[(int)value]);
                        spriteCurve.KeyFrames.Add(keyframePPtr);
                        break;
                    }
                    case EditableAnimationTransformCurve transformCurve:
                    {
                        EditableAnimationKeyframeVector keyFrame = new(
                            frameTime,
                            Vector3.Zero,
                            Vector3.Zero,
                            new(constants[i + 0], constants[i + 1], constants[i + 2]));
                        transformCurve.KeyFrames.Add(keyFrame);
                        break;
                    }
                }
                frameTime += lastFrameTime;
            }
                
            if (bindingWithDimension is EditableAnimationTransformCurve)
                i += 2;
        }
    }

    private static float GetLastConstantFrameTime(float stopTime, List<StreamedFrame> frames, List<EditableAnimationCurve> curvesWithDimension)
    {
        float lastFrameTime = stopTime;
        if (lastFrameTime != 0f && frames.Count > 1)
        {
            int stopTimeIndex = (int)Math.Round(stopTime * 60);
            StreamedFrame lastStreamedFrame = frames[^2];
            int lastStreamedFrameIndex = lastStreamedFrame.Time > 0 ? (int)Math.Round(lastStreamedFrame.Time * 60) : 0;
            if (stopTimeIndex - lastStreamedFrameIndex == 1)
            {
                // check if last StreamedFrame has a PPtrCurve, because it adds 1 extra frame to MuscleClip.StopTime
                foreach (StreamedCurveKey curveKey in lastStreamedFrame.Curves)
                {
                    EditableAnimationCurve curve = curvesWithDimension[(int)curveKey.BindingIndex];
                    if (curve is not EditableAnimationSpriteCurve)
                        continue;
                    lastFrameTime = lastStreamedFrame.Time > 0 ? lastStreamedFrame.Time : 0f;
                    break;
                }
            }
        }

        return lastFrameTime;
    }
}
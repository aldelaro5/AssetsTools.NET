using System.Numerics;
using AssetRipper.Checksum;
using AssetsTools.NET;
using AssetsTools.NET.Extra;

namespace HelloWorld.Clip;

public static class AnimationClipSerializer
{
    private class StreamedCurveKey
    {
        public required uint BindingIndex { get; init; }
        public required double InSlope { get; init; }
        public required double OutSlope { get; init; }
        public required double Value { get; init; }
    }

    internal static void SerializeToUnity(
        EditableAnimationClip editableClip,
        AssetTypeValueField clipPrototype,
        AssetsFileInstance globalManagerAssetsFileInstance)
    {
        clipPrototype["m_Name"].AsString = editableClip.Name;
        clipPrototype["m_HasGenericRootTransform"].AsBool =
            editableClip.AnimationCurves.Any(x => x.GameObjectPath == "" && x is EditableAnimationTransformCurve);
        AssetTypeValueField events = clipPrototype["m_Events"]["Array"];
        foreach (EditableAnimationEvent animationEvent in editableClip.Events)
        {
            AssetTypeValueField newEvent = ValueBuilder.DefaultValueFieldFromArrayTemplate(events);
            animationEvent.SerializeToUnity(newEvent);
            events.Children.Add(newEvent);
        }

        List<EditableAnimationCurve> nonConstantCurves = [];
        List<EditableAnimationCurve> nonConstantCurvesWithDimensions = [];
        List<EditableAnimationCurve> constantCurves = [];
        foreach (EditableAnimationCurve animationCurve in editableClip.AnimationCurves)
        {
            bool isConstant;
            switch (animationCurve)
            {
                case EditableAnimationFieldBoundCurve fieldBoundCurve:
                    if (fieldBoundCurve.KeyFrames.Count == 0)
                        continue;
                    // ReSharper disable once CompareOfFloatsByEqualityOperator
                    isConstant = fieldBoundCurve.KeyFrames.All(x =>
                        x.Value == fieldBoundCurve.KeyFrames[0].Value &&
                        x is { InSlope: 0, OutSlope: 0 or Single.PositiveInfinity });
                    if (!isConstant)
                        nonConstantCurvesWithDimensions.Add(animationCurve);
                    break;
                case EditableAnimationSpriteCurve spriteCurve:
                    if (spriteCurve.KeyFrames.Count == 0)
                        continue;
                    // ReSharper disable once CompareOfFloatsByEqualityOperator
                    isConstant = spriteCurve.KeyFrames.All(x => Equals(
                        x.Value,
                        spriteCurve.KeyFrames[0].Value));
                    if (!isConstant)
                        nonConstantCurvesWithDimensions.Add(animationCurve);
                    break;
                case EditableAnimationTransformCurve transformCurve:
                    if (transformCurve.KeyFrames.Count == 0)
                        continue;
                    // ReSharper disable once CompareOfFloatsByEqualityOperator
                    isConstant = transformCurve.KeyFrames.All(x =>
                        x.Value == transformCurve.KeyFrames[0].Value &&
                        x.InSlope == Vector3.Zero && x.OutSlope == new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity));
                    if (!isConstant)
                    {
                        nonConstantCurvesWithDimensions.Add(animationCurve);
                        nonConstantCurvesWithDimensions.Add(animationCurve);
                        nonConstantCurvesWithDimensions.Add(animationCurve);
                    }

                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(animationCurve));
            }
            
            if (isConstant)
                constantCurves.Add(animationCurve);
            else
                nonConstantCurves.Add(animationCurve);
        }

        List<EditableAnimationCurve> orderedCurves =
        [
            .. nonConstantCurves,
            .. constantCurves
        ];
        AssetTypeValueField curveBindings = clipPrototype["m_ClipBindingConstant"]["genericBindings"]["Array"];
        foreach (EditableAnimationCurve animationCurve in orderedCurves)
        {
            AssetTypeValueField newBinding = ValueBuilder.DefaultValueFieldFromArrayTemplate(curveBindings);
            newBinding["path"].AsUInt = string.IsNullOrEmpty(animationCurve.GameObjectPath)
                ? 0
                : Crc32Algorithm.HashUTF8(animationCurve.GameObjectPath);

            switch (animationCurve)
            {
                case EditableAnimationFieldBoundCurve fieldBoundCurve:
                    newBinding["attribute"].AsUInt = Crc32Algorithm.HashUTF8(fieldBoundCurve.FieldName);
                    switch (fieldBoundCurve.CurveType)
                    {
                        case FieldCurveBindingType.GameObject:
                        case FieldCurveBindingType.SpriteRenderer:
                        case FieldCurveBindingType.MeshCollider:
                            newBinding["script"]["m_FileID"].AsInt = 0;
                            newBinding["script"]["m_PathID"].AsLong = 0;
                            break;
                        // TODO: stop hardcoding this
                        case FieldCurveBindingType.MidPos:
                            newBinding["script"]["m_FileID"].AsInt = 1;
                            newBinding["script"]["m_PathID"].AsLong = 163;
                            break;
                        case FieldCurveBindingType.SpriteBounce:
                            newBinding["script"]["m_FileID"].AsInt = 1;
                            newBinding["script"]["m_PathID"].AsLong = 162;
                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                    newBinding["typeID"].AsInt = fieldBoundCurve.CurveType switch
                    {
                        FieldCurveBindingType.GameObject => (int)AssetClassID.GameObject,
                        FieldCurveBindingType.MeshCollider => (int)AssetClassID.MeshCollider,
                        FieldCurveBindingType.MidPos => (int)AssetClassID.MonoBehaviour,
                        FieldCurveBindingType.SpriteBounce => (int)AssetClassID.MonoBehaviour,
                        FieldCurveBindingType.SpriteRenderer => (int)AssetClassID.SpriteRenderer,
                        _ => throw new ArgumentOutOfRangeException()
                    };
                    newBinding["customType"].AsByte = 0;
                    newBinding["isPPtrCurve"].AsBool = false;
                    break;
                case EditableAnimationSpriteCurve:
                    newBinding["attribute"].AsUInt = 0;
                    newBinding["script"]["m_FileID"].AsInt = 0;
                    newBinding["script"]["m_PathID"].AsLong = 0;
                    newBinding["typeID"].AsInt = (int)AssetClassID.SpriteRenderer;
                    newBinding["customType"].AsByte = 23;
                    newBinding["isPPtrCurve"].AsBool = true;
                    break;
                case EditableAnimationTransformCurve transformCurve:
                    newBinding["attribute"].AsUInt = (uint)TransformCurveType.Rotation;
                    newBinding["script"]["m_FileID"].AsInt = 0;
                    newBinding["script"]["m_PathID"].AsLong = 0;
                    newBinding["typeID"].AsInt = (int)AssetClassID.Transform;
                    newBinding["customType"].AsByte = (byte)(transformCurve.CurveType == TransformCurveType.Rotation ? 4 : 0);
                    newBinding["isPPtrCurve"].AsBool = false;
                    break;
            }
            curveBindings.Children.Add(newBinding);
            
            nonConstantCurvesWithDimensions.Add(animationCurve);
            if (animationCurve is EditableAnimationTransformCurve)
            {
                nonConstantCurvesWithDimensions.Add(animationCurve);
                nonConstantCurvesWithDimensions.Add(animationCurve);
            }
        }
        
        bool hasAnyCurveData = orderedCurves.Count > 0;
        bool onlyConstants = hasAnyCurveData
                             && nonConstantCurves.Count == 0
                             && constantCurves.Count > 0;
        float stopTime;
        int frameCount;
        float minFrameTime;
        if (!hasAnyCurveData)
        {
            stopTime = 1f;
            frameCount = 0;
            minFrameTime = 0f;
        }
        else if (onlyConstants)
        {
            stopTime = 0f;
            frameCount = 2;
            minFrameTime = 0f;
        }
        else
        {
            float maxFrameTime = nonConstantCurves.Max(x => x switch
            {
                EditableAnimationFieldBoundCurve fieldBoundCurve => fieldBoundCurve.KeyFrames.Max(f => f.TimeInSeconds),
                EditableAnimationSpriteCurve spriteCurve => spriteCurve.KeyFrames.Max(f => f.TimeInSeconds),
                EditableAnimationTransformCurve transformCurve => transformCurve.KeyFrames.Max(f => f.TimeInSeconds),
            });
            minFrameTime = nonConstantCurves.Min(x => x switch
            {
                EditableAnimationFieldBoundCurve fieldBoundCurve => fieldBoundCurve.KeyFrames.Min(f => f.TimeInSeconds),
                EditableAnimationSpriteCurve spriteCurve => spriteCurve.KeyFrames.Min(f => f.TimeInSeconds),
                EditableAnimationTransformCurve transformCurve => transformCurve.KeyFrames.Min(f => f.TimeInSeconds),
            });

            int maxFrame = (int)float.Round(maxFrameTime / 60f);
            int minFrame = (int)float.Round(minFrameTime / 60f);
            frameCount = int.Min(2, maxFrame - minFrame + 1);
            
            stopTime = maxFrameTime;
            // ReSharper disable once CompareOfFloatsByEqualityOperator
            bool lastFrameHasPPtrCurve = nonConstantCurves
                .OfType<EditableAnimationSpriteCurve>()
                .Any(x => x.KeyFrames.Any(f => f.TimeInSeconds == stopTime));
            if (lastFrameHasPPtrCurve)
                stopTime += 1f / 60f;
        }
        
        clipPrototype["m_MuscleClip"]["m_StopTime"].AsFloat = stopTime;
        clipPrototype["m_MuscleClip"]["m_AverageSpeed"]["x"].AsFloat = stopTime == 0 ? Single.NaN : 0;
        clipPrototype["m_MuscleClip"]["m_AverageSpeed"]["y"].AsFloat = stopTime == 0 ? Single.NaN : 0;
        clipPrototype["m_MuscleClip"]["m_AverageSpeed"]["z"].AsFloat = stopTime == 0 ? Single.NaN : 0;
        clipPrototype["m_MuscleClip"]["m_AverageAngularSpeed"].AsFloat = stopTime == 0 ? Single.NaN : 0;
        clipPrototype["m_MuscleClip"]["m_LoopTime"].AsBool = hasAnyCurveData;
        
        clipPrototype["m_MuscleClip"]["m_Clip"]["data"]["m_DenseClip"]["m_FrameCount"].AsInt = frameCount;
        clipPrototype["m_MuscleClip"]["m_Clip"]["data"]["m_DenseClip"]["m_SampleRate"].AsFloat = hasAnyCurveData ? 60f : 0f;
        clipPrototype["m_MuscleClip"]["m_Clip"]["data"]["m_DenseClip"]["m_BeginTime"].AsFloat = minFrameTime;

        AssetTypeValueField valueDeltas = clipPrototype["m_MuscleClip"]["m_ValueArrayDelta"]["Array"];
        foreach (EditableAnimationCurve curve in orderedCurves)
        {
            switch (curve)
            {
                case EditableAnimationFieldBoundCurve fieldBoundCurve:
                {
                    AssetTypeValueField newValueDelta = ValueBuilder.DefaultValueFieldFromArrayTemplate(valueDeltas);
                    newValueDelta["m_Start"].AsFloat = fieldBoundCurve.KeyFrames.Min(f => f.Value);
                    newValueDelta["m_Stop"].AsFloat = fieldBoundCurve.KeyFrames.Max(f => f.Value);
                    valueDeltas.Children.Add(newValueDelta);
                    break;
                }
                case EditableAnimationSpriteCurve spriteCurve:
                {
                    AssetTypeValueField newValueDelta = ValueBuilder.DefaultValueFieldFromArrayTemplate(valueDeltas);
                    newValueDelta["m_Start"].AsFloat = 0;
                    newValueDelta["m_Stop"].AsFloat = spriteCurve.KeyFrames.Select(x => x.Value).ToHashSet().Count - 1;
                    valueDeltas.Children.Add(newValueDelta);
                    break;
                }
                case EditableAnimationTransformCurve transformCurve:
                {
                    for (int j = 0; j < 3; j++)
                    {
                        AssetTypeValueField newValueDelta = ValueBuilder.DefaultValueFieldFromArrayTemplate(valueDeltas);
                        newValueDelta["m_Start"].AsFloat = transformCurve.KeyFrames.Min(f => f.Value[j]);
                        newValueDelta["m_Stop"].AsFloat = transformCurve.KeyFrames.Max(f => f.Value[j]);
                        valueDeltas.Children.Add(newValueDelta);
                    }
                    break;
                }
            }
        }

        int nextPPtrIndex = 0;
        Dictionary<AssetPPtr, int> pPtrs = [];
        Dictionary<double, List<StreamedCurveKey>> streamedFrames = [];
        for (var i = 0; i < nonConstantCurvesWithDimensions.Count; i++)
        {
            EditableAnimationCurve curve = nonConstantCurvesWithDimensions[i];
            switch (curve)
            {
                case EditableAnimationFieldBoundCurve fieldBoundCurve:
                    foreach (EditableAnimationKeyframeFloat keyframeFloat in fieldBoundCurve.KeyFrames.OrderBy(x => x.TimeInSeconds))
                    {
                        if (!streamedFrames.TryGetValue(keyframeFloat.TimeInSeconds, out List<StreamedCurveKey>? keyFrames))
                        {
                            streamedFrames[keyframeFloat.TimeInSeconds] = [];
                            keyFrames = streamedFrames[keyframeFloat.TimeInSeconds];
                        }
                        keyFrames.Add(new()
                        {
                            BindingIndex = (uint)i,
                            InSlope = keyframeFloat.InSlope,
                            OutSlope = keyframeFloat.OutSlope,
                            Value = keyframeFloat.Value
                        });
                    }
                    break;
                case EditableAnimationSpriteCurve spriteCurve:
                    foreach (EditableAnimationKeyframePPtr keyframePPtr in spriteCurve.KeyFrames.OrderBy(x => x.TimeInSeconds))
                    {
                        if (!streamedFrames.TryGetValue(keyframePPtr.TimeInSeconds, out List<StreamedCurveKey>? keyFrames))
                        {
                            streamedFrames[keyframePPtr.TimeInSeconds] = [];
                            keyFrames = streamedFrames[keyframePPtr.TimeInSeconds];
                        }

                        bool existingPPtr = pPtrs.TryGetValue(keyframePPtr.Value, out int index);
                        keyFrames.Add(new()
                        {
                            BindingIndex = (uint)i,
                            InSlope = 0,
                            OutSlope = 0,
                            Value = existingPPtr ? index : nextPPtrIndex
                        });
                        if (!existingPPtr)
                        {
                            pPtrs[keyframePPtr.Value] = nextPPtrIndex;
                            nextPPtrIndex++;
                        }
                    }
                    break;
                case EditableAnimationTransformCurve transformCurve:
                    foreach (EditableAnimationKeyframeVector keyframeVector in transformCurve.KeyFrames.OrderBy(x => x.TimeInSeconds))
                    {
                        if (!streamedFrames.TryGetValue(keyframeVector.TimeInSeconds, out List<StreamedCurveKey>? keyFrames))
                        {
                            streamedFrames[keyframeVector.TimeInSeconds] = [];
                            keyFrames = streamedFrames[keyframeVector.TimeInSeconds];
                        }
                        for (int j = 0; j < 3; j++)
                        {
                            keyFrames.Add(new()
                            {
                                BindingIndex = (uint)(i + j),
                                InSlope = keyframeVector.InSlope[j],
                                OutSlope = keyframeVector.OutSlope[j],
                                Value = keyframeVector.Value[j]
                            });
                        }
                    }

                    i += 2;
                    break;
            }
        }

        List<uint> rawStream = [];
        List<double> orderedFrameTimes = streamedFrames.Keys.OrderBy(x => x).ToList();
        for (var i = 0; i < orderedFrameTimes.Count; i++)
        {
            List<uint> rawKeyFrame = [];
            double frameTime = orderedFrameTimes[i];
            rawKeyFrame.Add(BitConverter.SingleToUInt32Bits((float)frameTime));
            List<StreamedCurveKey> curveKeys = streamedFrames[frameTime];
            rawKeyFrame.Add((uint)curveKeys.Count);
            foreach (StreamedCurveKey curveKey in curveKeys)
            {
                rawKeyFrame.Add(curveKey.BindingIndex);
                double? nextFrameTime = null;
                StreamedCurveKey? nextFrameCurve = null;
                for (int j = i + 1; j < orderedFrameTimes.Count; j++)
                {
                    double time = orderedFrameTimes[j];
                    List<StreamedCurveKey> streamedCurveKeys = streamedFrames[time];
                    StreamedCurveKey? foundCurveKey = streamedCurveKeys.SingleOrDefault(x => x.BindingIndex == curveKey.BindingIndex);
                    if (foundCurveKey is null)
                        continue;
                    nextFrameTime = time;
                    nextFrameCurve = foundCurveKey;
                    break;
                }

                if (nextFrameTime is not null && nextFrameCurve is not null)
                {
                    double dx = nextFrameTime.Value - frameTime;
                    double dy = nextFrameCurve.Value - curveKey.Value;
                    double nextInSlope = nextFrameCurve.InSlope;
                    double coefficientX = (-2 * dy + dx * (curveKey.OutSlope + nextInSlope))
                                          / (dx * dx * dx);
                    double coefficientY = (3 * dy - dx * (2 * curveKey.OutSlope + nextInSlope))
                                          / (dx * dx);
                    rawKeyFrame.Add(BitConverter.SingleToUInt32Bits((float)coefficientX));
                    rawKeyFrame.Add(BitConverter.SingleToUInt32Bits((float)coefficientY));
                }
                else
                {
                    rawKeyFrame.Add(0);
                    rawKeyFrame.Add(0);
                }

                // ReSharper disable once CompareOfFloatsByEqualityOperator
                double coefficientZ = curveKey.OutSlope == Double.PositiveInfinity
                    ? 0
                    : curveKey.OutSlope;
                rawKeyFrame.Add(BitConverter.SingleToUInt32Bits((float)coefficientZ));
                rawKeyFrame.Add(BitConverter.SingleToUInt32Bits((float)curveKey.Value));
            }

            if (frameTime == 0)
            {
                rawStream.Add(BitConverter.SingleToUInt32Bits(float.MinValue));
                rawStream.AddRange(rawKeyFrame.Skip(1));
            }
            rawStream.AddRange(rawKeyFrame);
        }

        if (hasAnyCurveData)
        {
            rawStream.Add(BitConverter.SingleToUInt32Bits(float.PositiveInfinity));
            rawStream.Add(0);
        }
        
        clipPrototype["m_MuscleClip"]["m_Clip"]["data"]["m_StreamedClip"]["curveCount"].AsUInt =
            streamedFrames.Count > 0 ? (uint)streamedFrames.Max(x => x.Value.Count) : 0;
        
        AssetTypeValueField streamData = clipPrototype["m_MuscleClip"]["m_Clip"]["data"]["m_StreamedClip"]["data"]["Array"];
        foreach (uint streamInt in rawStream)
        {
            AssetTypeValueField newInt = ValueBuilder.DefaultValueFieldFromArrayTemplate(streamData);
            newInt.AsUInt = streamInt;
            streamData.Children.Add(newInt);
        }
        
        AssetTypeValueField constants = clipPrototype["m_MuscleClip"]["m_Clip"]["data"]["m_ConstantClip"]["data"]["Array"];
        foreach (EditableAnimationCurve curve in constantCurves)
        {
            switch (curve)
            {
                case EditableAnimationFieldBoundCurve fieldBoundCurve:
                {
                    AssetTypeValueField newConstant = ValueBuilder.DefaultValueFieldFromArrayTemplate(constants);
                    newConstant.AsFloat = fieldBoundCurve.KeyFrames[0].Value;
                    constants.Children.Add(newConstant);
                    break;
                }
                case EditableAnimationSpriteCurve spriteCurve:
                {
                    AssetTypeValueField newConstant = ValueBuilder.DefaultValueFieldFromArrayTemplate(constants);
                    bool existingPPtr = pPtrs.TryGetValue(spriteCurve.KeyFrames[0].Value, out int index);
                    newConstant.AsFloat = existingPPtr ? index : nextPPtrIndex;
                    if (!existingPPtr)
                    {
                        pPtrs[spriteCurve.KeyFrames[0].Value] = nextPPtrIndex;
                        nextPPtrIndex++;
                    }
                    constants.Children.Add(newConstant);
                    break;
                }
                case EditableAnimationTransformCurve transformCurve:
                {
                    for (int j = 0; j < 3; j++)
                    {
                        AssetTypeValueField newConstant = ValueBuilder.DefaultValueFieldFromArrayTemplate(constants);
                        newConstant.AsFloat = transformCurve.KeyFrames[0].Value[j];
                        constants.Children.Add(newConstant);
                    }
                    break;
                }
            }
        }

        AssetTypeValueField pPtrMapping = clipPrototype["m_ClipBindingConstant"]["pptrCurveMapping"]["Array"];
        foreach (AssetPPtr pPtr in pPtrs.Keys)
        {
            AssetTypeValueField newPPtr = ValueBuilder.DefaultValueFieldFromArrayTemplate(pPtrMapping);
            newPPtr["m_FileID"].AsInt = pPtr.FileId;
            newPPtr["m_PathID"].AsLong = pPtr.PathId;
            newPPtr.Children.Add(newPPtr);
        }
        
        clipPrototype["m_MuscleClipSize"].AsUInt = (uint)
            (2528 + rawStream.Count * 4
                  + 4 * constants.Children.Count
                  + 8 * valueDeltas.Children.Count);
    }
}
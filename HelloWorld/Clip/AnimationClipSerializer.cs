using System.Numerics;
using AssetsTools.NET;
using AssetsTools.NET.Extra;

// ReSharper disable CompareOfFloatsByEqualityOperator

namespace HelloWorld.Clip;

public static class AnimationClipSerializer
{
    private class StreamedCurveKey
    {
        public required uint BindingIndex { get; init; }
        public required float InSlope { get; init; }
        public required float OutSlope { get; init; }
        public required float Value { get; init; }
    }

    internal static void SerializeToUnity(
        EditableAnimationClip editableClip,
        AssetTypeValueField clipPrototype,
        AssetsFileInstance globalManagerAssetsFileInstance)
    {
        clipPrototype["m_Name"].AsString = editableClip.Name;
        clipPrototype["m_HasGenericRootTransform"].AsBool = editableClip.AnimationCurves
            .Any(x => x.GameObjectPath == ""
                      && x is EditableAnimationTransformCurve transformCurve
                      && transformCurve.CurveType != TransformCurveType.Scale);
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
                    isConstant = false;
                    nonConstantCurvesWithDimensions.Add(animationCurve);
                    break;
                case EditableAnimationTransformCurve transformCurve:
                    if (transformCurve.KeyFrames.Count == 0)
                        continue;
                    // ReSharper disable once CompareOfFloatsByEqualityOperator
                    isConstant = transformCurve.KeyFrames.All(x =>
                        x.Value == transformCurve.KeyFrames[0].Value &&
                        x.InSlope == Vector3.Zero && 
                        x.OutSlope.X is 0 or Single.PositiveInfinity &&
                        x.OutSlope.Y is 0 or Single.PositiveInfinity &&
                        x.OutSlope.Z is 0 or Single.PositiveInfinity);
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
                : Crc32Algorithm.HashUtf8(animationCurve.GameObjectPath);

            switch (animationCurve)
            {
                case EditableAnimationFieldBoundCurve fieldBoundCurve:
                    newBinding["attribute"].AsUInt = Crc32Algorithm.HashUtf8(fieldBoundCurve.FieldName);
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
                    newBinding["attribute"].AsUInt = (uint)transformCurve.CurveType;
                    newBinding["script"]["m_FileID"].AsInt = 0;
                    newBinding["script"]["m_PathID"].AsLong = 0;
                    newBinding["typeID"].AsInt = (int)AssetClassID.Transform;
                    newBinding["customType"].AsByte = (byte)(transformCurve.CurveType == TransformCurveType.Rotation ? 4 : 0);
                    newBinding["isPPtrCurve"].AsBool = false;
                    break;
            }
            curveBindings.Children.Add(newBinding);
        }

        int nextPPtrIndex = 0;
        List<AssetPPtr> pPtrs = [];
        Dictionary<float, List<StreamedCurveKey>> streamedFrames = [];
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

                        StreamedCurveKey newCurveKey = new StreamedCurveKey()
                        {
                            BindingIndex = (uint)i,
                            InSlope = 0,
                            OutSlope = 0,
                            Value = nextPPtrIndex
                        };
                        keyFrames.Add(newCurveKey);
                        pPtrs.Add(keyframePPtr.Value);
                        nextPPtrIndex++;
                        keyframePPtr.MappedValue = newCurveKey.Value;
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
        
        clipPrototype["m_MuscleClip"]["m_Clip"]["data"]["m_StreamedClip"]["curveCount"].AsUInt =
            streamedFrames.Count > 0 ? (uint)streamedFrames.Max(x => x.Value.Count) : 0;
        List<uint> rawStream = [];

        if (streamedFrames.TryGetValue(0, out List<StreamedCurveKey>? firstFrameCurveKeys))
        {
            rawStream.Add(BitConverter.ToUInt32(BitConverter.GetBytes(float.MinValue), 0));
            rawStream.Add((uint)firstFrameCurveKeys.Count);
            foreach (StreamedCurveKey key in firstFrameCurveKeys)
            {
                rawStream.Add(key.BindingIndex);
                rawStream.Add(0);
                rawStream.Add(0);
                rawStream.Add(0);
                rawStream.Add(BitConverter.ToUInt32(BitConverter.GetBytes(key.Value), 0));
            }

            firstFrameCurveKeys.RemoveAll(x => nonConstantCurvesWithDimensions[(int)x.BindingIndex] is EditableAnimationSpriteCurve);
            if (firstFrameCurveKeys.Count == 0)
                streamedFrames.Remove(0);
        }
        
        List<float> orderedFrameTimes = streamedFrames.Keys.OrderBy(x => x).ToList();
        for (var i = 0; i < orderedFrameTimes.Count; i++)
        {
            List<uint> rawKeyFrame = [];
            float frameTime = orderedFrameTimes[i];
            rawKeyFrame.Add(BitConverter.ToUInt32(BitConverter.GetBytes(frameTime), 0));
            List<StreamedCurveKey> curveKeys = streamedFrames[frameTime];
            rawKeyFrame.Add((uint)curveKeys.Count);
            foreach (StreamedCurveKey curveKey in curveKeys)
            {
                rawKeyFrame.Add(curveKey.BindingIndex);
                float? nextFrameTime = null;
                StreamedCurveKey? nextFrameCurve = null;
                bool isCurvePPtr = nonConstantCurvesWithDimensions[(int)curveKey.BindingIndex] is EditableAnimationSpriteCurve;
                // ReSharper disable once CompareOfFloatsByEqualityOperator
                if (curveKey.OutSlope != float.PositiveInfinity && !isCurvePPtr)
                {
                    for (int j = i + 1; j < orderedFrameTimes.Count; j++)
                    {
                        float time = orderedFrameTimes[j];
                        List<StreamedCurveKey> streamedCurveKeys = streamedFrames[time];
                        StreamedCurveKey? foundCurveKey = streamedCurveKeys.SingleOrDefault(x => x.BindingIndex == curveKey.BindingIndex);
                        if (foundCurveKey is null)
                            continue;
                        nextFrameTime = time;
                        nextFrameCurve = foundCurveKey;
                        break;
                    }
                }

                if (nextFrameTime is not null && nextFrameCurve is not null)
                {
                    float dx = Math.Max(0.0001f, nextFrameTime.Value - frameTime);
                    float dy = nextFrameCurve.Value - curveKey.Value;
                    float nextInSlope = nextFrameCurve.InSlope;
                    float coefficientX = (-2 * dy + dx * (curveKey.OutSlope + nextInSlope))
                                          / (dx * dx * dx);
                    float coefficientY = (3 * dy - dx * (2 * curveKey.OutSlope + nextInSlope))
                                          / (dx * dx);
                    rawKeyFrame.Add(BitConverter.ToUInt32(BitConverter.GetBytes(coefficientX), 0));
                    rawKeyFrame.Add(BitConverter.ToUInt32(BitConverter.GetBytes(coefficientY), 0));
                }
                else
                {
                    rawKeyFrame.Add(0);
                    rawKeyFrame.Add(0);
                }

                // ReSharper disable once CompareOfFloatsByEqualityOperator
                float coefficientZ = curveKey.OutSlope == Double.PositiveInfinity
                    ? 0
                    : curveKey.OutSlope;
                rawKeyFrame.Add(BitConverter.ToUInt32(BitConverter.GetBytes(coefficientZ), 0));
                rawKeyFrame.Add(BitConverter.ToUInt32(BitConverter.GetBytes(curveKey.Value), 0));
            }

            rawStream.AddRange(rawKeyFrame);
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
            
            stopTime = maxFrameTime;
            bool lastFrameHasPPtrCurve = nonConstantCurves
                .OfType<EditableAnimationSpriteCurve>()
                .Any(x => x.KeyFrames.Any(f => f.TimeInSeconds == stopTime));
            if (lastFrameHasPPtrCurve)
                stopTime += 1f / 60f;
            float frameCountFloat = stopTime * 60f + 0.999999994f;
            frameCount = Math.Max(2, (int)frameCountFloat + 1);
        }
        
        clipPrototype["m_MuscleClip"]["m_StopTime"].AsFloat = stopTime;
        clipPrototype["m_MuscleClip"]["m_AverageSpeed"]["x"].AsFloat = stopTime == 0 ? Single.NaN : 0;
        clipPrototype["m_MuscleClip"]["m_AverageSpeed"]["y"].AsFloat = stopTime == 0 ? Single.NaN : 0;
        clipPrototype["m_MuscleClip"]["m_AverageSpeed"]["z"].AsFloat = stopTime == 0 ? Single.NaN : 0;
        clipPrototype["m_MuscleClip"]["m_AverageAngularSpeed"].AsFloat = stopTime == 0 ? Single.NaN : 0;
        clipPrototype["m_MuscleClip"]["m_LoopTime"].AsBool = hasAnyCurveData && editableClip.Loop;
        
        clipPrototype["m_MuscleClip"]["m_Clip"]["data"]["m_DenseClip"]["m_FrameCount"].AsInt = frameCount;
        clipPrototype["m_MuscleClip"]["m_Clip"]["data"]["m_DenseClip"]["m_SampleRate"].AsFloat = hasAnyCurveData ? 60f : 0f;
        clipPrototype["m_MuscleClip"]["m_Clip"]["data"]["m_DenseClip"]["m_BeginTime"].AsFloat = minFrameTime;

        if (hasAnyCurveData)
        {
            rawStream.Add(BitConverter.ToUInt32(BitConverter.GetBytes(float.PositiveInfinity), 0));
            rawStream.Add(0);
        }
        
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
                    newConstant.AsFloat = nextPPtrIndex;
                    pPtrs.Add(spriteCurve.KeyFrames[0].Value);
                    nextPPtrIndex++;
                    constants.Children.Add(newConstant);
                    foreach (EditableAnimationKeyframePPtr keyFrame in spriteCurve.KeyFrames)
                        keyFrame.MappedValue = newConstant.AsFloat;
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

        AssetTypeValueField valueDeltas = clipPrototype["m_MuscleClip"]["m_ValueArrayDelta"]["Array"];
        foreach (EditableAnimationCurve curve in orderedCurves)
        {
            switch (curve)
            {
                case EditableAnimationFieldBoundCurve fieldBoundCurve:
                {
                    AssetTypeValueField newValueDelta = ValueBuilder.DefaultValueFieldFromArrayTemplate(valueDeltas);
                    List<EditableAnimationKeyframeFloat> orderedFrames = fieldBoundCurve.KeyFrames.OrderBy(x => x.TimeInSeconds).ToList();
                    float start = orderedFrames[0].Value;
                    float stop = orderedFrames[^1].Value;
                    bool isConstant = constantCurves.IndexOf(curve) != -1;
                    newValueDelta["m_Start"].AsFloat = isConstant
                        ? start
                        : start == (float)-0.0 ? 0 : start;
                    newValueDelta["m_Stop"].AsFloat = isConstant
                        ? stop
                        : stop == (float)-0.0 ? 0 : stop;
                    valueDeltas.Children.Add(newValueDelta);
                    break;
                }
                case EditableAnimationSpriteCurve spriteCurve:
                {
                    AssetTypeValueField newValueDelta = ValueBuilder.DefaultValueFieldFromArrayTemplate(valueDeltas);
                    List<EditableAnimationKeyframePPtr> orderedFrames = spriteCurve.KeyFrames.OrderBy(x => x.TimeInSeconds).ToList();
                    float start = orderedFrames[0].MappedValue;
                    float stop = orderedFrames[^1].MappedValue;
                    newValueDelta["m_Start"].AsFloat = start;// == float.NegativeZero ? 0 : start;
                    newValueDelta["m_Stop"].AsFloat = stop;// == float.NegativeZero ? 0 : stop;
                    valueDeltas.Children.Add(newValueDelta);
                    break;
                }
                case EditableAnimationTransformCurve transformCurve:
                {
                    List<EditableAnimationKeyframeVector> orderedFrames = transformCurve.KeyFrames.OrderBy(x => x.TimeInSeconds).ToList();
                    for (int j = 0; j < 3; j++)
                    {
                        AssetTypeValueField newValueDelta = ValueBuilder.DefaultValueFieldFromArrayTemplate(valueDeltas);
                        float start = orderedFrames[0].Value[j];
                        float stop = orderedFrames[^1].Value[j];
                        bool isConstant = constantCurves.IndexOf(curve) != -1;
                        newValueDelta["m_Start"].AsFloat = isConstant
                            ? start
                            : start == (float)-0.0 ? 0 : start;
                        newValueDelta["m_Stop"].AsFloat = isConstant
                            ? stop
                            : stop == (float)-0.0 ? 0 : stop;
                        valueDeltas.Children.Add(newValueDelta);
                    }
                    break;
                }
            }
        }

        AssetTypeValueField pPtrMapping = clipPrototype["m_ClipBindingConstant"]["pptrCurveMapping"]["Array"];
        foreach (AssetPPtr pPtr in pPtrs)
        {
            AssetTypeValueField newPPtr = ValueBuilder.DefaultValueFieldFromArrayTemplate(pPtrMapping);
            newPPtr["m_FileID"].AsInt = pPtr.FileId;
            newPPtr["m_PathID"].AsLong = pPtr.PathId;
            pPtrMapping.Children.Add(newPPtr);
        }
        
        clipPrototype["m_MuscleClipSize"].AsUInt = streamData.Children.Count == 0
            ? 0
            : (uint)(2528 + rawStream.Count * 4
                          + 4 * constants.Children.Count
                          + 8 * valueDeltas.Children.Count);
    }
}
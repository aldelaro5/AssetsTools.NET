using AssetsTools.NET;
using AssetsTools.NET.Extra;
using HelloWorld.Clip.AnimationCurve;

// ReSharper disable CompareOfFloatsByEqualityOperator

namespace HelloWorld.Clip;

public class StreamedCurveKey
{
    public required uint BindingIndex { get; init; }
    public required float InSlope { get; init; }
    public required float OutSlope { get; init; }
    public required float Value { get; init; }
}

public static class AnimationClipSerializer
{
    public static void MakeClipPrototype(AssetTypeValueField clipBaseField)
    {
        clipBaseField["m_Name"].AsString = "";
        clipBaseField["m_MuscleClipSize"].AsUInt = 0;
        clipBaseField["m_HasGenericRootTransform"].AsBool = false;
        clipBaseField["m_Events"]["Array"].Children.Clear();

        AssetTypeValueField clipBindings = clipBaseField["m_ClipBindingConstant"];
        clipBindings["genericBindings"]["Array"].Children.Clear();
        clipBindings["pptrCurveMapping"]["Array"].Children.Clear();

        AssetTypeValueField muscleClip = clipBaseField["m_MuscleClip"];
        AssetTypeValueField averageSpeed = muscleClip["m_AverageSpeed"];
        averageSpeed["x"].AsFloat = float.NaN;
        averageSpeed["y"].AsFloat = float.NaN;
        averageSpeed["z"].AsFloat = float.NaN;
        muscleClip["m_StopTime"].AsFloat = 0f;
        muscleClip["m_AverageAngularSpeed"].AsFloat = float.NaN;
        muscleClip["m_ValueArrayDelta"]["Array"].Children.Clear();
        muscleClip["m_LoopTime"].AsBool = true;

        AssetTypeValueField clipData = muscleClip["m_Clip"]["data"];
        AssetTypeValueField streamedClip = clipData["m_StreamedClip"];
        streamedClip["data"]["Array"].Children.Clear();
        streamedClip["curveCount"].AsUInt = 0;
    
        clipData["m_ConstantClip"]["data"]["Array"].Children.Clear();

        AssetTypeValueField denseClip = clipData["m_DenseClip"];
        denseClip["m_FrameCount"].AsInt = 0;
        denseClip["m_SampleRate"].AsFloat = 0;
        denseClip["m_BeginTime"].AsFloat = 0;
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

        List<EditableAnimationCurve> constantCurves = editableClip.AnimationCurves
            .Where(x => x.GetKeyFrameTimes().Count > 0 && x.IsConstantCurve.Value)
            .ToList();
        List<EditableAnimationCurve> nonConstantCurves = editableClip.AnimationCurves
            .Where(x => x.GetKeyFrameTimes().Count > 0 && !x.IsConstantCurve.Value)
            .ToList();
        List<EditableAnimationCurve> orderedCurves =
        [
            .. nonConstantCurves,
            .. constantCurves
        ];
        List<EditableAnimationCurve> nonConstantCurvesWithDimensions = [];
        foreach (EditableAnimationCurve animationCurve in nonConstantCurves)
        {
            nonConstantCurvesWithDimensions.Add(animationCurve);
            if (animationCurve is EditableAnimationTransformCurve)
            {
                nonConstantCurvesWithDimensions.Add(animationCurve);
                nonConstantCurvesWithDimensions.Add(animationCurve);
            }
        }

        AssetTypeValueField clipBindingData = clipPrototype["m_ClipBindingConstant"];
        AssetTypeValueField curveBindings = clipBindingData["genericBindings"]["Array"];
        foreach (EditableAnimationCurve animationCurve in orderedCurves)
        {
            AssetTypeValueField newBinding = ValueBuilder.DefaultValueFieldFromArrayTemplate(curveBindings);
            animationCurve.SerializeBindingToUnity(newBinding);
            curveBindings.Children.Add(newBinding);
        }

        List<AssetPPtr> pPtrs = [];
        SortedList<float, List<StreamedCurveKey>> streamedFrames = [];
        for (var i = 0; i < nonConstantCurvesWithDimensions.Count; i++)
        {
            EditableAnimationCurve curve = nonConstantCurvesWithDimensions[i];
            curve.AddKeyFramesToStreamedFrames(i, streamedFrames, pPtrs);
            if (curve is EditableAnimationTransformCurve)
                i += 2;
        }

        AssetTypeValueField muscleClip = clipPrototype["m_MuscleClip"];
        AssetTypeValueField clipDataInMuscleClip = muscleClip["m_Clip"]["data"];
        AssetTypeValueField streamedClip = clipDataInMuscleClip["m_StreamedClip"];
        streamedClip["curveCount"].AsUInt = streamedFrames.Count > 0
            ? (uint)streamedFrames.Max(x => x.Value.Count)
            : 0;
        
        bool hasAnyCurveData = orderedCurves.Count > 0;
        bool onlyConstants = hasAnyCurveData && orderedCurves.All(x => x.IsConstantCurve.Value);
        List<uint> rawStream = BuildClipStreamData(streamedFrames, nonConstantCurvesWithDimensions);
        if (hasAnyCurveData)
        {
            rawStream.Add(BitConverter.ToUInt32(BitConverter.GetBytes(float.PositiveInfinity), 0));
            rawStream.Add(0);
        }
        FillGeneralClipInfo(
            editableClip,
            muscleClip,
            clipDataInMuscleClip,
            hasAnyCurveData,
            onlyConstants,
            nonConstantCurves);
        
        AssetTypeValueField streamData = streamedClip["data"]["Array"];
        foreach (uint streamInt in rawStream)
        {
            AssetTypeValueField newInt = ValueBuilder.DefaultValueFieldFromArrayTemplate(streamData);
            newInt.AsUInt = streamInt;
            streamData.Children.Add(newInt);
        }

        AssetTypeValueField constants = clipDataInMuscleClip["m_ConstantClip"]["data"]["Array"];
        foreach (EditableAnimationCurve curve in constantCurves)
            curve.FillConstants(constants, pPtrs);

        AssetTypeValueField valueDeltas = muscleClip["m_ValueArrayDelta"]["Array"];
        foreach (EditableAnimationCurve curve in orderedCurves)
            curve.FillValueDeltas(valueDeltas);

        AssetTypeValueField pPtrMapping = clipBindingData["pptrCurveMapping"]["Array"];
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

    private static List<uint> BuildClipStreamData(
        SortedList<float, List<StreamedCurveKey>> streamedFrames,
        List<EditableAnimationCurve> nonConstantCurvesWithDimensions)
    {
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
        
        IList<float> orderedFrameTimes = streamedFrames.Keys;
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
                float coefficientZ = curveKey.OutSlope == double.PositiveInfinity
                    ? 0
                    : curveKey.OutSlope;
                rawKeyFrame.Add(BitConverter.ToUInt32(BitConverter.GetBytes(coefficientZ), 0));
                rawKeyFrame.Add(BitConverter.ToUInt32(BitConverter.GetBytes(curveKey.Value), 0));
            }

            rawStream.AddRange(rawKeyFrame);
        }
        return rawStream;
    }

    private static void FillGeneralClipInfo(
        EditableAnimationClip editableClip,
        AssetTypeValueField muscleClip,
        AssetTypeValueField clipDataInMuscleClip,
        bool hasAnyCurveData,
        bool onlyConstants,
        List<EditableAnimationCurve> nonConstantCurves)
    {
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
            int maxFrameNumber = nonConstantCurves.Max(x => x.GetKeyFrameTimes().Max());
            float maxFrameTime = maxFrameNumber / 60f;
            minFrameTime = nonConstantCurves.Min(x => x.GetKeyFrameTimes().Min()) / 60f;
            
            stopTime = maxFrameTime;
            bool lastFrameHasPPtrCurve = nonConstantCurves
                .OfType<EditableAnimationSpriteCurve>()
                .Any(x => x.KeyFrames.ContainsKey(maxFrameNumber));
            if (lastFrameHasPPtrCurve)
                stopTime += 1f / 60f;
            float frameCountFloat = stopTime * 60f + 0.999999994f;
            frameCount = Math.Max(2, (int)frameCountFloat + 1);
        }
        
        muscleClip["m_StopTime"].AsFloat = stopTime;
        AssetTypeValueField averageSpeed = muscleClip["m_AverageSpeed"];
        averageSpeed[0].AsFloat = stopTime == 0 ? float.NaN : 0;
        averageSpeed[1].AsFloat = stopTime == 0 ? float.NaN : 0;
        averageSpeed[2].AsFloat = stopTime == 0 ? float.NaN : 0;
        muscleClip["m_AverageAngularSpeed"].AsFloat = stopTime == 0 ? float.NaN : 0;
        muscleClip["m_LoopTime"].AsBool = hasAnyCurveData && editableClip.Loop;

        AssetTypeValueField denseClip = clipDataInMuscleClip["m_DenseClip"];
        denseClip["m_FrameCount"].AsInt = frameCount;
        denseClip["m_SampleRate"].AsFloat = hasAnyCurveData ? 60f : 0f;
        denseClip["m_BeginTime"].AsFloat = minFrameTime;
    }
}
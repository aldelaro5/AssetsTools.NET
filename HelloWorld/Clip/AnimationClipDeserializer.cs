using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using AssetsTools.NET;
using AssetsTools.NET.Extra;
using HelloWorld.Clip.AnimationCurve;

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
            EditableAnimationCurve editableCurve = EditableAnimationCurve.ReadCurveFromSerialized(assetsManager, globalManagerAssetsFileInstance, cachedCrc32, curveBinding);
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
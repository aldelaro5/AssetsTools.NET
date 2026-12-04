using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using AssetsTools.NET;
using AssetsTools.NET.Extra;
using HelloWorld.Clip.AnimationCurve;

namespace HelloWorld.Clip;

internal class SerializedStreamedFrame
{
    internal required float Time { get; set; }
    internal List<SerializedCurveKey> Curves { get; } = [];
}
    
internal class SerializedCurveKey
{
    internal required uint BindingIndex { get; init; }
    internal required float CoefficientX { get; init; }
    internal required float CoefficientY { get; init; }
    internal required float CoefficientZ { get; init; }
    internal float InSlope { get; set; }
    internal float OutSlope { get; set; }
    internal required float Value { get; init; }
}

internal static class AnimationClipDeserializer
{
    internal static EditableAnimationClip ReadFromSerialized(
        AssetPPtr clipPptr,
        AssetTypeValueField clip,
        AssetsManager assetsManager,
        AssetsFileInstance globalManagerAssetsFileInstance)
    {
        EditableAnimationClip editableClip = new(clip["m_Name"].AsString);
        editableClip.OriginalPptr = clipPptr;
        AssetTypeValueField muscleClip = clip["m_MuscleClip"];
        editableClip.Loop = muscleClip["m_LoopTime"].AsBool;
        foreach (AssetTypeValueField animationEvent in clip["m_Events"]["Array"])
        {
            EditableAnimationEvent newAnimationEvent = EditableAnimationEvent.ReadFromSerialized(animationEvent);
            editableClip.Events.Add(newAnimationEvent);
        }

        AssetTypeValueField clipBindingData = clip["m_ClipBindingConstant"];
        foreach (AssetTypeValueField curveBinding in clipBindingData["genericBindings"]["Array"])
        {
            EditableAnimationCurve editableCurve = EditableAnimationCurve.ReadCurveFromSerialized(assetsManager, globalManagerAssetsFileInstance, curveBinding);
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
        foreach (AssetTypeValueField pPtr in clipBindingData["pptrCurveMapping"]["Array"])
            pPtrMapping.Add(AssetPPtr.FromField(pPtr));

        AssetTypeValueField clipData = muscleClip["m_Clip"]["data"];
        AssetTypeValueField streamedClip = clipData["m_StreamedClip"];
        AssetTypeValueField streamedDataArray = streamedClip["data"]["Array"];
        List<SerializedStreamedFrame> frames = GetFramesInClip(streamedDataArray);
        ProcessStreamedFrames(frames, curvesWithDimension, pPtrMapping);
        ProcessConstants(muscleClip, streamedClip, clipData, frames, curvesWithDimension, pPtrMapping);

        return editableClip;
    }

    private static List<SerializedStreamedFrame> GetFramesInClip(AssetTypeValueField streamedDataArray)
    {
        List<SerializedStreamedFrame> frames = [];
        for (int i = 0; i < streamedDataArray.Children.Count; i++)
        {
            float time = BitConverter.ToSingle(BitConverter.GetBytes(streamedDataArray[i].AsUInt), 0);
            i++;

            uint curveCount = streamedDataArray[i].AsUInt;
            SerializedStreamedFrame frame = new() { Time = time };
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

                SerializedCurveKey curveKey = new()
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

    private static void ProcessStreamedFrames(List<SerializedStreamedFrame> frames, List<EditableAnimationCurve> curvesWithDimension, List<AssetPPtr> pPtrMapping)
    {
        // First frame is float.MinValue so it needs fixing
        if (frames.Count > 1)
            frames[0].Time = 0;
        // Last frame is dummy +Infinity
        int actualFrameCount = frames.Count - 1;
        for (int i = 0; i < actualFrameCount; i++)
        {
            SerializedStreamedFrame frame = frames[i];
            bool isLastFrame = i == actualFrameCount - 1;
            for (int j = 0; j < frame.Curves.Count; j++)
            {
                SerializedCurveKey curveKey = frame.Curves[j];
                EditableAnimationCurve bindingWithDimension = curvesWithDimension[(int)curveKey.BindingIndex];
                switch (bindingWithDimension)
                {
                    case EditableAnimationFieldBoundCurve fieldBoundCurve:
                    {
                        if (i == 0)
                            continue;
                        SerializedCurveKey curve = frame.Curves[j];
                        if (!isLastFrame && TryGetNextFrame(
                                frames,
                                i,
                                curveKey.BindingIndex,
                                out SerializedStreamedFrame? nextFrame,
                                out int nextCurveIndex))
                        {
                            SerializedCurveKey nextCurve = nextFrame.Curves[nextCurveIndex];
                            CalculateSlopes(frame.Time, nextFrame.Time, curve, nextCurve);
                        }
                        EditableAnimationKeyframeFloat newKeyFrame = new(
                            curve.InSlope,
                            curve.OutSlope,
                            curveKey.Value);
                        fieldBoundCurve.KeyFrames[(int)Math.Round(frame.Time * 60f)] = newKeyFrame;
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
                            SerializedCurveKey curve = frame.Curves[j + k];
                            if (!isLastFrame && TryGetNextFrame(
                                    frames,
                                    i,
                                    curve.BindingIndex,
                                    out SerializedStreamedFrame? nextFrame,
                                    out int nextCurveIndex))
                            {
                                SerializedCurveKey nextCurve = nextFrame.Curves[nextCurveIndex];
                                CalculateSlopes(frame.Time, nextFrame.Time, curve, nextCurve);
                            }
                            inSlopes[k] = curve.InSlope;
                            outSlopes[k] = curve.OutSlope;
                            values[k] = curve.Value;
                        }
                        j += 2;

                        EditableAnimationKeyframeVector keyFrame = new(
                            new(inSlopes[0], inSlopes[1], inSlopes[2]),
                            new(outSlopes[0], outSlopes[1], outSlopes[2]),
                            new(values[0], values[1], values[2]));
                        transformCurve.KeyFrames[(int)Math.Round(frame.Time * 60f)] = keyFrame;
                        break;
                    }
                    case EditableAnimationSpriteCurve spriteCurve:
                    {
                        EditableAnimationKeyframePPtr keyframePPtr = new(pPtrMapping[(int)curveKey.Value]);
                        spriteCurve.KeyFrames[(int)Math.Round(frame.Time * 60f)] = keyframePPtr;
                        break;
                    }
                }
            }
        }
    }

    private static bool TryGetNextFrame(
        List<SerializedStreamedFrame> streamedFrames,
        int currentFrame,
        uint bindingIndex,
        [MaybeNullWhen(false)] out SerializedStreamedFrame nextFrame,
        out int nextCurveIndex)
    {
        for (int frameIndex = currentFrame + 1; frameIndex < streamedFrames.Count; frameIndex++)
        {
            nextFrame = streamedFrames[frameIndex];
            for (nextCurveIndex = 0; nextCurveIndex < nextFrame.Curves.Count; nextCurveIndex++)
            {
                SerializedCurveKey curve = nextFrame.Curves[nextCurveIndex];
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

    private static void CalculateSlopes(float time, float nextTime, SerializedCurveKey currentKey, SerializedCurveKey nextKey)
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
        AssetTypeValueField muscleClip,
        AssetTypeValueField streamedClip,
        AssetTypeValueField clipData,
        List<SerializedStreamedFrame> frames,
        List<EditableAnimationCurve> curvesWithDimension,
        List<AssetPPtr> pPtrMapping)
    {
        AssetTypeValueField constantsData = clipData["m_ConstantClip"]["data"]["Array"];
        if (constantsData.Children.Count == 0)
            return;

        int streamedCurveCount = (int)streamedClip["curveCount"].AsUInt;
        float stopTime = muscleClip["m_StopTime"].AsFloat;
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
                            0,
                            0,
                            value);
                        fieldBoundCurve.KeyFrames.Add((int)Math.Round(frameTime * 60f), newKeyFrame);
                        break;
                    }
                    case EditableAnimationSpriteCurve spriteCurve:
                    {
                        float value = constants[i];
                        EditableAnimationKeyframePPtr keyframePPtr = new(pPtrMapping[(int)value]);
                        spriteCurve.KeyFrames.Add((int)Math.Round(frameTime * 60f), keyframePPtr);
                        break;
                    }
                    case EditableAnimationTransformCurve transformCurve:
                    {
                        EditableAnimationKeyframeVector keyFrame = new(
                            Vector3.Zero,
                            Vector3.Zero,
                            new(constants[i + 0], constants[i + 1], constants[i + 2]));
                        transformCurve.KeyFrames.Add((int)Math.Round(frameTime * 60f), keyFrame);
                        break;
                    }
                }
                frameTime += lastFrameTime;
            }
                
            if (bindingWithDimension is EditableAnimationTransformCurve)
                i += 2;
        }
    }

    private static float GetLastConstantFrameTime(float stopTime, List<SerializedStreamedFrame> frames, List<EditableAnimationCurve> curvesWithDimension)
    {
        float lastFrameTime = stopTime;
        if (lastFrameTime != 0f && frames.Count > 1)
        {
            int stopTimeIndex = (int)Math.Round(stopTime * 60);
            SerializedStreamedFrame lastStreamedFrame = frames[^2];
            int lastStreamedFrameIndex = lastStreamedFrame.Time > 0 ? (int)Math.Round(lastStreamedFrame.Time * 60) : 0;
            if (stopTimeIndex - lastStreamedFrameIndex == 1)
            {
                // check if last StreamedFrame has a PPtrCurve, because it adds 1 extra frame to MuscleClip.StopTime
                foreach (SerializedCurveKey curveKey in lastStreamedFrame.Curves)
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
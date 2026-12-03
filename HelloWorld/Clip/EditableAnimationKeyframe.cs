using System.Numerics;
using AssetsTools.NET;

namespace HelloWorld.Clip;

public closed class EditableAnimationKeyframe
{
    public float TimeInSeconds { get; set; }
    internal abstract void AddDataToStreamedFrames(
        int baseBindingIndex,
        List<StreamedCurveKey> streamedCurveKeys,
        List<AssetPPtr> pPtrMapping);
    
    protected EditableAnimationKeyframe(float timeInSeconds)
    {
        TimeInSeconds = timeInSeconds;
    }
}

public class EditableAnimationKeyframeFloat : EditableAnimationKeyframe
{
    public float InSlope { get; set; }
    public float OutSlope { get; set; }
    public float Value { get; set; }

    public EditableAnimationKeyframeFloat(
        float timeInSeconds,
        float inSlope,
        float outSlope,
        float value) : base(timeInSeconds)
    {
        InSlope = inSlope;
        OutSlope = outSlope;
        Value = value;
    }

    internal override void AddDataToStreamedFrames(
        int baseBindingIndex,
        List<StreamedCurveKey> streamedCurveKeys,
        List<AssetPPtr> pPtrMapping)
    {
        streamedCurveKeys.Add(new()
        {
            BindingIndex = (uint)baseBindingIndex,
            InSlope = InSlope,
            OutSlope = OutSlope,
            Value = Value
        });
    }
}

public class EditableAnimationKeyframeVector : EditableAnimationKeyframe
{
    public Vector3 InSlope { get; set; }
    public Vector3 OutSlope { get; set; }
    public Vector3 Value { get; set; }

    public EditableAnimationKeyframeVector(
        float timeInSeconds,
        Vector3 inSlope,
        Vector3 outSlope,
        Vector3 value) : base(timeInSeconds)
    {
        InSlope = inSlope;
        OutSlope = outSlope;
        Value = value;
    }

    internal override void AddDataToStreamedFrames(
        int baseBindingIndex,
        List<StreamedCurveKey> streamedCurveKeys,
        List<AssetPPtr> pPtrMapping)
    {
        for (int j = 0; j < 3; j++)
        {
            streamedCurveKeys.Add(new()
            {
                BindingIndex = (uint)(baseBindingIndex + j),
                InSlope = InSlope[j],
                OutSlope = OutSlope[j],
                Value = Value[j]
            });
        }
    }
}

public class EditableAnimationKeyframePPtr : EditableAnimationKeyframe
{
    public AssetPPtr Value { get; set; }
    internal float MappedValue { get; set; }

    public EditableAnimationKeyframePPtr(float timeInSeconds, AssetPPtr value)
        : base(timeInSeconds)
    {
        Value = value;
    }

    internal override void AddDataToStreamedFrames(
        int baseBindingIndex,
        List<StreamedCurveKey> streamedCurveKeys,
        List<AssetPPtr> pPtrMapping)
    {
        StreamedCurveKey newCurveKey = new()
        {
            BindingIndex = (uint)baseBindingIndex,
            InSlope = 0,
            OutSlope = 0,
            Value = pPtrMapping.Count
        };
        streamedCurveKeys.Add(newCurveKey);
        pPtrMapping.Add(Value);
        MappedValue = newCurveKey.Value;
    }
}
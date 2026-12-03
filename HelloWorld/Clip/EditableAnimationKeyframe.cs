using System.Numerics;
using AssetsTools.NET;

namespace HelloWorld.Clip;

public class EditableAnimationKeyframeFloat
{
    public float InSlope { get; set; }
    public float OutSlope { get; set; }
    public float Value { get; set; }

    public EditableAnimationKeyframeFloat(
        float inSlope,
        float outSlope,
        float value)
    {
        InSlope = inSlope;
        OutSlope = outSlope;
        Value = value;
    }

    internal void AddDataToStreamedFrames(
        int baseBindingIndex,
        List<StreamedCurveKey> streamedCurveKeys)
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

public class EditableAnimationKeyframeVector
{
    public Vector3 InSlope { get; set; }
    public Vector3 OutSlope { get; set; }
    public Vector3 Value { get; set; }

    public EditableAnimationKeyframeVector(
        Vector3 inSlope,
        Vector3 outSlope,
        Vector3 value)
    {
        InSlope = inSlope;
        OutSlope = outSlope;
        Value = value;
    }

    internal void AddDataToStreamedFrames(
        int baseBindingIndex,
        List<StreamedCurveKey> streamedCurveKeys)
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

public class EditableAnimationKeyframePPtr
{
    public AssetPPtr Value { get; set; }
    internal float MappedValue { get; set; }

    public EditableAnimationKeyframePPtr(AssetPPtr value)
    {
        Value = value;
    }

    internal void AddDataToStreamedFrames(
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
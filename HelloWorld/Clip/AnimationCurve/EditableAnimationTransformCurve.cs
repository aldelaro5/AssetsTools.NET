using System.Numerics;
using AssetsTools.NET;
using AssetsTools.NET.Extra;

namespace HelloWorld.Clip.AnimationCurve;

public enum TransformCurveType
{
    Position = 1,
    Scale = 3,
    Rotation = 4
}

public class EditableAnimationTransformCurve : EditableAnimationCurve
{
    public TransformCurveType CurveType { get; set; }

    internal override IReadOnlyList<float> GetKeyFrameTimes() => KeyFrames
        .Select(x => x.TimeInSeconds)
        .ToList()
        .AsReadOnly();

    internal override Lazy<bool> IsConstantCurve => new(() => KeyFrames.All(x =>
        x.Value == KeyFrames[0].Value &&
        x.InSlope == Vector3.Zero &&
        x.OutSlope.X is 0 or float.PositiveInfinity &&
        x.OutSlope.Y is 0 or float.PositiveInfinity &&
        x.OutSlope.Z is 0 or float.PositiveInfinity));

    internal override void FillConstants(AssetTypeValueField constantsArray, List<AssetPPtr> pPtrMapping)
    {
        for (int j = 0; j < 3; j++)
        {
            AssetTypeValueField newConstant = ValueBuilder.DefaultValueFieldFromArrayTemplate(constantsArray);
            newConstant.AsFloat = KeyFrames[0].Value[j];
            constantsArray.Children.Add(newConstant);
        }
    }

    internal override void FillValueDeltas(AssetTypeValueField valueDeltasArray)
    {
        List<EditableAnimationKeyframeVector> orderedFrames = KeyFrames.OrderBy(x => x.TimeInSeconds).ToList();
        for (int j = 0; j < 3; j++)
        {
            AssetTypeValueField newValueDelta = ValueBuilder.DefaultValueFieldFromArrayTemplate(valueDeltasArray);
            float start = orderedFrames[0].Value[j];
            float stop = orderedFrames[^1].Value[j];
            bool isConstant = IsConstantCurve.Value;
            newValueDelta["m_Start"].AsFloat = isConstant
                ? start
                : start == (float)-0.0 ? 0 : start;
            newValueDelta["m_Stop"].AsFloat = isConstant
                ? stop
                : stop == (float)-0.0 ? 0 : stop;
            valueDeltasArray.Children.Add(newValueDelta);
        }
    }

    internal override void AddKeyFramesToStreamedFrames(
        int baseBindingIndex,
        Dictionary<float, List<StreamedCurveKey>> streamedFrames,
        List<AssetPPtr> pPtrMapping)
    {
        foreach (EditableAnimationKeyframeVector keyframeVector in KeyFrames.OrderBy(x => x.TimeInSeconds))
        {
            if (!streamedFrames.TryGetValue(keyframeVector.TimeInSeconds, out List<StreamedCurveKey>? keyFrames))
            {
                streamedFrames[keyframeVector.TimeInSeconds] = [];
                keyFrames = streamedFrames[keyframeVector.TimeInSeconds];
            }
            keyframeVector.AddDataToStreamedFrames(baseBindingIndex, keyFrames, pPtrMapping);
        }
    }

    public List<EditableAnimationKeyframeVector> KeyFrames { get; } = [];
    public EditableAnimationTransformCurve(string gameObjectPath, TransformCurveType curveType)
        : base(gameObjectPath)
    {
        CurveType = curveType;
    }

    internal override void SerializeBindingToUnity(AssetTypeValueField newBinding)
    {
        base.SerializeBindingToUnity(newBinding);
        newBinding["attribute"].AsUInt = (uint)CurveType;
        newBinding["script"]["m_FileID"].AsInt = 0;
        newBinding["script"]["m_PathID"].AsLong = 0;
        newBinding["typeID"].AsInt = (int)AssetClassID.Transform;
        newBinding["customType"].AsByte = (byte)(CurveType == TransformCurveType.Rotation ? 4 : 0);
        newBinding["isPPtrCurve"].AsBool = false;
    }
}
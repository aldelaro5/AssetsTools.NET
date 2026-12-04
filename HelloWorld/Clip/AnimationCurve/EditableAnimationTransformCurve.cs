using System.Numerics;
using AssetsTools.NET;
using AssetsTools.NET.Extra;

// ReSharper disable CompareOfFloatsByEqualityOperator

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
    public SortedList<int, EditableAnimationKeyframeVector> KeyFrames { get; } = [];
    public EditableAnimationTransformCurve(string gameObjectPath, TransformCurveType curveType)
        : base(gameObjectPath)
    {
        CurveType = curveType;
    }

    internal override IList<int> GetKeyFrameTimes() => KeyFrames.Keys;

    internal override Lazy<bool> IsConstantCurve => new(() => KeyFrames.Values.All(x =>
        x.Value == KeyFrames.Values[0].Value &&
        x.InSlope == Vector3.Zero &&
        x.OutSlope.X is 0 or float.PositiveInfinity &&
        x.OutSlope.Y is 0 or float.PositiveInfinity &&
        x.OutSlope.Z is 0 or float.PositiveInfinity));

    internal override void FillConstants(AssetTypeValueField constantsArray, List<AssetPPtr> pPtrMapping)
    {
        for (int j = 0; j < 3; j++)
        {
            AssetTypeValueField newConstant = ValueBuilder.DefaultValueFieldFromArrayTemplate(constantsArray);
            newConstant.AsFloat = KeyFrames.Values[0].Value[j];
            constantsArray.Children.Add(newConstant);
        }
    }

    internal override void FillValueDeltas(AssetTypeValueField valueDeltasArray)
    {
        IList<EditableAnimationKeyframeVector> orderedFrames = KeyFrames.Values;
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
        IDictionary<float, List<StreamedCurveKey>> streamedFrames,
        List<AssetPPtr> pPtrMapping)
    {
        foreach (KeyValuePair<int, EditableAnimationKeyframeVector> keyframeVector in KeyFrames)
        {
            float timeInSeconds = keyframeVector.Key / 60f;
            if (!streamedFrames.TryGetValue(timeInSeconds, out List<StreamedCurveKey>? keyFrames))
            {
                streamedFrames[timeInSeconds] = [];
                keyFrames = streamedFrames[timeInSeconds];
            }
            keyframeVector.Value.AddDataToStreamedFrames(baseBindingIndex, keyFrames);
        }
    }

    internal override void SerializeBindingToUnity(
        AssetTypeValueField newBinding,
        Dictionary<string, AssetPPtr> scriptNamesToPPtrs)
    {
        base.SerializeBindingToUnity(newBinding, scriptNamesToPPtrs);
        newBinding["attribute"].AsUInt = (uint)CurveType;
        AssetTypeValueField script = newBinding["script"];
        script["m_FileID"].AsInt = 0;
        script["m_PathID"].AsLong = 0;
        newBinding["typeID"].AsInt = (int)AssetClassID.Transform;
        newBinding["customType"].AsByte = (byte)(CurveType == TransformCurveType.Rotation ? 4 : 0);
        newBinding["isPPtrCurve"].AsBool = false;
    }
}
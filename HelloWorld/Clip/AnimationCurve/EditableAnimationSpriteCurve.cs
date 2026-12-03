using AssetsTools.NET;
using AssetsTools.NET.Extra;

namespace HelloWorld.Clip.AnimationCurve;

public class EditableAnimationSpriteCurve : EditableAnimationCurve
{
    internal override IReadOnlyList<float> GetKeyFrameTimes() => KeyFrames
        .Select(x => x.TimeInSeconds)
        .ToList()
        .AsReadOnly();

    internal override Lazy<bool> IsConstantCurve => new(() => false);
    internal override void FillConstants(AssetTypeValueField constantsArray, List<AssetPPtr> pPtrMapping)
    {
        AssetTypeValueField newConstant = ValueBuilder.DefaultValueFieldFromArrayTemplate(constantsArray);
        newConstant.AsFloat = pPtrMapping.Count;
        pPtrMapping.Add(KeyFrames[0].Value);
        constantsArray.Children.Add(newConstant);
        foreach (EditableAnimationKeyframePPtr keyFrame in KeyFrames)
            keyFrame.MappedValue = newConstant.AsFloat;
    }

    internal override void FillValueDeltas(AssetTypeValueField valueDeltasArray)
    {
        AssetTypeValueField newValueDelta = ValueBuilder.DefaultValueFieldFromArrayTemplate(valueDeltasArray);
        List<EditableAnimationKeyframePPtr> orderedFrames = KeyFrames.OrderBy(x => x.TimeInSeconds).ToList();
        float start = orderedFrames[0].MappedValue;
        float stop = orderedFrames[^1].MappedValue;
        newValueDelta["m_Start"].AsFloat = start;
        newValueDelta["m_Stop"].AsFloat = stop;
        valueDeltasArray.Children.Add(newValueDelta);
    }

    internal override void AddKeyFramesToStreamedFrames(
        int baseBindingIndex,
        Dictionary<float, List<StreamedCurveKey>> streamedFrames,
        List<AssetPPtr> pPtrMapping)
    {
        foreach (EditableAnimationKeyframePPtr keyframePPtr in KeyFrames.OrderBy(x => x.TimeInSeconds))
        {
            if (!streamedFrames.TryGetValue(keyframePPtr.TimeInSeconds, out List<StreamedCurveKey>? keyFrames))
            {
                streamedFrames[keyframePPtr.TimeInSeconds] = [];
                keyFrames = streamedFrames[keyframePPtr.TimeInSeconds];
            }
            keyframePPtr.AddDataToStreamedFrames(baseBindingIndex, keyFrames, pPtrMapping);
        }
    }

    public List<EditableAnimationKeyframePPtr> KeyFrames { get; } = [];
    public EditableAnimationSpriteCurve(string path) : base(path) { }

    internal override void SerializeBindingToUnity(AssetTypeValueField newBinding)
    {
        base.SerializeBindingToUnity(newBinding);
        newBinding["attribute"].AsUInt = 0;
        newBinding["script"]["m_FileID"].AsInt = 0;
        newBinding["script"]["m_PathID"].AsLong = 0;
        newBinding["typeID"].AsInt = (int)AssetClassID.SpriteRenderer;
        newBinding["customType"].AsByte = 23;
        newBinding["isPPtrCurve"].AsBool = true;
    }
}
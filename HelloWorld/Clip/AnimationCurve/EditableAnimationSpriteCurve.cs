using AssetsTools.NET;
using AssetsTools.NET.Extra;

namespace HelloWorld.Clip.AnimationCurve;

public class EditableAnimationSpriteCurve : EditableAnimationCurve
{
    public SortedList<int, EditableAnimationKeyframePPtr> KeyFrames { get; } = [];
    public EditableAnimationSpriteCurve(string path) : base(path) { }

    internal override IList<int> GetKeyFrameTimes() => KeyFrames.Keys;

    internal override Lazy<bool> IsConstantCurve => new(() => false);
    internal override void FillConstants(AssetTypeValueField constantsArray, List<AssetPPtr> pPtrMapping)
    {
        AssetTypeValueField newConstant = ValueBuilder.DefaultValueFieldFromArrayTemplate(constantsArray);
        newConstant.AsFloat = pPtrMapping.Count;
        pPtrMapping.Add(KeyFrames.Values[0].Value);
        constantsArray.Children.Add(newConstant);
        foreach (EditableAnimationKeyframePPtr keyFrame in KeyFrames.Values)
            keyFrame.MappedValue = newConstant.AsFloat;
    }

    internal override void FillValueDeltas(AssetTypeValueField valueDeltasArray)
    {
        AssetTypeValueField newValueDelta = ValueBuilder.DefaultValueFieldFromArrayTemplate(valueDeltasArray);
        float start = KeyFrames.Values[0].MappedValue;
        float stop = KeyFrames.Values[^1].MappedValue;
        newValueDelta["m_Start"].AsFloat = start;
        newValueDelta["m_Stop"].AsFloat = stop;
        valueDeltasArray.Children.Add(newValueDelta);
    }

    internal override void AddKeyFramesToStreamedFrames(
        int baseBindingIndex,
        IDictionary<float, List<StreamedCurveKey>> streamedFrames,
        List<AssetPPtr> pPtrMapping)
    {
        foreach (KeyValuePair<int, EditableAnimationKeyframePPtr> keyframePPtr in KeyFrames)
        {
            float timeInSeconds = keyframePPtr.Key / 60f;
            if (!streamedFrames.TryGetValue(timeInSeconds, out List<StreamedCurveKey>? keyFrames))
            {
                streamedFrames[timeInSeconds] = [];
                keyFrames = streamedFrames[timeInSeconds];
            }
            keyframePPtr.Value.AddDataToStreamedFrames(baseBindingIndex, keyFrames, pPtrMapping);
        }
    }

    internal override void SerializeBindingToUnity(
        AssetTypeValueField newBinding,
        Dictionary<string, AssetPPtr> scriptNamesToPPtrs)
    {
        base.SerializeBindingToUnity(newBinding, scriptNamesToPPtrs);
        newBinding["attribute"].AsUInt = 0;
        AssetTypeValueField script = newBinding["script"];
        script["m_FileID"].AsInt = 0;
        script["m_PathID"].AsLong = 0;
        newBinding["typeID"].AsInt = (int)AssetClassID.SpriteRenderer;
        newBinding["customType"].AsByte = 23;
        newBinding["isPPtrCurve"].AsBool = true;
    }
}
using AssetsTools.NET;
using AssetsTools.NET.Extra;

// ReSharper disable CompareOfFloatsByEqualityOperator

namespace HelloWorld.Clip.AnimationCurve;

public enum FieldCurveBindingType
{
    GameObject,
    MeshCollider,
    MidPos,
    SpriteBounce,
    SpriteRenderer
}

public class EditableAnimationFieldBoundCurve : EditableAnimationCurve
{
    public string FieldName { get; set; }
    public FieldCurveBindingType CurveType { get; set; }
    public SortedList<int, EditableAnimationKeyframeFloat> KeyFrames { get; } = [];

    public EditableAnimationFieldBoundCurve(
        string gameObjectPath,
        string fieldName,
        FieldCurveBindingType curveType) : base(gameObjectPath)
    {
        FieldName = fieldName;
        CurveType = curveType;
    }

    internal override IList<int> GetKeyFrameTimes() => KeyFrames.Keys;

    internal override Lazy<bool> IsConstantCurve => new(() => KeyFrames.Values.All(x =>
        x.Value == KeyFrames.Values[0].Value &&
        x is { InSlope: 0, OutSlope: 0 or float.PositiveInfinity }));

    internal override void FillConstants(AssetTypeValueField constantsArray, List<AssetPPtr> pPtrMapping)
    {
        AssetTypeValueField newConstant = ValueBuilder.DefaultValueFieldFromArrayTemplate(constantsArray);
        newConstant.AsFloat = KeyFrames.Values[0].Value;
        constantsArray.Children.Add(newConstant);
    }

    internal override void FillValueDeltas(AssetTypeValueField valueDeltasArray)
    {
        AssetTypeValueField newValueDelta = ValueBuilder.DefaultValueFieldFromArrayTemplate(valueDeltasArray);
        float start = KeyFrames.Values[0].Value;
        float stop = KeyFrames.Values[^1].Value;
        bool isConstant = IsConstantCurve.Value;
        newValueDelta["m_Start"].AsFloat = isConstant
            ? start
            : start == (float)-0.0 ? 0 : start;
        newValueDelta["m_Stop"].AsFloat = isConstant
            ? stop
            : stop == (float)-0.0 ? 0 : stop;
        valueDeltasArray.Children.Add(newValueDelta);
    }

    internal override void AddKeyFramesToStreamedFrames(
        int baseBindingIndex,
        IDictionary<float, List<StreamedCurveKey>> streamedFrames,
        List<AssetPPtr> pPtrMapping)
    {
        foreach (KeyValuePair<int, EditableAnimationKeyframeFloat> keyframeFloat in KeyFrames)
        {
            float timeInSeconds = keyframeFloat.Key / 60f;
            if (!streamedFrames.TryGetValue(timeInSeconds, out List<StreamedCurveKey>? keyFrames))
            {
                streamedFrames[timeInSeconds] = [];
                keyFrames = streamedFrames[timeInSeconds];
            }
            keyframeFloat.Value.AddDataToStreamedFrames(baseBindingIndex, keyFrames);
        }
    }

    internal override void SerializeBindingToUnity(AssetTypeValueField newBinding)
    {
        base.SerializeBindingToUnity(newBinding);
        newBinding["attribute"].AsUInt = Crc32Algorithm.HashUtf8(FieldName);
        AssetTypeValueField script = newBinding["script"];
        switch (CurveType)
        {
            case FieldCurveBindingType.GameObject:
            case FieldCurveBindingType.SpriteRenderer:
            case FieldCurveBindingType.MeshCollider:
                script["m_FileID"].AsInt = 0;
                script["m_PathID"].AsLong = 0;
                break;
            case FieldCurveBindingType.MidPos:
                long midPosPathId = MonoScriptCache.scriptNamesToPathId[nameof(FieldCurveBindingType.MidPos)];
                script["m_FileID"].AsInt = 1;
                script["m_PathID"].AsLong = midPosPathId;
                break;
            case FieldCurveBindingType.SpriteBounce:
                long spriteBouncePathId = MonoScriptCache.scriptNamesToPathId[nameof(FieldCurveBindingType.SpriteBounce)];
                script["m_FileID"].AsInt = 1;
                script["m_PathID"].AsLong = spriteBouncePathId;
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
        newBinding["typeID"].AsInt = CurveType switch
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
    }

    internal static EditableAnimationFieldBoundCurve GetScriptCurve(
        AssetTypeValueField curveBinding,
        string gameObjectPath,
        AssetsManager assetsManager,
        AssetsFileInstance globalManagerAssetsFileInstance)
    {
        AssetPPtr scriptPPtr = AssetPPtr.FromField(curveBinding["script"]);
        AssetFileInfo scriptFile = globalManagerAssetsFileInstance.file.GetAssetInfo(scriptPPtr.PathId);
        AssetTypeValueField script = assetsManager.GetBaseField(globalManagerAssetsFileInstance, scriptFile);
        string name = script["m_Name"].AsString;
        FieldCurveBindingType curveBindingType = (FieldCurveBindingType)Enum.Parse(typeof(FieldCurveBindingType), name);
        string fieldName = curveBindingType switch
        {
            FieldCurveBindingType.SpriteBounce => Crc32Cache.SpriteBounceFieldsByCrc32[curveBinding["attribute"].AsUInt],
            FieldCurveBindingType.MidPos => Crc32Cache.MidPosFieldsByCrc32[curveBinding["attribute"].AsUInt],
            _ => throw new ArgumentOutOfRangeException()
        };
        return new EditableAnimationFieldBoundCurve(gameObjectPath, fieldName, curveBindingType);
    }
}
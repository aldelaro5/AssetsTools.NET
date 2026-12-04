using AssetsTools.NET;
using AssetsTools.NET.Extra;

namespace HelloWorld.Clip.AnimationCurve;

public closed class EditableAnimationCurve
{
    public string GameObjectPath { get; set; }
    internal abstract IList<int> GetKeyFrameTimes();
    internal abstract Lazy<bool> IsConstantCurve { get; }
    internal abstract void FillConstants(AssetTypeValueField constantsArray, List<AssetPPtr> pPtrMapping);
    internal abstract void FillValueDeltas(AssetTypeValueField valueDeltasArray);
    internal abstract void AddKeyFramesToStreamedFrames(
        int baseBindingIndex,
        IDictionary<float, List<StreamedCurveKey>> streamedFrames,
        List<AssetPPtr> pPtrMapping);
    protected EditableAnimationCurve(string path) => GameObjectPath = path;

    internal virtual void SerializeBindingToUnity(
        AssetTypeValueField newBinding,
        Dictionary<string, AssetPPtr> scriptNamesToPPtrs)
    {
        newBinding["path"].AsUInt = string.IsNullOrEmpty(GameObjectPath)
            ? 0
            : Crc32Algorithm.HashUtf8(GameObjectPath);
    }
    
    public static EditableAnimationCurve ReadCurveFromSerialized(
        AssetsManager assetsManager,
        AssetsFileInstance globalManagerAssetsFileInstance,
        AssetTypeValueField curveBinding)
    {
        string path = Crc32Cache.GameObjectPaths[curveBinding["path"].AsUInt];
        AssetClassID typeId = (AssetClassID)curveBinding["typeID"].AsInt;
        EditableAnimationCurve editableCurve = typeId switch
        {
            AssetClassID.GameObject => new EditableAnimationFieldBoundCurve(path, Crc32Cache.GameObjectFieldsByCrc32[curveBinding["attribute"].AsUInt], FieldCurveBindingType.GameObject),
            AssetClassID.Transform => new EditableAnimationTransformCurve(path, (TransformCurveType)curveBinding["attribute"].AsUInt),
            AssetClassID.MeshCollider => new EditableAnimationFieldBoundCurve(path, Crc32Cache.MeshColliderFieldsByCrc32[curveBinding["attribute"].AsUInt], FieldCurveBindingType.MeshCollider),
            AssetClassID.MonoBehaviour => EditableAnimationFieldBoundCurve.GetScriptCurve(curveBinding, path, assetsManager, globalManagerAssetsFileInstance),
            AssetClassID.SpriteRenderer => curveBinding["attribute"].AsUInt == 0
                ? new EditableAnimationSpriteCurve(path)
                : new EditableAnimationFieldBoundCurve(path, Crc32Cache.SpriteRendererFieldsByCrc32[curveBinding["attribute"].AsUInt], FieldCurveBindingType.SpriteRenderer),
            _ => throw new ArgumentOutOfRangeException()
        };
        return editableCurve;
    }
}
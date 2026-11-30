using System.Numerics;

namespace HelloWorld.Clip;

public enum TransformCurveType
{
    Position = 1,
    Scale = 3,
    Rotation = 4
}

public enum FieldCurveBindingType
{
    GameObject,
    MeshCollider,
    MidPos,
    SpriteBounce,
    SpriteRenderer
}

public closed class EditableAnimationCurve
{
    public string GameObjectPath { get; set; }
    protected EditableAnimationCurve(string path) => GameObjectPath = path;
}

public class EditableAnimationTransformCurve : EditableAnimationCurve
{
    public TransformCurveType CurveType { get; set; }
    internal Vector3 NextInSlope { get; set; } = Vector3.Zero;
    internal Dictionary<float, EditableAnimationKeyframeVector> KeyFramesByTime { get; } = [];
    public List<EditableAnimationKeyframeVector> KeyFrames { get; } = [];
    public EditableAnimationTransformCurve(string gameObjectPath, TransformCurveType curveType)
        : base(gameObjectPath)
    {
        CurveType = curveType;
    }
}

public class EditableAnimationFieldBoundCurve : EditableAnimationCurve
{
    public string FieldName { get; set; }
    public FieldCurveBindingType CurveType { get; set; }
    public List<EditableAnimationKeyframeFloat> KeyFrames { get; } = [];
    public EditableAnimationFieldBoundCurve(
        string gameObjectPath,
        string fieldName,
        FieldCurveBindingType curveType) : base(gameObjectPath)
    {
        FieldName = fieldName;
        CurveType = curveType;
    }
}

public class EditableAnimationSpriteCurve : EditableAnimationCurve
{
    public List<EditableAnimationKeyframePPtr> KeyFrames { get; } = [];
    public EditableAnimationSpriteCurve(string path) : base(path) { }
}

using AssetsTools.NET;
using HelloWorld.Clip.AnimationCurve;

namespace HelloWorld.Clip;

public class EditableAnimationClip
{
    internal AssetPPtr OriginalPptr { get; set; }
    public string Name { get; }
    public EditableAnimationClip(string name) => Name = name;

    public List<EditableAnimationCurve> AnimationCurves { get; } = [];
    public List<EditableAnimationEvent> Events { get; } = [];
    public bool Loop { get; set; } = true;
}
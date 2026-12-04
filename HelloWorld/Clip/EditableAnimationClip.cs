using AssetsTools.NET;
using HelloWorld.Clip.AnimationCurve;

namespace HelloWorld.Clip;

public class EditableAnimationClip
{
    internal AssetPPtr OriginalPptr { get; set; }
    public string Name { get; }
    public EditableAnimationClip(string name) => Name = name;

    public List<EditableAnimationCurve> AnimationCurves { get; } = [];
    internal Lazy<List<EditableAnimationCurve>> FilteredCurves => new(() =>
        [.. AnimationCurves.Where(x => x.GetKeyFrameTimes().Count > 0)]);
    public List<EditableAnimationEvent> Events { get; } = [];
    public bool Loop { get; set; } = true;
}
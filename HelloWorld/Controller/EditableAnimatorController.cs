namespace HelloWorld.Controller;

public class EditableAnimatorController
{
    internal long OriginalPathId { get; set; }
    public string NamedId { get; }
    internal EditableAnimatorController(string namedId) => NamedId = namedId;

    public List<EditableAnimatorState> AnimationStates { get; } = [];
    public List<EditableAnimatorParameter> Parameters { get; } = [];
}

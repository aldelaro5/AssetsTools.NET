using AssetsTools.NET;

namespace HelloWorld.Clip;

public union AnimationEventParameter(string, float, int);

public class EditableAnimationEvent
{
    public int FrameToTrigger { get; set; }
    public string MethodName { get; set; }
    public AnimationEventParameter? Parameter { get; set; }

    public EditableAnimationEvent(
        int frameToTrigger,
        string methodName,
        AnimationEventParameter? parameter)
    {
        FrameToTrigger = frameToTrigger;
        MethodName = methodName;
        Parameter = parameter;
    }

    internal static EditableAnimationEvent ReadFromSerialized(AssetTypeValueField animationEvent)
    {
        float time = animationEvent["time"].AsFloat;
        int frameTime = (int)Math.Round(time * 60f);
        string methodName = animationEvent["functionName"].AsString;
        string data = animationEvent["data"].AsString;
        float floatParameter = animationEvent["floatParameter"].AsFloat;
        int intParameter = animationEvent["intParameter"].AsInt;
        AnimationEventParameter? parameter = null;
        if (data != "")
            parameter = data;
        else if (floatParameter != 0)
            parameter = floatParameter;
        else if (intParameter != 0)
            parameter = intParameter;
        EditableAnimationEvent newAnimationEvent = new(frameTime, methodName, parameter);
        return newAnimationEvent;
    }

    internal void SerializeToUnity(AssetTypeValueField animationEvent)
    {
        animationEvent["time"].AsFloat = FrameToTrigger / 60f;
        animationEvent["functionName"].AsString = MethodName;
        switch (Parameter)
        {
            case null:
                break;
            case float f:
                animationEvent["floatParameter"].AsFloat = f;
                break;
            case int i:
                animationEvent["intParameter"].AsInt = i;
                break;
            case string s:
                animationEvent["data"].AsString = s;
                break;
        }
    }
}
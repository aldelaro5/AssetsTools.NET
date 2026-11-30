using AssetsTools.NET;

namespace HelloWorld.Clip;

public union AnimationEventParameter(string, float, int);

public class EditableAnimationEvent
{
    public float TimeInSeconds { get; set; }
    public string MethodName { get; set; }
    public AnimationEventParameter? Parameter { get; set; }

    public EditableAnimationEvent(
        float timeInSeconds,
        string methodName,
        AnimationEventParameter? parameter)
    {
        TimeInSeconds = timeInSeconds;
        MethodName = methodName;
        Parameter = parameter;
    }

    internal static EditableAnimationEvent ReadFromSerialized(AssetTypeValueField animationEvent)
    {
        float time = animationEvent["time"].AsFloat;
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
        EditableAnimationEvent newAnimationEvent = new(time, methodName, parameter);
        return newAnimationEvent;
    }

    internal void SerializeToUnity(AssetTypeValueField animationEvent)
    {
        animationEvent["time"].AsFloat = TimeInSeconds;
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
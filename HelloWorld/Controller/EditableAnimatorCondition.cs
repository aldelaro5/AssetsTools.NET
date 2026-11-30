using AssetRipper.Checksum;
using AssetsTools.NET;

namespace HelloWorld.Controller;

public enum AnimationConditionMode
{
    IsTrue = 1,
    IsFalse = 2,
    GreaterThan = 3,
    LessThan = 4,
    Equals = 6,
    NotEquals = 7
}

public class EditableAnimatorCondition
{
    public EditableAnimatorParameter Parameter { get; set; }
    public AnimationConditionMode Mode { get; set; }
    public float FloatValueThreshold { get; set; }

    public EditableAnimatorCondition(EditableAnimatorParameter parameter, AnimationConditionMode mode)
    {
        Parameter = parameter;
        Mode = mode;
    }

    public EditableAnimatorCondition(EditableAnimatorParameter parameter, AnimationConditionMode mode, float floatValueThreshold)
    {
        Parameter = parameter;
        Mode = mode;
        FloatValueThreshold = floatValueThreshold;
    }

    internal static EditableAnimatorCondition ReadFromSerialized(
        Dictionary<uint, EditableAnimatorParameter> parametersByCrc32,
        AssetTypeValueField condition)
    {
        AssetTypeValueField conditionData = condition["data"];
        uint crc32ParameterName = conditionData["m_EventID"].AsUInt;
        AnimationConditionMode mode = (AnimationConditionMode)conditionData["m_ConditionMode"].AsUInt;

        EditableAnimatorCondition editableStateTransitionCondition = new(
            parametersByCrc32[crc32ParameterName],
            mode,
            conditionData["m_EventThreshold"].AsFloat);
        return editableStateTransitionCondition;
    }

    internal void SerializeToUnity(AssetTypeValueField conditionData)
    {
        conditionData["data"]["m_EventID"].AsUInt = Crc32Algorithm.HashUTF8(Parameter.Name);
        conditionData["data"]["m_ConditionMode"].AsInt = (int)Mode;
        conditionData["data"]["m_EventThreshold"].AsFloat = FloatValueThreshold;
    }
}

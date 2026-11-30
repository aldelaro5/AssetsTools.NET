using AssetRipper.Checksum;
using AssetsTools.NET;
using AssetsTools.NET.Extra;

namespace HelloWorld.Controller;

public class EditableAnimatorTransition
{
    public EditableAnimatorState DestinationState { get; set; }

    public EditableAnimatorTransition(EditableAnimatorState destinationState) => DestinationState = destinationState;

    public List<EditableAnimatorCondition> Conditions { get; } = [];
    public float TransitionDuration { get; set; }
    public float TransitionOffset { get; set; }
    public float ExitTime { get; set; }

    internal static EditableAnimatorTransition ReadFromSerialized(
        AssetTypeValueField transition,
        Dictionary<int, EditableAnimatorState> statesByIndexes,
        Dictionary<uint, EditableAnimatorParameter> parametersByCrc32)
    {
        AssetTypeValueField transitionData = transition["data"];
        uint destinationStateIndex = transitionData["m_DestinationState"].AsUInt;
        EditableAnimatorTransition editableTransition = new(statesByIndexes[(int)destinationStateIndex])
        {
            TransitionDuration = transitionData["m_TransitionDuration"].AsFloat,
            TransitionOffset = transitionData["m_TransitionOffset"].AsFloat,
            ExitTime = transitionData["m_ExitTime"].AsFloat
        };
                
        AssetTypeValueField conditions = transitionData["m_ConditionConstantArray"]["Array"];
        foreach (AssetTypeValueField condition in conditions)
        {
            EditableAnimatorCondition editableCondition = EditableAnimatorCondition.ReadFromSerialized(parametersByCrc32, condition);
            editableTransition.Conditions.Add(editableCondition);
        }

        return editableTransition;
    }

    internal void SerializeToUnity(
        AssetTypeValueField transitionData,
        EditableAnimatorState state,
        Dictionary<EditableAnimatorState, int> statesToIndex,
        string statePath,
        AssetTypeValueField tos)
    {
        transitionData["data"]["m_DestinationState"].AsUInt = (uint)statesToIndex[DestinationState];

        string transitionPath = $"{statePath} -> Base Layer.{DestinationState.NamedId}";
        uint crc32TransitionPath = Crc32Algorithm.HashUTF8(transitionPath);
        transitionData["data"]["m_FullPathID"].AsUInt = crc32TransitionPath;
        EditableAnimatorController.AddTosEntry(tos, crc32TransitionPath, transitionPath);

        string transitionName = $"{state.NamedId} -> {DestinationState.NamedId}";
        uint crc32TransitionName = Crc32Algorithm.HashUTF8(transitionName);
        transitionData["data"]["m_ID"].AsUInt = crc32TransitionName;
        EditableAnimatorController.AddTosEntry(tos, crc32TransitionName, transitionName);

        transitionData["data"]["m_TransitionDuration"].AsFloat = TransitionDuration;
        transitionData["data"]["m_TransitionOffset"].AsFloat = TransitionOffset;
        transitionData["data"]["m_ExitTime"].AsFloat = ExitTime;
        transitionData["data"]["m_HasExitTime"].AsBool = true;
        transitionData["data"]["m_HasFixedDuration"].AsBool = true;
        transitionData["data"]["m_OrderedInterruption"].AsBool = true;
        transitionData["data"]["m_CanTransitionToSelf"].AsBool = true;

        AssetTypeValueField conditions = transitionData["data"]["m_ConditionConstantArray"]["Array"];
        foreach (EditableAnimatorCondition condition in Conditions)
        {
            AssetTypeValueField conditionData = ValueBuilder.DefaultValueFieldFromArrayTemplate(conditions);
            condition.SerializeToUnity(conditionData);
            conditions.Children.Add(conditionData);
        }
    }
}
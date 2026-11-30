using AssetRipper.Checksum;
using AssetsTools.NET;
using AssetsTools.NET.Extra;

namespace HelloWorld.Controller;

public class EditableAnimatorState
{
    public string NamedId { get; }
    public AnimationClip? Clip { get; set; }

    public EditableAnimatorState(string namedId, AnimationClip? editableAnimationClip)
    {
        NamedId = namedId;
        Clip = editableAnimationClip;
    }

    public List<EditableAnimatorTransition> Transitions { get; } = [];
    public bool WriteDefaultValuesToNonAnimatedProperties { get; set; } = true;
    public bool Loop { get; set; } = true;

    internal static EditableAnimatorState ReadFromSerialized(
        AssetTypeValueField state,
        Dictionary<uint, string> tosEntries)
    {
        AssetTypeValueField stateData = state["data"];
        string stateName = tosEntries[stateData["m_NameID"].AsUInt];
        bool hasClip = stateData["m_BlendTreeConstantArray"]["Array"].AsArray.size > 0;
        uint? clipId = hasClip
            ? stateData["m_BlendTreeConstantArray"]["Array"][0]["data"]["m_NodeArray"]["Array"][0]["data"]["m_ClipID"].AsUInt
            : null;
        EditableAnimatorState editableState = new(stateName, hasClip ? new(clipId!.Value) : null)
        {
            WriteDefaultValuesToNonAnimatedProperties = stateData["m_WriteDefaultValues"].AsBool,
            Loop = stateData["m_Loop"].AsBool
        };
        return editableState;
    }

    internal void SerializeStateToUnity(
        AssetTypeValueField stateData,
        Dictionary<EditableAnimatorState, int> statesToIndex,
        AssetTypeValueField blendTreeConstantPrototype,
        AssetTypeValueField tos)
    {
        uint crc32Name = Crc32Algorithm.HashUTF8(NamedId);
        string statePath = $"Base Layer.{NamedId}";
        uint crc32Path = Crc32Algorithm.HashUTF8(statePath);
        EditableAnimatorController.AddTosEntry(tos, crc32Name, NamedId);
        EditableAnimatorController.AddTosEntry(tos, crc32Path, statePath);
        stateData["data"]["m_NameID"].AsUInt = crc32Name;
        stateData["data"]["m_PathID"].AsUInt = crc32Path;
        stateData["data"]["m_FullPathID"].AsUInt = crc32Path;

        stateData["data"]["m_Speed"].AsFloat = 1f;
        stateData["data"]["m_WriteDefaultValues"].AsBool = WriteDefaultValuesToNonAnimatedProperties;
        stateData["data"]["m_Loop"].AsBool = Loop;

        AssetTypeValueField blendTreeConstantIndexArray = stateData["data"]["m_BlendTreeConstantIndexArray"]["Array"];
        AssetTypeValueField blendTreeConstantIndex = ValueBuilder.DefaultValueFieldFromArrayTemplate(blendTreeConstantIndexArray);
        blendTreeConstantIndex.AsInt = Clip is not null ? 0 : -1;
        blendTreeConstantIndexArray.Children.Add(blendTreeConstantIndex);

        if (Clip is not null)
        {
            AssetTypeValueField blendTreeConstantArray = stateData["data"]["m_BlendTreeConstantArray"]["Array"];
            AssetTypeValueField blendTreeConstantClone = blendTreeConstantPrototype.Clone();
            blendTreeConstantClone["data"]["m_NodeArray"]["Array"][0]["data"]["m_ClipID"].AsUInt = Clip.Id;
            blendTreeConstantArray.Children.Add(blendTreeConstantClone);
        }

        AssetTypeValueField transitions = stateData["data"]["m_TransitionConstantArray"]["Array"];
        foreach (EditableAnimatorTransition transition in Transitions)
        {
            AssetTypeValueField transitionData = ValueBuilder.DefaultValueFieldFromArrayTemplate(transitions);
            transition.SerializeToUnity(transitionData, this, statesToIndex, statePath, tos);
            transitions.Children.Add(transitionData);
        }
    }
}
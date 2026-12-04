using AssetsTools.NET;
using AssetsTools.NET.Extra;
using HelloWorld.Clip;

namespace HelloWorld.Controller;

public class EditableAnimatorState
{
    public string NamedId { get; }
    public EditableAnimationClip? Clip { get; set; }

    public EditableAnimatorState(string namedId, EditableAnimationClip? editableAnimationClip)
    {
        NamedId = namedId;
        Clip = editableAnimationClip;
    }

    public List<EditableAnimatorTransition> Transitions { get; } = [];
    public bool WriteDefaultValuesToNonAnimatedProperties { get; set; } = true;

    internal static EditableAnimatorState ReadFromSerialized(
        AssetTypeValueField state,
        Dictionary<uint, string> tosEntries,
        List<EditableAnimationClip> clipsInController)
    {
        AssetTypeValueField stateData = state["data"];
        string stateName = tosEntries[stateData["m_NameID"].AsUInt];
        AssetTypeValueField blendTreeArray = stateData["m_BlendTreeConstantArray"]["Array"];
        bool hasClip = blendTreeArray.AsArray.size > 0;
        uint? clipId = hasClip
            ? blendTreeArray[0]["data"]["m_NodeArray"]["Array"][0]["data"]["m_ClipID"].AsUInt
            : null;
        EditableAnimatorState editableState = new(stateName, hasClip ? clipsInController[(int)clipId!.Value] : null)
        {
            WriteDefaultValuesToNonAnimatedProperties = stateData["m_WriteDefaultValues"].AsBool,
        };
        return editableState;
    }

    internal void SerializeStateToUnity(
        AssetTypeValueField stateData,
        Dictionary<EditableAnimatorState, int> statesToIndex,
        AssetTypeValueField blendTreeConstantPrototype,
        AssetTypeValueField tos,
        List<EditableAnimationClip> orderedClips,
        AssetTypeValueField clipPrototype,
        AssetsFile newFile,
        ClassDatabaseFile classDatabaseFile,
        AssetsFileInstance globalManagerAssetsFileInstance)
    {
        uint crc32Name = Crc32Algorithm.HashUtf8(NamedId);
        string statePath = $"Base Layer.{NamedId}";
        uint crc32Path = Crc32Algorithm.HashUtf8(statePath);
        EditableAnimatorController.AddTosEntry(tos, crc32Name, NamedId);
        EditableAnimatorController.AddTosEntry(tos, crc32Path, statePath);
        stateData["m_NameID"].AsUInt = crc32Name;
        stateData["m_PathID"].AsUInt = crc32Path;
        stateData["m_FullPathID"].AsUInt = crc32Path;

        stateData["m_Speed"].AsFloat = 1f;
        stateData["m_WriteDefaultValues"].AsBool = WriteDefaultValuesToNonAnimatedProperties;
        stateData["m_Loop"].AsBool = Clip is null || Clip.Loop || Clip.FilteredCurves.Value.Count == 0;

        AssetTypeValueField blendTreeConstantIndexArray = stateData["m_BlendTreeConstantIndexArray"]["Array"];
        AssetTypeValueField blendTreeConstantIndex = ValueBuilder.DefaultValueFieldFromArrayTemplate(blendTreeConstantIndexArray);
        blendTreeConstantIndex.AsInt = Clip is not null ? 0 : -1;
        blendTreeConstantIndexArray.Children.Add(blendTreeConstantIndex);

        if (Clip is not null)
        {
            AssetTypeValueField newClip = clipPrototype.Clone();
            AnimationClipSerializer.SerializeToUnity(Clip, newClip, globalManagerAssetsFileInstance);
    
            AssetFileInfo newFileInfo = AssetFileInfo.Create(
                newFile,
                Clip.OriginalPptr.PathId,
                (int)AssetClassID.AnimationClip,
                classDatabaseFile);
            newFileInfo.SetNewData(newClip);
            newFile.AssetInfos.Add(newFileInfo);
            
            AssetTypeValueField blendTreeConstantArray = stateData["m_BlendTreeConstantArray"]["Array"];
            AssetTypeValueField blendTreeConstantClone = blendTreeConstantPrototype.Clone();
            blendTreeConstantClone["data"]["m_NodeArray"]["Array"][0]["data"]["m_ClipID"].AsUInt = (uint)orderedClips.Count;
            blendTreeConstantArray.Children.Add(blendTreeConstantClone);
            
            orderedClips.Add(Clip);
        }

        AssetTypeValueField transitions = stateData["m_TransitionConstantArray"]["Array"];
        foreach (EditableAnimatorTransition transition in Transitions)
        {
            AssetTypeValueField transitionData = ValueBuilder.DefaultValueFieldFromArrayTemplate(transitions);
            transition.SerializeToUnity(transitionData["data"], this, statesToIndex, statePath, tos);
            transitions.Children.Add(transitionData);
        }
    }
}
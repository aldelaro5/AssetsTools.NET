using AssetsTools.NET;
using AssetsTools.NET.Extra;
using HelloWorld.Clip;

namespace HelloWorld.Controller;

internal static class AnimatorControllerDeserializer
{
    internal static EditableAnimatorController ReadFromSerialized(
        long controllerPathId,
        AssetTypeValueField controllerBaseField,
        AssetsManager manager,
        AssetsFileInstance resourcesFileInstance,
        AssetsFileInstance globalManagerAssetsFileInstance)
    {
        string name = controllerBaseField["m_Name"].AsString;
        EditableAnimatorController editableController = new(name);
        editableController.OriginalPathId = controllerPathId;

        Dictionary<uint, string> tosEntries = new();
        AssetTypeValueField tos = controllerBaseField["m_TOS"]["Array"];
        foreach (AssetTypeValueField stringEntry in tos)
            tosEntries.Add(stringEntry["first"].AsUInt, stringEntry["second"].AsString);

        AssetTypeValueField controller = controllerBaseField["m_Controller"];
        AssetTypeValueField parameters = controller["m_Values"]["data"]["m_ValueArray"]["Array"];
        AssetTypeValueField parametersDefaultValues = controller["m_DefaultValues"]["data"];
        Dictionary<uint, EditableAnimatorParameter> parametersByCrc32 = [];
        foreach (AssetTypeValueField parameter in parameters)
        {
            EditableAnimatorParameter editableParameter = EditableAnimatorParameter.ReadFromSerialized(
                parameter,
                tosEntries,
                parametersDefaultValues,
                out uint crc32ParameterName);
            editableController.Parameters.Add(editableParameter);
            parametersByCrc32.Add(crc32ParameterName, editableParameter);
        }

        List<EditableAnimationClip> clipsInController = [];
        foreach (AssetTypeValueField clipInController in controllerBaseField["m_AnimationClips"]["Array"])
        {
            AssetPPtr clipPptr = AssetPPtr.FromField(clipInController);
            AssetFileInfo clipAsset = resourcesFileInstance.file.GetAssetInfo(clipPptr.PathId);
            
            AssetTypeValueField clipBaseField = manager.GetBaseField(resourcesFileInstance, clipAsset);
            EditableAnimationClip newEditableClip = AnimationClipDeserializer.ReadFromSerialized(
                clipPptr,
                clipBaseField,
                manager,
                globalManagerAssetsFileInstance);
            clipsInController.Add(newEditableClip);
        }

        Dictionary<int, EditableAnimatorState> statesByIndexes = [];
        AssetTypeValueField states = controller["m_StateMachineArray"]["Array"][0]["data"]["m_StateConstantArray"]["Array"];
        for (int i = 0; i < states.Children.Count; i++)
        {
            AssetTypeValueField state = states.Children[i];
            EditableAnimatorState editableState = EditableAnimatorState.ReadFromSerialized(state, tosEntries, clipsInController);
            editableController.AnimationStates.Add(editableState);
            statesByIndexes.Add(i, editableState);
        }

        for (int i = 0; i < states.Children.Count; i++)
        {
            AssetTypeValueField transitions = states.Children[i]["data"]["m_TransitionConstantArray"]["Array"];
            foreach (AssetTypeValueField transition in transitions)
            {
                EditableAnimatorState state = statesByIndexes[i];
                EditableAnimatorTransition editableTransition = EditableAnimatorTransition.ReadFromSerialized(transition, statesByIndexes, parametersByCrc32);
                state.Transitions.Add(editableTransition);
            }
        }

        return editableController;
    }
}
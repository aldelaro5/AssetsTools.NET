using AssetsTools.NET;
using AssetsTools.NET.Extra;
using HelloWorld.Clip;

namespace HelloWorld.Controller;

public class EditableAnimatorController
{
    internal long OriginalPathId { get; set; }
    public string NamedId { get; }
    public EditableAnimatorController(string namedId) => NamedId = namedId;

    public List<EditableAnimatorState> AnimationStates { get; } = [];
    public List<EditableAnimatorParameter> Parameters { get; } = [];

    public static AssetTypeValueField MakeBlendTreeConstantPrototype(AssetTypeValueField controllerBaseField)
    {
        return controllerBaseField["m_Controller"]["m_StateMachineArray"]["Array"][0]["data"]["m_StateConstantArray"]["Array"][0]["data"]["m_BlendTreeConstantArray"]["Array"][0].Clone();
    }

    public static void MakeControllerPrototype(AssetTypeValueField controllerBaseField)
    {
        controllerBaseField["m_Name"].AsString = "";
        controllerBaseField["m_TOS"]["Array"].Children.Clear();
        controllerBaseField["m_ControllerSize"].AsUInt = 592;
        AssetTypeValueField controller = controllerBaseField["m_Controller"];
        controller["m_Values"]["data"]["m_ValueArray"]["Array"].Children.Clear();
        AssetTypeValueField defaultValuesData = controller["m_DefaultValues"]["data"];
        defaultValuesData["m_FloatValues"]["Array"].Children.Clear();
        defaultValuesData["m_IntValues"]["Array"].Children.Clear();
        defaultValuesData["m_BoolValues"]["Array"].Children.Clear();
        controller["m_StateMachineArray"]["Array"][0]["data"]["m_StateConstantArray"]["Array"].Children.Clear();
        controllerBaseField["m_AnimationClips"]["Array"].Children.Clear();
    }

    public static void WireAnimationClipPPtr(AssetTypeValueField prototype, AssetTypeValueField original)
    {
        AssetTypeValueField prototypeAnimationClips = prototype["m_AnimationClips"]["Array"];
        AssetTypeValueField animationClips = original["m_AnimationClips"]["Array"];
        foreach (AssetTypeValueField animationClip in animationClips)
        {
            AssetTypeValueField newAnimationClip = ValueBuilder.DefaultValueFieldFromArrayTemplate(prototypeAnimationClips);
            newAnimationClip["m_FileID"].AsInt = 0;//1;
            newAnimationClip["m_PathID"].AsInt = animationClip["m_PathID"].AsInt;
            prototypeAnimationClips.Children.Add(newAnimationClip);
        }
    }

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
    
    internal void SerializeToUnity(
        AssetTypeValueField controllerPrototype,
        AssetTypeValueField blendTreeConstantPrototype,
        AssetTypeValueField clipPrototype,
        AssetsFile newFile,
        ClassDatabaseFile classDatabaseFile,
        AssetsFileInstance globalManagerAssetsFileInstance)
    {
        controllerPrototype["m_Name"].AsString = NamedId;
        controllerPrototype["m_ControllerSize"].AsUInt = 
            (uint)(592 + AnimationStates.Sum(x => 
                           (x.Clip is not null ? 296 : 144) + x.Transitions.Sum(y => 80 + y.Conditions.Count * 32))
                       + Parameters.Sum(x => x is EditableBoolAnimatorParameter ? 17 : 20));

        AssetTypeValueField tos = controllerPrototype["m_TOS"]["Array"];
        AddTosEntry(tos, 0, "");
        AddTosEntry(tos, 756556552, "Base Layer");
        AddTosEntry(tos, 2105523844, "GravityWeight");

        AssetTypeValueField controller = controllerPrototype["m_Controller"];
        AssetTypeValueField parameters = controller["m_Values"]["data"]["m_ValueArray"]["Array"];

        AssetTypeValueField defaultValuesData = controller["m_DefaultValues"]["data"];
        AssetTypeValueField floatDefaultValues = defaultValuesData["m_FloatValues"]["Array"];
        AssetTypeValueField intDefaultValues = defaultValuesData["m_IntValues"]["Array"];
        AssetTypeValueField boolDefaultValues = defaultValuesData["m_BoolValues"]["Array"];

        foreach (EditableAnimatorParameter parameter in Parameters)
        {
            AssetTypeValueField parameterData = ValueBuilder.DefaultValueFieldFromArrayTemplate(parameters);
            parameter.SerializeToUnity(parameterData, floatDefaultValues, intDefaultValues, boolDefaultValues, tos);
            parameters.Children.Add(parameterData);
        }

        AssetTypeValueField states = controller["m_StateMachineArray"]["Array"][0]["data"]["m_StateConstantArray"]["Array"];
        Dictionary<EditableAnimatorState, int> statesToIndex = AnimationStates
            .Select((x, i) => new { x, i })
            .ToDictionary(x => x.x, x => x.i);
        List<EditableAnimationClip> orderedClips = [];
        foreach (EditableAnimatorState state in AnimationStates)
        {
            AssetTypeValueField stateData = ValueBuilder.DefaultValueFieldFromArrayTemplate(states);
            state.SerializeStateToUnity(
                stateData["data"],
                statesToIndex,
                blendTreeConstantPrototype,
                tos,
                orderedClips,
                clipPrototype,
                newFile,
                classDatabaseFile,
                globalManagerAssetsFileInstance);
            states.Children.Add(stateData);
        }
        
        AssetTypeValueField animationClips = controllerPrototype["m_AnimationClips"]["Array"];
        foreach (EditableAnimationClip animationClip in orderedClips)
        {
            AssetTypeValueField newClip = ValueBuilder.DefaultValueFieldFromArrayTemplate(animationClips);
            newClip["m_FileID"].AsInt = animationClip.OriginalPptr.FileId;
            newClip["m_PathID"].AsLong = animationClip.OriginalPptr.PathId;
            animationClips.Children.Add(newClip);
        }

        tos.Children = tos.Children.OrderBy(x => x["first"].AsUInt).ToList();
    }

    internal static void AddTosEntry(AssetTypeValueField tos, uint crc32, string value)
    {
        AssetTypeValueField tosEntry = ValueBuilder.DefaultValueFieldFromArrayTemplate(tos);
        tosEntry["first"].AsUInt = crc32;
        tosEntry["second"].AsString = value;
        tos.Children.Add(tosEntry);
    }
}

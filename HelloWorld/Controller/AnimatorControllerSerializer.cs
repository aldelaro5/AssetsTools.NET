using AssetsTools.NET;
using AssetsTools.NET.Extra;
using HelloWorld.Clip;

namespace HelloWorld.Controller;

internal static class AnimatorControllerSerializer
{
    internal static AssetTypeValueField MakeBlendTreeConstantPrototype(AssetTypeValueField controllerBaseField)
    {
        return controllerBaseField["m_Controller"]["m_StateMachineArray"]["Array"][0]["data"]["m_StateConstantArray"]["Array"][0]["data"]["m_BlendTreeConstantArray"]["Array"][0].Clone();
    }

    internal static void MakeControllerPrototype(AssetTypeValueField controllerBaseField)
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
    
    internal static void SerializeToUnity(
        EditableAnimatorController editableController,
        AssetTypeValueField controllerPrototype,
        AssetTypeValueField blendTreeConstantPrototype,
        AssetTypeValueField clipPrototype,
        AssetsFile newFile,
        ClassDatabaseFile classDatabaseFile)
    {
        controllerPrototype["m_Name"].AsString = editableController.NamedId;
        controllerPrototype["m_ControllerSize"].AsUInt = 
            (uint)(592 + editableController.AnimationStates.Sum(x => 
                           (x.Clip is not null ? 296 : 144) + x.Transitions.Sum(y => 80 + y.Conditions.Count * 32))
                       + editableController.Parameters.Sum(x => x is EditableBoolAnimatorParameter ? 17 : 20));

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

        foreach (EditableAnimatorParameter parameter in editableController.Parameters)
        {
            AssetTypeValueField parameterData = ValueBuilder.DefaultValueFieldFromArrayTemplate(parameters);
            parameter.SerializeToUnity(parameterData, floatDefaultValues, intDefaultValues, boolDefaultValues, tos);
            parameters.Children.Add(parameterData);
        }

        AssetTypeValueField states = controller["m_StateMachineArray"]["Array"][0]["data"]["m_StateConstantArray"]["Array"];
        Dictionary<EditableAnimatorState, int> statesToIndex = editableController.AnimationStates
            .Select((x, i) => new { x, i })
            .ToDictionary(x => x.x, x => x.i);
        List<EditableAnimationClip> orderedClips = [];
        foreach (EditableAnimatorState state in editableController.AnimationStates)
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
                classDatabaseFile);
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
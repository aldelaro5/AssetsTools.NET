using AssetsTools.NET;
using AssetsTools.NET.Extra;

namespace HelloWorld.Controller;

public class EditableAnimatorController
{
    public string NamedId { get; }
    public EditableAnimatorController(string namedId) => NamedId = namedId;

    public List<EditableAnimatorState> AnimationStates { get; } = [];
    public List<EditableAnimatorParameter> Parameters { get; } = [];

    internal static EditableAnimatorController ReadFromSerialized(AssetTypeValueField controllerBaseField)
    {
        string name = controllerBaseField["m_Name"].AsString;
        EditableAnimatorController editableController = new(name);

        Dictionary<uint, string> tosEntries = new();
        AssetTypeValueField tos = controllerBaseField["m_TOS"]["Array"];
        foreach (AssetTypeValueField stringEntry in tos)
            tosEntries.Add(stringEntry["first"].AsUInt, stringEntry["second"].AsString);

        AssetTypeValueField parameters = controllerBaseField["m_Controller"]["m_Values"]["data"]["m_ValueArray"]["Array"];
        AssetTypeValueField parametersDefaultValues = controllerBaseField["m_Controller"]["m_DefaultValues"]["data"];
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

        AssetTypeValueField states = controllerBaseField["m_Controller"]["m_StateMachineArray"]["Array"][0]["data"]["m_StateConstantArray"]["Array"];
        Dictionary<int, EditableAnimatorState> statesByIndexes = [];
        for (int i = 0; i < states.Children.Count; i++)
        {
            AssetTypeValueField state = states.Children[i];
            EditableAnimatorState editableState = EditableAnimatorState.ReadFromSerialized(state, tosEntries);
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
    
    internal void SerializeToUnity(AssetTypeValueField controllerPrototype, AssetTypeValueField blendTreeConstantPrototype)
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

        AssetTypeValueField parameters = controllerPrototype["m_Controller"]["m_Values"]["data"]["m_ValueArray"]["Array"];
        AssetTypeValueField floatDefaultValues = controllerPrototype["m_Controller"]["m_DefaultValues"]["data"]["m_FloatValues"]["Array"];
        AssetTypeValueField intDefaultValues = controllerPrototype["m_Controller"]["m_DefaultValues"]["data"]["m_IntValues"]["Array"];
        AssetTypeValueField boolDefaultValues = controllerPrototype["m_Controller"]["m_DefaultValues"]["data"]["m_BoolValues"]["Array"];

        foreach (EditableAnimatorParameter parameter in Parameters)
        {
            AssetTypeValueField parameterData = ValueBuilder.DefaultValueFieldFromArrayTemplate(parameters);
            parameter.SerializeToUnity(parameterData, floatDefaultValues, intDefaultValues, boolDefaultValues, tos);
            parameters.Children.Add(parameterData);
        }

        AssetTypeValueField states = controllerPrototype["m_Controller"]["m_StateMachineArray"]["Array"][0]["data"]["m_StateConstantArray"]["Array"];
        Dictionary<EditableAnimatorState, int> statesToIndex = AnimationStates
            .Select((x, i) => new { x, i })
            .ToDictionary(x => x.x, x => x.i);
        foreach (EditableAnimatorState state in AnimationStates)
        {
            AssetTypeValueField stateData = ValueBuilder.DefaultValueFieldFromArrayTemplate(states);
            state.SerializeStateToUnity(stateData, statesToIndex, blendTreeConstantPrototype, tos);
            states.Children.Add(stateData);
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

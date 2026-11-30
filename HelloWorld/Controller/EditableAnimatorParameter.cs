using AssetRipper.Checksum;
using AssetsTools.NET;
using AssetsTools.NET.Extra;

namespace HelloWorld.Controller;

public closed class EditableAnimatorParameter
{
    public string Name { get; }
    protected EditableAnimatorParameter(string name) => Name = name;

    internal static EditableAnimatorParameter ReadFromSerialized(
        AssetTypeValueField parameter,
        Dictionary<uint, string> tosEntries,
        AssetTypeValueField parametersDefaultValues,
        out uint crc32ParameterName)
    {
        crc32ParameterName = parameter["m_ID"].AsUInt;
        string parameterName = tosEntries[crc32ParameterName];
        EditableAnimatorParameter editableParameter = parameter["m_Type"].AsUInt switch
        {
            1 => new EditableFloatAnimatorParameter(parameterName, parametersDefaultValues["m_FloatValues"]["Array"][(int)parameter["m_Index"].AsUInt].AsFloat),
            3 => new EditableIntAnimatorParameter(parameterName, parametersDefaultValues["m_IntValues"]["Array"][(int)parameter["m_Index"].AsUInt].AsInt),
            4 => new EditableBoolAnimatorParameter(parameterName, false, parametersDefaultValues["m_BoolValues"]["Array"][(int)parameter["m_Index"].AsUInt].AsBool),
            9 => new EditableBoolAnimatorParameter(parameterName, true, parametersDefaultValues["m_BoolValues"]["Array"][(int)parameter["m_Index"].AsUInt].AsBool),
            _ => throw new ArgumentOutOfRangeException()
        };
        return editableParameter;
    }

    internal void SerializeToUnity(
        AssetTypeValueField parameterData,
        AssetTypeValueField floatDefaultValues,
        AssetTypeValueField intDefaultValues,
        AssetTypeValueField boolDefaultValues,
        AssetTypeValueField tos)
    {
        uint crc32Name = Crc32Algorithm.HashUTF8(Name);
        EditableAnimatorController.AddTosEntry(tos, crc32Name, Name);
        parameterData["m_ID"].AsUInt = crc32Name;
        switch (this)
        {
            case EditableFloatAnimatorParameter floatParameter:
                parameterData["m_Type"].AsUInt = 1;
                AssetTypeValueField newFloatDefault = ValueBuilder.DefaultValueFieldFromArrayTemplate(floatDefaultValues);
                newFloatDefault.AsFloat = floatParameter.DefaultValue;
                parameterData["m_Index"].AsUInt = (uint)floatDefaultValues.AsArray.size;
                floatDefaultValues.Children.Add(newFloatDefault);
                break;
            case EditableIntAnimatorParameter intParameter:
                parameterData["m_Type"].AsUInt = 3;
                AssetTypeValueField newIntDefault = ValueBuilder.DefaultValueFieldFromArrayTemplate(intDefaultValues);
                newIntDefault.AsInt = intParameter.DefaultValue;
                parameterData["m_Index"].AsUInt = (uint)intDefaultValues.AsArray.size;
                intDefaultValues.Children.Add(newIntDefault);
                break;
            case EditableBoolAnimatorParameter trueFalseParameter:
                parameterData["m_Type"].AsUInt = trueFalseParameter.IsTrigger ? 9u : 4u;
                AssetTypeValueField newBoolDefault = ValueBuilder.DefaultValueFieldFromArrayTemplate(boolDefaultValues);
                newBoolDefault.AsBool = trueFalseParameter.DefaultValue;
                parameterData["m_Index"].AsUInt = (uint)boolDefaultValues.AsArray.size;
                boolDefaultValues.Children.Add(newBoolDefault);
                break;
        }
    }
};

public class EditableBoolAnimatorParameter : EditableAnimatorParameter
{
    public bool DefaultValue { get; set; }
    public bool IsTrigger { get; set; }
    public EditableBoolAnimatorParameter(string name, bool isTrigger, bool defaultValue) : base(name)
    {
        DefaultValue = defaultValue;
        IsTrigger = isTrigger;
    }
}

public class EditableFloatAnimatorParameter : EditableAnimatorParameter
{
    public float DefaultValue { get; set; }
    public EditableFloatAnimatorParameter(string name, float defaultValue) : base(name)
    {
        DefaultValue = defaultValue;
    }
}

public class EditableIntAnimatorParameter : EditableAnimatorParameter
{
    public int DefaultValue { get; set; }
    public EditableIntAnimatorParameter(string name, int defaultValue) : base(name)
    {
        DefaultValue = defaultValue;
    }
}

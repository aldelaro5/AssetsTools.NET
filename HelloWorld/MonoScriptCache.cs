using AssetsTools.NET;
using AssetsTools.NET.Extra;

namespace HelloWorld;

internal static class MonoScriptCache
{
    internal static readonly Dictionary<string, long> scriptNamesToPathId = [];

    internal static void Init(AssetsFileInstance globalManagerAssetsFileInstance, AssetsManager manager)
    {
        List<AssetFileInfo> scripts = globalManagerAssetsFileInstance.file.GetAssetsOfType(AssetClassID.MonoScript);
        foreach (AssetFileInfo scriptFile in scripts)
        {
            AssetTypeValueField script = manager.GetBaseField(globalManagerAssetsFileInstance, scriptFile);
            if (script["m_AssemblyName"].AsString != "Assembly-CSharp.dll")
                continue;
            scriptNamesToPathId.Add(script["m_Name"].AsString, scriptFile.PathId);
        }
    }
}
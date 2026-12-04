using System.Diagnostics;
using AssetsTools.NET;
using AssetsTools.NET.Extra;
using HelloWorld.Clip;
using HelloWorld.Controller;

Stopwatch stopwatch = Stopwatch.StartNew();
AssetsManager manager = new AssetsManager
{
    UseQuickLookup = true,
    UseTemplateFieldCache = true,
    UseRefTypeManagerCache = true,
    UseMonoTemplateFieldCache = true
};
ClassPackageFile classPackageFile = manager.LoadClassPackage("/home/aldelaro5/.steam/steam/steamapps/common/Bug Fables/VenusRootLoader/classdata.tpk");

BundleFileInstance bundleInstance = manager.LoadBundleFile("/home/aldelaro5/Documents/bf bunfle.unity3d");
AssetBundleFile bundleFile = bundleInstance.file;
AssetsFileInstance resourcesFileInstance = manager.LoadAssetsFileFromBundle(bundleInstance, "resources.assets");
AssetsFileInstance globalManagersFileInstance = manager.LoadAssetsFileFromBundle(bundleInstance, "globalgamemanagers");
AssetsFileInstance globalManagerAssetsFileInstance = manager.LoadAssetsFileFromBundle(bundleInstance, "globalgamemanagers.assets");

AssetsFile resourcesFile = resourcesFileInstance.file;
AssetsFile globalManagersFile = globalManagersFileInstance.file;
ClassDatabaseFile classDatabaseFile = classPackageFile.GetClassDatabase(globalManagersFile.Metadata.UnityVersion);

manager.LoadClassDatabaseFromPackage(globalManagersFile.Metadata.UnityVersion);
manager.MonoTempGenerator = new MonoCecilTempGenerator("/home/aldelaro5/.steam/steam/steamapps/common/Bug Fables/Bug Fables_Data/Managed");

// AssetFileInfo resourceManage = globalManagersFile.GetAssetsOfType(AssetClassID.ResourceManager)[0];
// AssetTypeValueField resourceManagerBaseField = manager.GetBaseField(globalManagersFileInstance, resourceManage);
// AssetTypeValueField resourcesContainers = resourceManagerBaseField["m_Container.Array"];
List<AssetFileInfo> controllers = resourcesFile.GetAssetsOfType(AssetClassID.AnimatorController);
List<AssetFileInfo> clips = resourcesFile.GetAssetsOfType(AssetClassID.AnimationClip);
List<AssetFileInfo> scripts = globalManagerAssetsFileInstance.file.GetAssetsOfType(AssetClassID.MonoScript);
// Dictionary<long, string> resourcesPathByPathId = resourcesContainers.Children
//     .Where(x => x[1]["m_FileID"].AsInt == 4)
//     .ToDictionary(
//     x => x[1]["m_PathID"].AsLong,
//     x => x[0].AsString);

foreach (AssetFileInfo animatorFile in resourcesFile.GetAssetsOfType(AssetClassID.Animator))
{
    AssetTypeValueField animator = manager.GetBaseField(resourcesFileInstance, animatorFile);
    AssetPPtr pPtr = AssetPPtr.FromField(animator["m_GameObject"]);
    if (pPtr.IsNull())
        continue;
    AssetFileInfo gameObjectFile = resourcesFile.GetAssetInfo(pPtr.PathId);
    AssetTypeValueField gameObject = manager.GetBaseField(resourcesFileInstance, gameObjectFile);
    Crc32Cache.AddGameObjectPathsToCacheRecursive(manager, resourcesFileInstance, gameObject, "");
}

List<EditableAnimatorController> editableControllers = [];
foreach (AssetFileInfo controller in controllers)
{
    // string name = data[0].AsString;
    // if (!name.StartsWith("animationcontrollers"))
    //     continue;
    // if (name.Contains("/_insides"))
    //     continue;
    // if (name.Contains("/_misc"))
    //     continue;
    
    AssetTypeValueField controllerBaseField = manager.GetBaseField(resourcesFileInstance, controller);
    EditableAnimatorController newEditableController = EditableAnimatorController.ReadFromSerialized(
        controller.PathId,
        controllerBaseField,
        manager,
        resourcesFileInstance,
        globalManagerAssetsFileInstance);
    editableControllers.Add(newEditableController);
}

AssetsFile newFile = new()
{
    Header = new()
    {
        MetadataSize = 0,
        FileSize = 0,
        Version = resourcesFile.Header.Version,
        DataOffset = 0,
        Endianness = false
    },
    Metadata = new()
    {
        UnityVersion = resourcesFile.Metadata.UnityVersion,
        TargetPlatform = resourcesFile.Metadata.TargetPlatform,
        TypeTreeEnabled = resourcesFile.Metadata.TypeTreeEnabled,
        TypeTreeTypes = [],
        AssetInfos = [],
        ScriptTypes = [],
        Externals = 
        [
            new()
            {
                VirtualAssetPathName = "",
                Guid = default,
                Type = AssetsFileExternalType.Normal,
                PathName = resourcesFileInstance.name
            }
        ],
        RefTypes = resourcesFile.Metadata.RefTypes,
        UserInformation = resourcesFile.Metadata.UserInformation
    }
};

AssetFileInfo beeIdleClip = clips.Single(x => x.PathId == 4776);
AssetTypeValueField beeIdleClipBaseField = manager.GetBaseField(resourcesFileInstance, beeIdleClip);
AssetTypeValueField clipPrototype = beeIdleClipBaseField.Clone();
AnimationClipSerializer.MakeClipPrototype(clipPrototype);

AssetFileInfo beeController = controllers.Single(x => x.PathId == 8008);
AssetTypeValueField beeControllerBaseField = manager.GetBaseField(resourcesFileInstance, beeController);
AssetTypeValueField controllerPrototype = beeControllerBaseField.Clone();
AssetTypeValueField blendTreeConstantClonedPrototype = EditableAnimatorController.MakeBlendTreeConstantPrototype(controllerPrototype);
EditableAnimatorController.MakeControllerPrototype(controllerPrototype);

Dictionary<string, AssetPPtr> scriptNamesToPptr = [];
foreach (AssetFileInfo scriptFile in scripts)
{
    AssetTypeValueField script = manager.GetBaseField(globalManagerAssetsFileInstance, scriptFile);
    if (script["m_AssemblyName"].AsString != "Assembly-CSharp.dll")
        continue;
    scriptNamesToPptr.Add(script["m_Name"].AsString, new(1, scriptFile.PathId));
}

foreach (EditableAnimatorController editableController in editableControllers)
{
    // string name = data[0].AsString;
    // if (!name.StartsWith("animationcontrollers"))
    //     continue;
    // if (name.Contains("/_insides"))
    //     continue;
    // if (name.Contains("/_misc"))
    //     continue;
    // if (editableController.OriginalPathId != 8113)
    //     continue;
    
    AssetTypeValueField newController = controllerPrototype.Clone();
    editableController.SerializeToUnity(
        newController,
        blendTreeConstantClonedPrototype,
        clipPrototype,
        newFile,
        classDatabaseFile,
        scriptNamesToPptr);
    
    AssetFileInfo newFileInfo = AssetFileInfo.Create(
        newFile,
        editableController.OriginalPathId,
        (int)AssetClassID.AnimatorController,
        classDatabaseFile);
    newFileInfo.SetNewData(newController);
    newFile.AssetInfos.Add(newFileInfo);
}

AssetBundleDirectoryInfo bundleDirectoryInfo = AssetBundleDirectoryInfo.Create("VenusRootLoader.assets", true);
bundleDirectoryInfo.SetNewData(newFile);

AssetBundleFile newBundle = new()
{
    Header = new()
    {
        Signature = bundleFile.Header.Signature,
        Version = bundleFile.Header.Version,
        GenerationVersion = bundleFile.Header.GenerationVersion,
        EngineVersion = bundleFile.Header.EngineVersion,
        FileStreamHeader = new()
        {
            Flags = AssetBundleFSHeaderFlags.HasDirectoryInfo
        }
    },
    BlockAndDirInfo =  new()
    {
        DirectoryInfos = [bundleDirectoryInfo]
    },
    DataIsCompressed = false
};

AssetsFileWriter writer = new("MyNewBundle");
newBundle.Write(writer);
writer.Close();
TimeSpan elapsed = stopwatch.Elapsed;
Console.WriteLine($"{elapsed:c} seconds");

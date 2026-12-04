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

AssetFileInfo resourceManage = globalManagersFile.GetAssetsOfType(AssetClassID.ResourceManager)[0];
AssetTypeValueField resourceManagerBaseField = manager.GetBaseField(globalManagersFileInstance, resourceManage);
AssetTypeValueField resourcesContainers = resourceManagerBaseField["m_Container.Array"];
List<AssetFileInfo> controllers = resourcesFile.GetAssetsOfType(AssetClassID.AnimatorController);
List<AssetFileInfo> clips = resourcesFile.GetAssetsOfType(AssetClassID.AnimationClip);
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

// List<EditableAnimationClip> editableClips = [];
// foreach (AssetFileInfo clip in clips)
// {
//     // string name = resourcesPathByPathId[clip.PathId];
//     // if (!name.StartsWith("animationcontrollers"))
//     //     continue;
//     // if (name.Contains("/_insides"))
//     //     continue;
//     // if (name.Contains("/_misc"))
//     //     continue;
//     // if (pathId != 7184)
//     //     continue;
//     
//     AssetTypeValueField clipBaseField = manager.GetBaseField(resourcesFileInstance, clip);
//     EditableAnimationClip newEditableClip = AnimationClipDeserializer.ReadFromSerialized(
//         clip.PathId,
//         clipBaseField,
//         manager,
//         globalManagerAssetsFileInstance);
//     // string json = JsonSerializer.Serialize(newEditableClip, new JsonSerializerOptions
//     // {
//     //     WriteIndented = true,
//     //     InferClosedTypePolymorphism = true,
//     //     NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
//     //     IncludeFields = true,
//     //     Converters = { new JsonStringEnumConverter() }
//     // });
//     // string outputPath = Path.Combine(Directory.GetCurrentDirectory(), $"{name}.json");
//     // Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
//     // File.WriteAllText(outputPath, json);
//     editableClips.Add(newEditableClip);
// }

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

// foreach (EditableAnimationClip editableClip in editableClips)
// {
//     // string name = resourcesPathByPathId[clip.PathId];
//     // if (!name.StartsWith("animationcontrollers"))
//     //     continue;
//     // if (name.Contains("/_insides"))
//     //     continue;
//     // if (name.Contains("/_misc"))
//     //     continue;
//     // if (pathId != 7184)
//     //     continue;
//     
//     // string json = JsonSerializer.Serialize(newEditableClip, new JsonSerializerOptions
//     // {
//     //     WriteIndented = true,
//     //     InferClosedTypePolymorphism = true,
//     //     NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
//     //     IncludeFields = true,
//     //     Converters = { new JsonStringEnumConverter() }
//     // });
//     // string outputPath = Path.Combine(Directory.GetCurrentDirectory(), $"{name}.json");
//     // Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
//     // File.WriteAllText(outputPath, json);
//
//     AssetTypeValueField newClip = clipPrototype.Clone();
//     AnimationClipSerializer.SerializeToUnity(editableClip, newClip, globalManagerAssetsFileInstance);
//     // WireAnimationClipPPtr(newClip, clipBaseField);
//     
//     AssetFileInfo newFileInfo = AssetFileInfo.Create(
//         newFile,
//         editableClip.OriginalPathId,
//         (int)AssetClassID.AnimationClip,
//         classDatabaseFile);
//     newFileInfo.SetNewData(newClip);
//     newFile.AssetInfos.Add(newFileInfo);
// }

AssetFileInfo beeController = controllers.Single(x => x.PathId == 8008);
AssetTypeValueField beeControllerBaseField = manager.GetBaseField(resourcesFileInstance, beeController);
AssetTypeValueField controllerPrototype = beeControllerBaseField.Clone();
AssetTypeValueField blendTreeConstantClonedPrototype = EditableAnimatorController.MakeBlendTreeConstantPrototype(controllerPrototype);
EditableAnimatorController.MakeControllerPrototype(controllerPrototype);

foreach (EditableAnimatorController editableController in editableControllers)
{
    // string name = data[0].AsString;
    // if (!name.StartsWith("animationcontrollers"))
    //     continue;
    // if (name.Contains("/_insides"))
    //     continue;
    // if (name.Contains("/_misc"))
    //     continue;
    
    AssetTypeValueField newController = controllerPrototype.Clone();
    editableController.SerializeToUnity(
        newController,
        blendTreeConstantClonedPrototype,
        clipPrototype,
        newFile,
        classDatabaseFile,
        globalManagerAssetsFileInstance);
    // EditableAnimatorController.WireAnimationClipPPtr(newController, controllerBaseField);
    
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

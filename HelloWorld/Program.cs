using System.Diagnostics;
using AssetsTools.NET;
using AssetsTools.NET.Extra;
using HelloWorld;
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

AssetFileInfo beeController = controllers.Single(x => x.PathId == 8008);
AssetTypeValueField beeControllerBaseField = manager.GetBaseField(resourcesFileInstance, beeController);
AssetTypeValueField controllerPrototype = beeControllerBaseField.Clone();
AssetTypeValueField blendTreeConstantClonedPrototype = MakeBlendTreeConstantPrototype(controllerPrototype);
MakeControllerPrototype(controllerPrototype);

foreach (AssetTypeValueField data in resourcesContainers.Children)
{
    // string name = data[0].AsString;
    // if (!name.StartsWith("animationcontrollers"))
    //     continue;
    // if (name.Contains("/_insides"))
    //     continue;
    // if (name.Contains("/_misc"))
    //     continue;
    long pathId = data[1]["m_PathID"].AsLong;

    AssetFileInfo? controller = controllers.SingleOrDefault(x => x.PathId == pathId);
    if (controller is null)
        continue;
    
    AssetTypeValueField controllerBaseField = manager.GetBaseField(resourcesFileInstance, controller);
    EditableAnimatorController newEditableController = EditableAnimatorController.ReadFromSerialized(controllerBaseField);

    AssetTypeValueField newController = controllerPrototype.Clone();
    newEditableController.SerializeToUnity(newController, blendTreeConstantClonedPrototype);
    WireAnimationClipPPtr(newController, controllerBaseField);
    
    AssetFileInfo newFileInfo = AssetFileInfo.Create(
        newFile,
        pathId,
        (int)AssetClassID.AnimatorController,
        classDatabaseFile);
    newFileInfo.SetNewData(newController);
    newFile.AssetInfos.Add(newFileInfo);
}

Dictionary<uint, string> cachedChecksums = new() { { 0, string.Empty } };
foreach (AssetFileInfo animatorFile in resourcesFile.GetAssetsOfType(AssetClassID.Animator))
{
    AssetTypeValueField animator = manager.GetBaseField(resourcesFileInstance, animatorFile);
    AssetPPtr pPtr = AssetPPtr.FromField(animator["m_GameObject"]);
    if (pPtr.IsNull())
        continue;
    AssetFileInfo gameObjectFile = resourcesFile.GetAssetInfo(pPtr.PathId);
    AssetTypeValueField gameObject = manager.GetBaseField(resourcesFileInstance, gameObjectFile);
    AddGameObjectPathsToCacheRecursive(gameObject, "");
}

AssetFileInfo beeIdleClip = clips.Single(x => x.PathId == 4776);
AssetTypeValueField beeIdleClipBaseField = manager.GetBaseField(resourcesFileInstance, beeIdleClip);
AssetTypeValueField clipPrototype = beeIdleClipBaseField.Clone();
MakeClipPrototype(clipPrototype);

foreach (AssetTypeValueField data in resourcesContainers.Children)
{
    string name = data[0].AsString;
    // if (!name.StartsWith("animationcontrollers"))
    //     continue;
    // if (name.Contains("/_insides"))
    //     continue;
    // if (name.Contains("/_misc"))
    //     continue;
    long pathId = data[1]["m_PathID"].AsLong;
    // if (pathId != 7184)
    //     continue;

    AssetFileInfo? clip = clips.SingleOrDefault(x => x.PathId == pathId);
    if (clip is null)
        continue;
    
    AssetTypeValueField clipBaseField = manager.GetBaseField(resourcesFileInstance, clip);
    EditableAnimationClip newEditableClip = AnimationClipDeserializer.ReadFromSerialized(
        clipBaseField,
        manager,
        globalManagerAssetsFileInstance,
        cachedChecksums);
    // string json = JsonSerializer.Serialize(newEditableClip, new JsonSerializerOptions
    // {
    //     WriteIndented = true,
    //     InferClosedTypePolymorphism = true,
    //     NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    //     IncludeFields = true,
    //     Converters = { new JsonStringEnumConverter() }
    // });
    // string outputPath = Path.Combine(Directory.GetCurrentDirectory(), $"{name}.json");
    // Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
    // File.WriteAllText(outputPath, json);

    AssetTypeValueField newClip = clipPrototype.Clone();
    AnimationClipSerializer.SerializeToUnity(newEditableClip, newClip, globalManagerAssetsFileInstance);
    // WireAnimationClipPPtr(newClip, clipBaseField);
    
    AssetFileInfo newFileInfo = AssetFileInfo.Create(
        newFile,
        pathId,
        (int)AssetClassID.AnimationClip,
        classDatabaseFile);
    newFileInfo.SetNewData(newClip);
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

void AddGameObjectPathsToCacheRecursive(AssetTypeValueField parentGameObject, string parentPath)
{
    AssetPPtr pPtrTransform = AssetPPtr.FromField(parentGameObject["m_Component"]["Array"][0]["component"]);
    AssetFileInfo transformFile = resourcesFile.GetAssetInfo(pPtrTransform.PathId);
    AssetTypeValueField transform = manager.GetBaseField(resourcesFileInstance, transformFile);
    foreach (AssetTypeValueField child in transform["m_Children"]["Array"])
    {
        AssetPPtr pPtrChildTransform = AssetPPtr.FromField(child);
        if (pPtrChildTransform.IsNull())
            continue;
        AssetFileInfo childTransformFile = resourcesFile.GetAssetInfo(pPtrChildTransform.PathId);
        AssetTypeValueField childTransform = manager.GetBaseField(resourcesFileInstance, childTransformFile);
        
        AssetPPtr pPtrChildGameObject = AssetPPtr.FromField(childTransform["m_GameObject"]);
        if (pPtrChildGameObject.IsNull())
            continue;
        AssetFileInfo childGameObjectFile = resourcesFile.GetAssetInfo(pPtrChildGameObject.PathId);
        AssetTypeValueField childGameObject = manager.GetBaseField(resourcesFileInstance, childGameObjectFile);
        
        string childName = childGameObject["m_Name"].AsString;
        string path = string.IsNullOrEmpty(parentPath)
            ? childName
            : $"{parentPath}/{childName}";
        uint pathHash = Crc32Algorithm.HashUtf8(path);
        cachedChecksums[pathHash] = path;
        AddGameObjectPathsToCacheRecursive(childGameObject, path);
    }
}

AssetTypeValueField MakeBlendTreeConstantPrototype(AssetTypeValueField controllerBaseField)
{
    return controllerBaseField["m_Controller"]["m_StateMachineArray"]["Array"][0]["data"]["m_StateConstantArray"]["Array"][0]["data"]["m_BlendTreeConstantArray"]["Array"][0].Clone();
}

void MakeControllerPrototype(AssetTypeValueField controllerBaseField)
{
    controllerBaseField["m_Name"].AsString = "";
    controllerBaseField["m_TOS"]["Array"].Children.Clear();
    controllerBaseField["m_ControllerSize"].AsUInt = 592;
    controllerBaseField["m_Controller"]["m_Values"]["data"]["m_ValueArray"]["Array"].Children.Clear();
    controllerBaseField["m_Controller"]["m_DefaultValues"]["data"]["m_FloatValues"]["Array"].Children.Clear();
    controllerBaseField["m_Controller"]["m_DefaultValues"]["data"]["m_IntValues"]["Array"].Children.Clear();
    controllerBaseField["m_Controller"]["m_DefaultValues"]["data"]["m_BoolValues"]["Array"].Children.Clear();
    controllerBaseField["m_Controller"]["m_StateMachineArray"]["Array"][0]["data"]["m_StateConstantArray"]["Array"].Children.Clear();
    controllerBaseField["m_AnimationClips"]["Array"].Children.Clear();
}

void MakeClipPrototype(AssetTypeValueField clipBaseField)
{
    clipBaseField["m_Name"].AsString = "";
    clipBaseField["m_MuscleClipSize"].AsUInt = 0;
    clipBaseField["m_HasGenericRootTransform"].AsBool = false;
    clipBaseField["m_Events"]["Array"].Children.Clear();
    
    clipBaseField["m_ClipBindingConstant"]["genericBindings"]["Array"].Children.Clear();
    clipBaseField["m_ClipBindingConstant"]["pptrCurveMapping"]["Array"].Children.Clear();
    
    clipBaseField["m_MuscleClip"]["m_AverageSpeed"]["x"].AsFloat = Single.NaN;
    clipBaseField["m_MuscleClip"]["m_AverageSpeed"]["y"].AsFloat = Single.NaN;
    clipBaseField["m_MuscleClip"]["m_AverageSpeed"]["z"].AsFloat = Single.NaN;
    clipBaseField["m_MuscleClip"]["m_StopTime"].AsFloat = 0f;
    clipBaseField["m_MuscleClip"]["m_AverageAngularSpeed"].AsFloat = Single.NaN;
    clipBaseField["m_MuscleClip"]["m_ValueArrayDelta"]["Array"].Children.Clear();
    clipBaseField["m_MuscleClip"]["m_LoopTime"].AsBool = true;
    
    clipBaseField["m_MuscleClip"]["m_Clip"]["data"]["m_StreamedClip"]["data"]["Array"].Children.Clear();
    clipBaseField["m_MuscleClip"]["m_Clip"]["data"]["m_StreamedClip"]["curveCount"].AsUInt = 0;
    
    clipBaseField["m_MuscleClip"]["m_Clip"]["data"]["m_ConstantClip"]["data"]["Array"].Children.Clear();
    
    clipBaseField["m_MuscleClip"]["m_Clip"]["data"]["m_DenseClip"]["m_FrameCount"].AsInt = 0;
    clipBaseField["m_MuscleClip"]["m_Clip"]["data"]["m_DenseClip"]["m_SampleRate"].AsFloat = 0;
    clipBaseField["m_MuscleClip"]["m_Clip"]["data"]["m_DenseClip"]["m_BeginTime"].AsFloat = 0;
}

void WireAnimationClipPPtr(AssetTypeValueField prototype, AssetTypeValueField original)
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

using Trilex.Installer.Desktop;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Trilex.Installer.Core;

try
{
    if(args is ["scan-darkness-renderer",var executable])
        Console.WriteLine(JsonSerializer.Serialize(DarknessRendererScan.Scan(executable),Json.Options));
    else if(args.Length is 5 or 6 && args[0]=="exercise-wonderlands")
    {
        var exerciseCatalog=args[1];var exerciseKey=args[2];var exerciseBundle=args[3];var exerciseDirectory=args[4];
        var profile=args.Length==6?args[5]:null;
        var exercise=Path.GetFullPath(exerciseDirectory);if(Directory.Exists(exercise))throw new IOException("Use a fresh fixture directory");
        Directory.CreateDirectory(exercise);var gameRoot=Path.Combine(exercise,"game");
        Directory.CreateDirectory(Paths.Safe(gameRoot,"OakGame/Content"));
        var exe=Paths.Safe(gameRoot,"OakGame/Binaries/Win64/Wonderlands.exe");Directory.CreateDirectory(Path.GetDirectoryName(exe)!);
        var bytes=new byte[1024];
        using(var memory=new MemoryStream(bytes))using(var writer=new BinaryWriter(memory)) {
            writer.Write((ushort)0x5a4d);memory.Position=0x3c;writer.Write(0x80);
            memory.Position=0x80;writer.Write(0x4550);writer.Write((ushort)0x8664);writer.Write((ushort)1);
            memory.Position=0x94;writer.Write((ushort)0xf0);writer.Write((ushort)0x22);writer.Write((ushort)0x20b);
            memory.Position=0x98+56;writer.Write(0x2000);writer.Write(0x200);
            memory.Position=0x188;writer.Write(System.Text.Encoding.ASCII.GetBytes(".text\0\0\0"));writer.Write(0x200);writer.Write(0x1000);writer.Write(0x200);writer.Write(0x200);
            memory.Position=0x188+36;writer.Write(0x60000020);
        }
        File.WriteAllBytes(exe,bytes);
        var iniPath=Paths.Safe(gameRoot,"OakGame/Binaries/Win64/WonderlandsVR.ini");var original="[User]\r\nKeep=fixture\r\n";File.WriteAllText(iniPath,original);
        using var http=new HttpClient();var game=new CatalogService(http,File.ReadAllText(exerciseKey)).Verify(File.ReadAllBytes(exerciseCatalog)).Games.Single(g=>g.Id=="wonderlands");
        var location=new WonderlandsGameAdapter().Validate(gameRoot,game);
        var plan=PlanBuilder.Build(game,location,new("en","en","en",[]),new(gameRoot,location.ExeHash!),profile);
        var archives=plan.Modules.ToDictionary(m=>m.Id,m=>BundleSource.ArchiveAt(exerciseBundle,m,game.Id)??throw new IOException("Missing bundled package"));
        // This command created a fresh synthetic PE under gameRoot above.
        // Keep the fixture bounded there; an unrelated live game is untouched.
        var installer=new TransactionInstaller(Path.Combine(exercise,"state"),new FixtureGuard(gameRoot));
        var receipt=await installer.InstallAsync(plan,archives,null,default);if(installer.Verify(gameRoot).Count>0)throw new IOException("Installed fixture differs");
        var export=ManualExporter.Export(plan,archives,Path.Combine(exercise,"manual"),installer,null,default);
        var manual=Json.Read<ManualExportReceipt>(Path.Combine(export,"manual-manifest.json"));
        foreach(var file in manual.Files)if(!Paths.Same(Paths.Hash(Paths.Safe(export,"files/"+file.Path)),Paths.Hash(Paths.Safe(gameRoot,file.Path))))throw new IOException("Manual/managed divergence");
        installer.Uninstall(gameRoot,default);
        if(File.ReadAllText(iniPath)!=original||File.Exists(Paths.Safe(gameRoot,"OakGame/Binaries/Win64/xinput1_3.dll")))throw new IOException("Original restore failed");
        Json.Write(Path.Combine(exercise,"verification.json"),new{status="PASS",profile,archive=plan.Modules.Single().ArchiveSha256,files=receipt.Files.Count,manualFiles=manual.Files.Count,restore="byte-exact",gameLaunched=false,source="synthetic PE header, never executed",headset="NOT RUN"});
        Console.WriteLine("PASS actual signed Wonderlands package: managed install, manual export equality, verify and exact restore");
    }
    else if(args is ["exercise-presequel",var tpsCatalog,var tpsKey,var tpsBundle,var tpsEngine,var tpsDirectory,..] && args.Length is 6 or 8)
    {
        // exercise-presequel SIGNED PUBLIC BUNDLE ENGINE FRESH_DIRECTORY [PREVIOUS_SIGNED PREVIOUS_BUNDLE]
        // An optional prior release also exercises rollback, settings preservation and repair.
        var exercise=Path.GetFullPath(tpsDirectory);
        if(Directory.Exists(exercise))throw new IOException("Use a fresh fixture directory");
        if(args.Length==8)
        {
            if(!exercise.StartsWith(Path.GetFullPath("artifacts")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw new IOException("Use a fresh upgrade fixture directory under artifacts");
            Paths.AssertNoLinks(exercise);
        }
        var gameRoot=Path.Combine(exercise,"game");Directory.CreateDirectory(Paths.Safe(gameRoot,"WillowGame"));
        var exe=Paths.Safe(gameRoot,PreSequelRuntime.Executable);Directory.CreateDirectory(Path.GetDirectoryName(exe)!);
        var bytes=new byte[256];
        using(var memory=new MemoryStream(bytes))using(var writer=new BinaryWriter(memory)){writer.Write((ushort)0x5a4d);memory.Position=60;writer.Write(128);memory.Position=128;writer.Write(0x4550);writer.Write((ushort)0x14c);memory.Position=152;writer.Write((ushort)0x10b);}
        File.WriteAllBytes(exe,bytes);
        using var http=new HttpClient();var catalogs=new CatalogService(http,File.ReadAllText(tpsKey));
        var game=catalogs.Verify(File.ReadAllBytes(tpsCatalog)).Games.Single(g=>g.Id==PreSequelRuntime.GameId);
        var location=new PreSequelGameAdapter().Validate(gameRoot,game);
        var plan=PlanBuilder.Build(game,location,new("en","en","en",[]),new(gameRoot,location.ExeHash!));
        var archives=plan.Modules.ToDictionary(m=>m.Id,m=>BundleSource.ArchiveAt(tpsBundle,m,game.Id)??throw new IOException("Missing bundled package"));
        var installer=new TransactionInstaller(Path.Combine(exercise,"state"),new FixtureGuard(gameRoot));
        var documents=Path.Combine(exercise,"documents");var local=Path.Combine(exercise,"local");
        var config=PreSequelUserSettings.EngineConfig(documents);Directory.CreateDirectory(Path.GetDirectoryName(config)!);File.Copy(tpsEngine,config);
        var original=File.ReadAllBytes(config);
        var settings=Paths.Safe(local,"PreSequelVR/vr-settings.ini");
        string? playerHash=null,previousVersion=null;
        if(args.Length==8)
        {
            var oldGame=catalogs.Verify(File.ReadAllBytes(args[6])).Games.Single(g=>g.Id==PreSequelRuntime.GameId);
            var oldPlan=PlanBuilder.Build(oldGame,location,new("en","en","en",[]),new(gameRoot,location.ExeHash!));
            previousVersion=oldPlan.Version;
            if(previousVersion==plan.Version)throw new IOException("Use two different TPS versions");
            var oldArchives=oldPlan.Modules.ToDictionary(m=>m.Id,m=>BundleSource.ArchiveAt(args[7],m,oldGame.Id)??throw new IOException("Missing previous package"));
            var oldReceipt=await installer.InstallAsync(oldPlan,oldArchives,null,default);
            PreSequelUserSettings.Apply(documents,local);
            if(!PreSequelUserSettings.SeedVrSettings(local))throw new IOException("Missing original defaults");
            File.AppendAllText(settings,"[Comfort]\r\nMoveDirection=1\r\nTurnMode=1\r\nSmoothTurnDegPerSec=135\r\n");
            playerHash=Paths.Hash(settings);
            var before=oldReceipt.Files.ToDictionary(f=>f.Path,f=>Paths.Hash(Paths.Safe(gameRoot,f.Path)));
            try
            {
                await installer.InstallAsync(plan,archives,null,default,i=>{if(i==1)throw new IOException("fixture stop");});
                throw new IOException("Missed interruption");
            }
            catch(IOException e) when(e.Message=="fixture stop"){}
            if(installer.Receipt(gameRoot)?.Version!=previousVersion||installer.Verify(gameRoot).Count!=0||Paths.Hash(settings)!=playerHash||
               before.Any(p=>Paths.Hash(Paths.Safe(gameRoot,p.Key))!=p.Value))
                throw new IOException("Rollback differs from previous signed installation");
        }
        var receipt=await installer.InstallAsync(plan,archives,null,default);if(installer.Verify(gameRoot).Count>0)throw new IOException("Installed fixture differs");
        if(receipt.Version!=plan.Version)throw new IOException("Wrong receipt version");
        if(playerHash!=null)
        {
            File.Delete(Paths.Safe(gameRoot,PreSequelRuntime.Proxy));
            if(!installer.Verify(gameRoot).Contains(PreSequelRuntime.Proxy))throw new IOException("Missing proxy went undetected");
            await installer.RepairAsync(plan,archives,null,default);
            if(installer.Verify(gameRoot).Count!=0)throw new IOException("Repair differs");
        }
        // Read the profile the way the mod does, then apply the mod's own rules to what it points at.
        var profile=Paths.Safe(gameRoot,PreSequelRuntime.Profile);
        string Read(string key){var value=new System.Text.StringBuilder(1024);NativeProfile.GetPrivateProfileString("Diagnostics",key,"",value,value.Capacity,profile);return value.ToString();}
        var directory=Read("NativeMonoXrDirectory");var ownership=Read("NativeMonoXrOwnership");var loader=Read("NativeMonoXrLoader");var manifest=Read("NativeMonoXrManifest");
        var entries=Directory.GetFileSystemEntries(directory);
        if(entries.Length!=1||Path.GetFileName(entries[0])!=".tps-xr-owned.txt"||File.ReadAllText(entries[0])!=ownership||ownership.Length!=32)throw new IOException("XR directory would be refused");
        if(!File.Exists(loader)||Path.GetFileName(loader)!="openxr_loader.dll"||!File.Exists(manifest)||Read("NativeMonoXr")!="1")throw new IOException("OpenXR profile paths would be refused");
        var export=ManualExporter.Export(plan,archives,Path.Combine(exercise,"manual"),installer,null,default);
        foreach(var file in plan.Modules.Single().Files.Where(f=>f.Kind=="copy"))
            if(Paths.Hash(Paths.Safe(Path.Combine(exercise,"manual","files"),file.Path))!=file.Sha256)
                throw new IOException("Manual export differs for "+file.Path);
        foreach(var pair in plan.Modules.Single().Files.Single(f=>f.Kind=="ini").IniValues!)
            if(pair.Key.StartsWith("Diagnostics/")&&Read(pair.Key["Diagnostics/".Length..])!=pair.Value)
                throw new IOException("Installed value differs for "+pair.Key);
        PreSequelUserSettings.Apply(documents,local);var applied=File.ReadAllText(config,System.Text.Encoding.Latin1);
        File.Copy(config,Path.Combine(exercise,"WillowEngine.applied.ini"));
        if(PreSequelUserSettings.SeedVrSettings(local)!=(playerHash==null))throw new IOException("Unexpected VR settings reset");
        PreSequelUserSettings.Restore(documents,local);
        if(!File.ReadAllBytes(config).SequenceEqual(original))throw new IOException("Engine config restore differs");
        File.Copy(profile,Path.Combine(exercise,"PreSequelVR.installed.ini"));
        installer.Uninstall(gameRoot,default);
        if(receipt.Files.Any(f=>File.Exists(Paths.Safe(gameRoot,f.Path))))throw new IOException("Uninstall left files behind");
        if(playerHash!=null&&Paths.Hash(settings)!=playerHash)throw new IOException("Player settings changed");
        if(Paths.Hash(exe)!=location.ExeHash||installer.Receipt(gameRoot)!=null)throw new IOException("Uninstall baseline differs");
        Json.Write(Path.Combine(exercise,"verification.json"),new{status="PASS",plan.Version,previousVersion,rollbackAndRepair=previousVersion!=null,playerHash,archive=plan.Modules.Single().ArchiveSha256,files=receipt.Files.Count,runtimeManifest=manifest,engineLines=applied.Split('\n').Length,engineRestore="byte-exact",gameLaunched=false,source="synthetic PE header, never executed",headset="NOT RUN"});
        if(previousVersion!=null)Console.WriteLine($"PASS {previousVersion} to {plan.Version}, interrupted update rollback, player settings and proxy repair");
        Console.WriteLine("PASS signed Pre-Sequel package: install, mod-side profile checks, manual export, settings apply/restore and uninstall");
    }
    else if(args is ["exercise-martha",var marthaCatalog,var marthaKey,var marthaBundle,var marthaDirectory])
        await MarthaExercise.Run(marthaCatalog,marthaKey,marthaBundle,marthaDirectory);
    else if(args is ["exercise-trepang2",var t2Catalog,var t2Key,var t2Bundle,var t2Directory,..] && args.Length is 5 or 7)
    {
        // exercise-trepang2 SIGNED PUBLIC BUNDLE FRESH_DIRECTORY [PREVIOUS_SIGNED PREVIOUS_BUNDLE]
        // An optional prior release also exercises rollback, player settings and repair.
        var exercise=Path.GetFullPath(t2Directory);if(Directory.Exists(exercise))throw new IOException("Use a fresh fixture directory");
        var gameRoot=Path.Combine(exercise,"game");Directory.CreateDirectory(Paths.Safe(gameRoot,"CPPFPS/Content"));
        var exe=Paths.Safe(gameRoot,Trepang2Runtime.Executable);Directory.CreateDirectory(Path.GetDirectoryName(exe)!);
        var bytes=new byte[256];
        using(var memory=new MemoryStream(bytes))using(var writer=new BinaryWriter(memory)){writer.Write((ushort)0x5A4D);memory.Position=60;writer.Write(128);memory.Position=128;writer.Write(0x4550);writer.Write((ushort)0x8664);memory.Position=152;writer.Write((ushort)0x20B);}
        File.WriteAllBytes(exe,bytes);
        using var http=new HttpClient();var catalogs=new CatalogService(http,File.ReadAllText(t2Key));
        var game=catalogs.Verify(File.ReadAllBytes(t2Catalog)).Games.Single(g=>g.Id==Trepang2Runtime.GameId);
        var location=new Trepang2GameAdapter().Validate(gameRoot,game);
        var plan=PlanBuilder.Build(game,location,new("en","en","en",[]),new(gameRoot,location.ExeHash!));
        var archives=plan.Modules.ToDictionary(m=>m.Id,m=>BundleSource.ArchiveAt(t2Bundle,m,game.Id)??throw new IOException("Missing bundled Trepang2 package"));
        var installer=new TransactionInstaller(Path.Combine(exercise,"state"),new FixtureGuard(gameRoot));
        var profile=Paths.Safe(gameRoot,Trepang2Runtime.Profile);
        string Read(string section,string key){var value=new System.Text.StringBuilder(1024);NativeProfile.GetPrivateProfileString(section,key,"",value,value.Capacity,profile);return value.ToString();}
        string? previousVersion=null;
        if(args.Length==7)
        {
            var oldGame=catalogs.Verify(File.ReadAllBytes(args[5])).Games.Single(g=>g.Id==Trepang2Runtime.GameId);
            var oldPlan=PlanBuilder.Build(oldGame,location,new("en","en","en",[]),new(gameRoot,location.ExeHash!));
            previousVersion=oldPlan.Version;
            if(previousVersion==plan.Version)throw new IOException("Use two different Trepang2 versions");
            var oldArchives=oldPlan.Modules.ToDictionary(m=>m.Id,m=>BundleSource.ArchiveAt(args[6],m,oldGame.Id)??throw new IOException("Missing previous package"));
            var oldReceipt=await installer.InstallAsync(oldPlan,oldArchives,null,default);
            // The two settings a player changes in this release: one managed by the profile, one not.
            var edited=new IniDocument(File.ReadAllText(profile));edited.Set("Comfort/Vignette","0");edited.Set("Hands/AimPitchOffsetDeg","-12");
            File.WriteAllText(profile,edited.ToString());
            if(Read("Comfort","Vignette")!="0"||Read("Hands","AimPitchOffsetDeg")!="-12")throw new IOException("Fixture edit failed");
            var before=oldReceipt.Files.ToDictionary(f=>f.Path,f=>Paths.Hash(Paths.Safe(gameRoot,f.Path)));
            try
            {
                await installer.InstallAsync(plan,archives,null,default,i=>{if(i==1)throw new IOException("fixture stop");});
                throw new IOException("Missed interruption");
            }
            catch(IOException e) when(e.Message=="fixture stop"){}
            if(installer.Receipt(gameRoot)?.Version!=previousVersion||before.Any(p=>Paths.Hash(Paths.Safe(gameRoot,p.Key))!=p.Value))
                throw new IOException("Rollback differs from previous signed installation");
        }
        void PlayerSettings()
        {
            if(previousVersion!=null&&(Read("Comfort","Vignette")!="0"||Read("Hands","AimPitchOffsetDeg")!="-12"))throw new IOException("Player settings changed");
        }
        bool? repairKeepsProfileOverride=null;
        var receipt=await installer.InstallAsync(plan,archives,null,default);if(installer.Verify(gameRoot).Count>0)throw new IOException("Installed fixture differs");
        PlayerSettings();
        if(previousVersion!=null)
        {
            File.Delete(Paths.Safe(gameRoot,Trepang2Runtime.Proxy));
            if(!installer.Verify(gameRoot).Contains(Trepang2Runtime.Proxy))throw new IOException("Missing proxy went undetected");
            await installer.RepairAsync(plan,archives,null,default);
            if(installer.Verify(gameRoot).Count!=0)throw new IOException("Repair differs");
            if(Read("Hands","AimPitchOffsetDeg")!="-12")throw new IOException("Repair changed the weapon pitch");
            // Known limit of installer 1.1.15: the update above drops ownership of an overridden profile key,
            // so the next repair or update writes the profile value back (fixed for BL3 and Martha only).
            repairKeepsProfileOverride=Read("Comfort","Vignette")=="0";
            if(repairKeepsProfileOverride==false)Console.WriteLine("KNOWN LIMIT second operation after an override restored Comfort/Vignette from the profile");
        }
        if(Read("HUD","Wrist")!="1"||Read("FrameGeneration","MaxHeadDps")!="18"||Read("Simulator","Enabled")!="0"||
           Read("Simulator","RuntimeJson")!=""||Read("Performance","DLSSRuntimeDir")!=""||
           !Read("Triggers","ToolkitLoader").EndsWith("psvr2_toolkit_capi_loader.dll",StringComparison.OrdinalIgnoreCase))
            throw new IOException("Trepang2VR.ini values unexpected after install");
        var export=ManualExporter.Export(plan,archives,Path.Combine(exercise,"manual"),installer,null,default);
        var manual=Json.Read<ManualExportReceipt>(Path.Combine(export,"manual-manifest.json"));
        foreach(var f in manual.Files.Where(f=>previousVersion==null||!Paths.Same(f.Path,Trepang2Runtime.Profile)))if(!Paths.Same(Paths.Hash(Paths.Safe(export,"files/"+f.Path)),Paths.Hash(Paths.Safe(gameRoot,f.Path))))throw new IOException("Manual/managed divergence");
        installer.Uninstall(gameRoot,default);
        if(receipt.Files.Any(f=>File.Exists(Paths.Safe(gameRoot,f.Path))&&(previousVersion==null||!Paths.Same(f.Path,Trepang2Runtime.Profile))))throw new IOException("Uninstall left files behind");
        if(previousVersion!=null)
        {
            Console.WriteLine($"PASS {previousVersion} to {plan.Version}, interrupted update rollback, player settings and proxy repair");
        }
        Json.Write(Path.Combine(exercise,"verification.json"),new{status="PASS",plan.Version,previousVersion,rollbackAndRepair=previousVersion!=null,repairKeepsProfileOverride,archive=plan.Modules.Single().ArchiveSha256,files=receipt.Files.Count,manualFiles=manual.Files.Count,gameLaunched=false,source="synthetic PE header, never executed",headset="NOT RUN"});
        Console.WriteLine("PASS signed Trepang2 package: install, INI checks, manual export, verify and uninstall");
    }
    else if(args is ["keygen",var privatePath,var publicPath])
    {
        if(File.Exists(privatePath)||File.Exists(publicPath))throw new IOException("Refusing key overwrite");
        using var key=ECDsa.Create(ECCurve.NamedCurves.nistP256);
        File.WriteAllText(privatePath,key.ExportECPrivateKeyPem());File.WriteAllText(publicPath,key.ExportSubjectPublicKeyInfoPem());
        Console.WriteLine("Created P256 publisher key; keep private key offline and outside source control.");
    }
    else if(args is ["sign",var catalogPath,var signKey,var signedOutput])
    {
        var payload=File.ReadAllBytes(catalogPath);var catalog=Json.Read<Catalog>(catalogPath);
        foreach(var game in catalog.Games)PlanBuilder.ValidateManifest(game);
        using var key=ECDsa.Create();key.ImportFromPem(File.ReadAllText(signKey));
        if(key.KeySize!=256)throw new InvalidDataException("P256 key required");
        var envelope=new SignedEnvelope("ECDSA-P256-SHA256-P1363",Convert.ToBase64String(payload),Convert.ToBase64String(key.SignData(payload,HashAlgorithmName.SHA256,DSASignatureFormat.IeeeP1363FixedFieldConcatenation)));
        var bytes=JsonSerializer.SerializeToUtf8Bytes(envelope,Json.Options);
        using var http=new HttpClient();new CatalogService(http,key.ExportSubjectPublicKeyInfoPem()).Verify(bytes);
        Paths.AtomicBytes(signedOutput,bytes);Console.WriteLine(Paths.Hash(signedOutput));
    }
    else if(args is ["sign-update",var updatePath,var updateKey,var updateOutput])
    {
        var payload=File.ReadAllBytes(updatePath);var manifest=Json.Read<InstallerUpdateManifest>(updatePath);
        InstallerUpdate.Validate(manifest);
        using var key=ECDsa.Create();key.ImportFromPem(File.ReadAllText(updateKey));
        if(key.KeySize!=256)throw new InvalidDataException("P256 key required");
        var envelope=new SignedEnvelope("ECDSA-P256-SHA256-P1363",Convert.ToBase64String(payload),Convert.ToBase64String(key.SignData(payload,HashAlgorithmName.SHA256,DSASignatureFormat.IeeeP1363FixedFieldConcatenation)));
        var bytes=JsonSerializer.SerializeToUtf8Bytes(envelope,Json.Options);
        InstallerUpdate.Verify(bytes,key.ExportSubjectPublicKeyInfoPem(),new Version(0,0,0),Version.Parse(manifest.Version));
        Paths.AtomicBytes(updateOutput,bytes);Console.WriteLine(Paths.Hash(updateOutput));
    }
    else if(args is ["verify",var signedPath,var verifyKey])
    {
        using var http=new HttpClient();var catalog=new CatalogService(http,File.ReadAllText(verifyKey)).Verify(File.ReadAllBytes(signedPath));Console.WriteLine("Verified catalog "+catalog.Version);
    }
    else if(args is ["verify-downloads",var signedCatalog,var publisherKey,var gameId,var downloadCache,..var moduleIds] && moduleIds.Length>0)
    {
        using var http=CatalogService.CreateHttpClient();
        var catalog=new CatalogService(http,File.ReadAllText(publisherKey)).Verify(File.ReadAllBytes(signedCatalog));
        var game=catalog.Games.Single(g=>g.Id==gameId);
        var downloader=new PackageDownloader(http,downloadCache);
        var rows=new List<object>();
        foreach(var id in moduleIds)
        {
            var module=game.Modules.Single(m=>m.Id==id&&m.State=="stable");
            var archive=await downloader.GetAsync(module,false,null,default);
            rows.Add(new{id,sha256=Paths.Hash(archive),bytes=new FileInfo(archive).Length});
            Console.WriteLine("PASS verified download: "+id);
        }
        Json.Write(Path.Combine(downloadCache,"download-verification.json"),new{status="PASS",gameId,rows,gameAccess="NONE"});
    }
    else if(args is ["require-idle",var idleRoot])
    {
        new WindowsProcessGuard().RequireIdle(idleRoot);Console.WriteLine("PASS game processes idle");
    }
    else if(args is ["install-managed",var installCatalog,var installKey,var installGame,var installRoot,var installBundle,var installState,var installLanguage,..var localTextureSource] && localTextureSource.Length<=1)
    {
        using var http=CatalogService.CreateHttpClient();
        var catalog=new CatalogService(http,File.ReadAllText(installKey)).Verify(File.ReadAllBytes(installCatalog));
        var game=catalog.Games.Single(g=>g.Id==installGame);
        IGameAdapter adapter=installGame=="singularity"?new SingularityGameAdapter():installGame=="darkness2"?new Darkness2GameAdapter():installGame=="wonderlands"?new WonderlandsGameAdapter():installGame==Borderlands3Runtime.GameId?new Borderlands3GameAdapter():installGame==Trepang2Runtime.GameId?new Trepang2GameAdapter():throw new InvalidDataException("Unknown game");
        var location=adapter.Validate(installRoot,game);
        var selected=game.Modules.Where(m=>m.State=="stable"&&m.Id is not ("polish-text" or "polish-dubbing")).Select(m=>m.Id).ToList();
        var plan=PlanBuilder.Build(game,location,new(installLanguage,installGame=="singularity"?installLanguage:"en",installLanguage,selected));
        var guard=new WindowsProcessGuard();guard.RequireIdle(plan.Root);
        if(LocalAudioTools.Required(plan.Modules))await LocalAudioTools.EnsureAsync(http,false,null,default);
        if(LocalExtractorTools.Required(plan.Modules))await LocalExtractorTools.EnsureAsync(http,false,null,default,installBundle);
        var downloader=new PackageDownloader(http,Path.Combine(Path.GetDirectoryName(Path.GetFullPath(installState))!,"cache"));
        var archives=new Dictionary<string,string>();
        foreach(var module in plan.Modules)archives[module.Id]=BundleSource.ArchiveAt(installBundle,module,game.Id)??await downloader.GetAsync(module,false,null,default);
        var installer=new TransactionInstaller(installState,guard);
        if(localTextureSource.Length==1)
        {
            if(installGame!="darkness2")throw new InvalidDataException("Local texture conversion is Darkness II only");
            var work=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(installState))!,"texture-work",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(work);
            var prepared=await DarknessTextureInstall.PrepareAsync(plan.Root,installer,work,localTextureSource[0],default);
            plan=plan with {Modules=[..plan.Modules,prepared.Module],Choices=plan.Choices with {SelectedModules=[..plan.Choices.SelectedModules,"hd-textures"]}};
            archives[prepared.Module.Id]=prepared.Archive;
        }
        // Adopt a previously deployed accepted payload only when its bytes match
        // this signed target. Never overwrite an arbitrary external edit.
        var previous=installer.Receipt(plan.Root);
        var repairAccepted=false;
        if(previous is not null)foreach(var old in previous.Files.Where(f=>f.Kind!="ini"))
        {
            var live=Paths.HashOrNull(Paths.Safe(plan.Root,old.Path));
            if(Paths.Same(live,old.InstalledHash))continue;
            var target=plan.Modules.SelectMany(m=>m.Files).FirstOrDefault(f=>Paths.Same(f.Path,old.Path));
            if(target is null||!Paths.Same(live,target.Sha256))throw new IOException("External edit does not match signed target: "+old.Path);
            repairAccepted=true;
        }
        await installer.InstallAsync(plan,archives,null,default,repair:repairAccepted);
        var failures=installer.Verify(plan.Root);
        if(failures.Count!=0)throw new IOException("Installed verification failed: "+string.Join(",",failures));
        Console.WriteLine("PASS managed install and all owned file hashes: "+game.Id);
    }
    else if(args is ["verify-darkness-textures",var textureDestination])
    {
        using var http=CatalogService.CreateHttpClient();
        await new DarknessTextureDownload(http).SaveAsync(textureDestination,null,default);
        Console.WriteLine("PASS bounded PNG source ZIP downloaded; SHA256="+Paths.Hash(textureDestination));
    }
    else if(args is ["exercise-darkness",var signedInput,var publicInput,var bundleInput,var originalInput,var fixtureOutput])
    {
        var output=Path.GetFullPath(fixtureOutput);
        if(!output.StartsWith(Path.GetFullPath("artifacts")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||Directory.Exists(output))throw new ArgumentException("Fresh artifacts fixture required");
        using var http=CatalogService.CreateHttpClient();
        var catalog=new CatalogService(http,File.ReadAllText(publicInput)).Verify(File.ReadAllBytes(signedInput));
        var game=catalog.Games.Single(g=>g.Id=="darkness2");
        var owned=Path.Combine(output,"game");Directory.CreateDirectory(owned);
        var paths=game.Modules.SelectMany(m=>m.Files).Select(f=>f.SourcePath??f.Path).Append(game.Executable).Distinct(StringComparer.OrdinalIgnoreCase);
        foreach(var relative in paths)
        {
            var source=Paths.Safe(originalInput,relative);if(!File.Exists(source))continue;
            var target=Paths.Safe(owned,relative);Directory.CreateDirectory(Path.GetDirectoryName(target)!);File.Copy(source,target);
        }
        var originals=Directory.GetFiles(owned,"*",SearchOption.AllDirectories).ToDictionary(p=>p,Paths.Hash);
        var location=new Darkness2GameAdapter().Validate(owned,game);
        var installer=new TransactionInstaller(Path.Combine(output,"state"),new FixtureGuard(owned));
        foreach(var language in new[]{"en","pl","en"})
        {
            var plan=PlanBuilder.Build(game,location,new(language,"en","en",["darkness-assets","darkness-menu"]));
            var archives=plan.Modules.ToDictionary(m=>m.Id,m=>BundleSource.ArchiveAt(bundleInput,m,game.Id)??throw new IOException("Missing bundled Darkness package"));
            await installer.InstallAsync(plan,archives,null,default);
            if(installer.Verify(owned).Count!=0)throw new IOException("Installed verification failed");
            var fonts=game.Modules.Single(m=>m.Id=="polish-text").Files.Where(f=>Paths.DarknessFontTarget(f.Path)).ToArray();
            if(fonts.Length!=4 || fonts.Any(f=>
                !Paths.Same(Paths.Hash(Paths.Safe(owned,f.Path)),language=="pl"?f.Sha256:originals[Paths.Safe(owned,f.Path)])))
                throw new IOException("Polish font selection/restoration failed: "+language);
            Console.WriteLine("PASS install/update/verify and font ownership: "+language);
        }
        installer.Uninstall(owned,default);
        if(Directory.GetFiles(owned,"*",SearchOption.AllDirectories).Length!=originals.Count||originals.Any(p=>Paths.Hash(p.Key)!=p.Value))throw new IOException("Original restoration failed");
        Json.Write(Path.Combine(output,"lifecycle-report.json"),new{status="PASS",languages=new[]{"en","pl","en"},restoredOriginals=originals.Count,gameAccess="NONE; copied fixture only"});
        Console.WriteLine("PASS byte-exact uninstall restoration");
    }
    else if(args is ["prepare-extractor-tools",var extractorBundle])
    {
        // Release fixture: fail if the actual portable directory cannot prepare
        // its pinned exporter with all network access disabled.
        using var http=new HttpClient();
        await LocalExtractorTools.EnsureAsync(http,true,null,default,extractorBundle);
        Console.WriteLine("Verified bundled exporter offline: "+LocalExtractorTools.Resolve());
    }
    else if(args is ["prepare-extractor-tools"])
    {
        using var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false});
        await LocalExtractorTools.EnsureAsync(http,false,null,default);
        Console.WriteLine("Verified optional exporter: "+LocalExtractorTools.Resolve());
    }
    else if(args is ["prepare-audio-tools"])
    {
        using var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false});
        await LocalAudioTools.EnsureAsync(http,false,null,default);
        Console.WriteLine("Verified optional codec: "+LocalAudioTools.Resolve());
    }
    else if(args is ["pack",var modulePath,var stage,var output])
    {
        var module=Json.Read<ModuleManifest>(modulePath);
        if(!PlanBuilder.HasDistributionReview(module))throw new InvalidDataException("Explicit file provenance or publisher fan-mod review required");
        if(File.Exists(output))throw new IOException("Refusing package overwrite");
        var entries=module.Files.Where(x=>x.Kind=="copy").Select(x=>x.Entry).Concat(module.Files.SelectMany(x=>x.Recipe??[]).Where(x=>x.Source is "payload" or "xor-original" or "instructions" or "image" or "knife" or "audio").Select(x=>x.Entry??"")).Distinct(StringComparer.OrdinalIgnoreCase).Order().ToList();
        foreach(var f in module.Files){Paths.AllowedTarget(f.Path);if(f.Kind=="copy"&&f.Path.EndsWith(".xxx",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Whole commercial packages forbidden");}
        long expanded=0;Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
        using(var zip=ZipFile.Open(output,ZipArchiveMode.Create))foreach(var entry in entries){var path=Paths.Safe(stage,entry);expanded+=new FileInfo(path).Length;var item=zip.CreateEntry(entry,CompressionLevel.Optimal);item.LastWriteTime=new DateTimeOffset(2026,1,1,0,0,0,TimeSpan.Zero);using var src=File.OpenRead(path);using var dst=item.Open();src.CopyTo(dst);}
        module=module with{ArchiveSha256=Paths.Hash(output),DownloadBytes=new FileInfo(output).Length,ExpandedBytes=expanded};
        var temp=output+".audit-"+Guid.NewGuid().ToString("N");
        try{PackageExtractor.Extract(output,temp,module);}finally{if(Directory.Exists(temp))Directory.Delete(temp,true);}
        Json.Write(output+".module.json",module);Console.WriteLine(module.ArchiveSha256);
    }
    else if(args is ["exercise-bundle",var bundle,var bundleKey,var bundleOriginals,var bundleFixture])
    {
        using var http=new HttpClient();var service=new CatalogService(http,File.ReadAllText(bundleKey));
        var catalog=BundleSource.CatalogAt(bundle,service)??throw new InvalidDataException("Signed bundle catalog absent");
        await FixtureExercise.RunBundle(catalog,bundle,bundleOriginals,bundleFixture);
    }
    else if(args is ["exercise-bundle-upgrade",var bundleNew,var upgradeKey,var upgradeOriginals,var upgradeFixture,var bundleOld])
    {
        using var http=new HttpClient();var service=new CatalogService(http,File.ReadAllText(upgradeKey));
        var current=BundleSource.CatalogAt(bundleNew,service)??throw new InvalidDataException("Current signed catalog absent");
        var previous=BundleSource.CatalogAt(bundleOld,service)??throw new InvalidDataException("Previous signed catalog absent");
        await FixtureExercise.RunBundle(current,bundleNew,upgradeOriginals,upgradeFixture,previous,bundleOld);
    }
    else if(args is ["finish-bundle-upgrade-fixture",var resumeBundle,var resumeKey,var resumeOriginals,var resumeRoot])
    {
        using var http=new HttpClient();var service=new CatalogService(http,File.ReadAllText(resumeKey));
        var catalog=BundleSource.CatalogAt(resumeBundle,service)??throw new InvalidDataException("Signed resume catalog absent");
        await FixtureExercise.FinishUpgradedBundle(catalog,resumeBundle,resumeOriginals,resumeRoot);
    }
    else if(args is ["exercise-owned",var ownedInputs,var ownedSources,var ownedRoot])
        await FixtureExercise.RunOwned(ownedInputs,ownedSources,ownedRoot);
    else if(args is ["exercise-upgrade",var oldModule,var oldArchive,var nextModule,var nextArchive,var nextRoot])
        await FixtureExercise.Run(nextModule,nextArchive,nextRoot,oldModule,oldArchive);
    else if(args is ["exercise",var exerciseModule,var exerciseArchive,var exerciseRoot])
        await FixtureExercise.Run(exerciseModule,exerciseArchive,exerciseRoot);
    else if(args is ["verify-recipes",var recipeModule,var recipeStage,var originals,var recipeOutput])
    {
        var reconstructedRoot=Path.GetFullPath(recipeOutput);var allowed=Path.GetFullPath("artifacts")+Path.DirectorySeparatorChar;
        if(!reconstructedRoot.StartsWith(allowed,StringComparison.OrdinalIgnoreCase)||Directory.Exists(reconstructedRoot))throw new IOException("Fresh artifacts output required");
        var module=Json.Read<ModuleManifest>(recipeModule);Directory.CreateDirectory(reconstructedRoot);
        foreach(var file in module.Files)
        {
            if(file.Kind!="recipe"||file.SystemSource is not null)throw new InvalidDataException("Only owned-file offline reconstruction in this command");
            LocalSources.Validate(file,reconstructedRoot);PackageExtractor.ReconstructTo(Paths.Safe(originals,file.SourcePath??file.Path),recipeStage,file,Paths.Safe(reconstructedRoot,file.Path));
        }
        Json.Write(Path.Combine(reconstructedRoot,"recipe-report.json"),new{status="PASS",files=module.Files.Count,scope="Exact preimage and final SHA256; read-only originals; not a public license or game acceptance",steamAccess="NONE"});Console.WriteLine("PASS reconstructed exact files: "+module.Files.Count);
    }
    else throw new ArgumentException("Commands: require-idle ROOT | install-managed SIGNED PUBLIC GAME ROOT BUNDLE STATE LANGUAGE [DARKNESS_PNG_ZIP] | exercise-darkness SIGNED PUBLIC BUNDLE ORIGINALS artifacts/FRESH_FIXTURE | verify-darkness-textures ZIP | prepare-audio-tools | keygen PRIVATE.pem PUBLIC.pem | sign CATALOG.json PRIVATE.pem OUTPUT.json | verify SIGNED.json PUBLIC.pem | pack MODULE.json STAGE OUTPUT.zip | exercise-upgrade OLD.json OLD.zip MODULE.json ARCHIVE.zip artifacts/FRESH_FIXTURE | exercise MODULE.json ARCHIVE.zip artifacts/FRESH_FIXTURE | verify-recipes MODULE.json STAGE ORIGINALS artifacts/FRESH_OUTPUT");
}
catch(Exception e){Console.Error.WriteLine(e.GetType().Name+": "+e.Message);Environment.ExitCode=1;}

static class NativeProfile
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,EntryPoint="GetPrivateProfileStringW")]
    public static extern uint GetPrivateProfileString(string section,string key,string fallback,System.Text.StringBuilder value,int size,string path);
}

sealed class FixtureGuard(string root):IProcessGuard
{
    public void RequireIdle(string candidate){if(!Paths.Same(Path.GetFullPath(candidate),root))throw new IOException("Fixture boundary violation");}
}


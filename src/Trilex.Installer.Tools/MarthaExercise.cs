using Trilex.Installer.Core;
using System.IO.Compression;

// Never execute the stub or load a package DLL. All writes stay in a new fixture.
internal static class MarthaExercise
{
    internal static async Task Run(string catalogPath,string keyPath,string bundle,string destination)
    {
        var fixture=Path.GetFullPath(destination);
        if(Directory.Exists(fixture)||File.Exists(fixture))throw new IOException("Choose a fresh exercise directory");
        Paths.AssertNoLinks(fixture);
        using var http=new HttpClient();
        var catalog=new CatalogService(http,File.ReadAllText(keyPath)).Verify(File.ReadAllBytes(catalogPath));
        var game=catalog.Games.Single(g=>g.Id==MarthaRuntime.GameId);
        var module=game.Modules.Single();
        var archive=BundleSource.ArchiveAt(bundle,module,game.Id)??throw new IOException("Martha archive missing");
        var archives=new Dictionary<string,string>{{module.Id,archive}};
        var apps=Path.Combine(fixture,"steamapps");
        var root=Path.Combine(apps,"common","Martha Is Dead");
        string At(string path)=>Paths.Safe(root,path);
        var exe=At(game.Executable);
        Directory.CreateDirectory(Path.GetDirectoryName(exe)!);
        Directory.CreateDirectory(At("MID/Content"));
        File.WriteAllText(Path.Combine(apps,"appmanifest_515960.acf"),
            "\"AppState\" { \"appid\" \"515960\" \"installdir\" \"Martha Is Dead\" }");
        var bytes=new byte[512];
        using(var stream=new MemoryStream(bytes))
        using(var writer=new BinaryWriter(stream))
        {
            writer.Write((ushort)0x5a4d);stream.Position=60;writer.Write(128);
            stream.Position=128;writer.Write(0x4550);writer.Write((ushort)0x8664);
            stream.Position=152;writer.Write((ushort)0x20b);
        }
        File.WriteAllBytes(exe,bytes);
        var location=new MarthaGameAdapter().Detect([fixture],game).Single();
        if(location.Compatible||!ExecutableCompatibility.CanTry(game,location))throw new IOException("Wrong stub identity");
        var plan=PlanBuilder.Build(game,location,new("en","en","en",[]),new(root,location.ExeHash!));
        var installer=new TransactionInstaller(Path.Combine(fixture,"state"),new FixtureGuard(root));
        var proxy=At(MarthaRuntime.Proxy);
        var profile=At(MarthaRuntime.Profile);
        var loader=At(MarthaRuntime.Loader);
        var paths=module.Files.Select(f=>f.Path).ToArray();
        void Clean()
        {
            if(paths.Any(p=>File.Exists(At(p)))||installer.Receipt(root)!=null||Paths.Hash(exe)!=location.ExeHash)
                throw new IOException("Uninstall changed the baseline");
        }
        void Verify()
        {
            if(installer.Verify(root).Count!=0||!File.Exists(loader)||File.Exists(At(MarthaRuntime.Bin+"openxr_loader.dll")))
                throw new IOException("Invalid installed runtime");
            var ini=new IniDocument(File.ReadAllText(profile));
            foreach(var pair in module.Files.Single(f=>f.Kind=="ini").IniValues!)
            {
                var parts=pair.Key.Split('/');
                var native=new System.Text.StringBuilder(512);
                NativeProfile.GetPrivateProfileString(parts[0],parts[1],"?",native,native.Capacity,profile);
                if(ini.Get(pair.Key)!=pair.Value||native.ToString()!=pair.Value)
                    throw new IOException("Profile mismatch "+pair.Key);
            }
            if(ini.Get("VR/WaitDuringEnd")!="1"||ini.Get("Graphics/DLAAAreaPercent")!="25"||
               ini.Get("Graphics/DLAA")!="1"||ini.Get("Graphics/RuntimeResolution")!="1"||
               ini.Get("Graphics/VirtualDesktopCapPercent")!="80")throw new IOException("Unexpected graphics profile");
        }
        var first=await installer.InstallAsync(plan,archives,null,default);
        Verify();
        var start=GameLauncher.CreateStartInfo(game,location,first);
        if(!start.UseShellExecute||Uri.UnescapeDataString(start.FileName)!="steam://run/515960//"+MarthaRuntime.LaunchOptions+"/")
            throw new IOException("Wrong Steam URI");
        var export=ManualExporter.Export(plan,archives,Path.Combine(fixture,"manual"),installer,null,default);
        if(paths.Any(p=>Paths.Hash(At(p))!=Paths.Hash(Paths.Safe(export,"files/"+p))))
            throw new IOException("Manual and managed files differ");
        installer.Uninstall(root,default);
        Clean();

        // Simulate an older local package with different proxy bytes and an omitted setting.
        var priorZip=Path.Combine(fixture,"previous.zip");
        File.Copy(archive,priorZip);
        var proxyEntry=module.Files.Single(f=>f.Path==MarthaRuntime.Proxy).Entry;
        var marker="fixture only"u8.ToArray();
        using(var zip=ZipFile.Open(priorZip,ZipArchiveMode.Update))
        {
            zip.GetEntry(proxyEntry)!.Delete();
            using var output=zip.CreateEntry(proxyEntry).Open();
            output.Write(marker);
        }
        var priorHash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(marker));
        var prior=module with{
            Version="0.0.1-test",ArchiveSha256=Paths.Hash(priorZip),DownloadBytes=new FileInfo(priorZip).Length,
            Files=module.Files.Select(f=>f.Path==MarthaRuntime.Proxy?f with{Sha256=priorHash}:
                f.Kind=="ini"?f with{IniValues=f.IniValues!.Where(p=>p.Key!="VR/WaitDuringEnd").ToDictionary()}:f).ToList()
        };
        var previous=plan with{Modules=[prior],Version=prior.Version};
        var original="[Player]\r\nKeep=1\r\n";
        File.WriteAllText(profile,original);
        await installer.InstallAsync(previous,new(){{prior.Id,priorZip}},null,default);
        var before=paths.ToDictionary(p=>p,p=>Paths.Hash(At(p)));
        try
        {
            await installer.InstallAsync(plan,archives,null,default,i=>{if(i==paths.Length-1)throw new IOException("fixture stop");});
            throw new InvalidOperationException("Failure injection missed");
        }
        catch(IOException e)when(e.Message=="fixture stop"){}
        if(installer.Receipt(root)?.Version!=prior.Version||before.Any(p=>Paths.Hash(At(p.Key))!=p.Value))
            throw new IOException("Partial update was not rolled back");
        await installer.InstallAsync(plan,archives,null,default);
        Verify();
        File.Delete(loader);
        File.WriteAllText(profile,"");
        if(installer.Verify(root).Count<2)throw new IOException("Missing loader or blank profile went undetected");
        await installer.RepairAsync(plan,archives,null,default);
        Verify();
        installer.Uninstall(root,default);
        if(File.ReadAllText(profile)!=original||File.Exists(proxy)||File.Exists(loader))
            throw new IOException("Original profile or DLLs differ after removal");
        Json.Write(Path.Combine(fixture,"result.json"),new{
            status="PASS",catalog.Version,archive=Paths.Hash(archive),uri=start.FileName,
            files=paths.Length,gameLaunched=false,fixture="synthetic PE and simulated prior version",
            checks="Steam detection, install, export equality, rollback, update, repair, uninstall"
        });
        Console.WriteLine("PASS signed Martha VR install, Steam route, export equality, rollback, update, repair and restore");
    }
}

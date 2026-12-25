using System.Diagnostics;
using Trilex.Installer.Core;

// GAME is a folder with the real game EXE and bootstrap (hard links are enough). The game never starts: the installed
// launcher runs with -CheckOnly, which checks every file against the manifest and exits.
internal static class CrisolExercise
{
    internal static async Task Run(string catalogPath,string keyPath,string bundle,string gameFiles,string destination)
    {
        var fixture=Path.GetFullPath(destination);
        if(Directory.Exists(fixture)||File.Exists(fixture))throw new IOException("Choose a fresh exercise directory");
        Paths.AssertNoLinks(fixture);
        using var http=new HttpClient();
        var catalog=new CatalogService(http,File.ReadAllText(keyPath)).Verify(File.ReadAllBytes(catalogPath));
        var game=catalog.Games.Single(g=>g.Id==CrisolRuntime.GameId);
        var module=game.Modules.Single();
        var archives=new Dictionary<string,string>{{module.Id,BundleSource.ArchiveAt(bundle,module,game.Id)??throw new IOException("Crisol archive missing")}};
        var apps=Path.Combine(fixture,"steamapps");
        // Spaces, an apostrophe and brackets: characters that break careless PowerShell quoting.
        var root=Path.Combine(apps,"common","Crisol Theater of Idols [Player's]");
        string At(string path)=>Paths.Safe(root,path);
        Directory.CreateDirectory(Path.GetDirectoryName(At(game.Executable))!);
        Directory.CreateDirectory(At("CRToiPrototype/Content"));
        foreach(var path in new[]{game.Executable,CrisolRuntime.Bootstrap})File.Copy(Paths.Safe(gameFiles,path),At(path));
        File.WriteAllText(Path.Combine(apps,"appmanifest_1790930.acf"),
            "\"AppState\" { \"appid\" \"1790930\" \"installdir\" \"Crisol Theater of Idols [Player's]\" }");
        var location=new CrisolGameAdapter().Detect([fixture],game).Single();
        if(!location.Compatible)throw new IOException("The supported game build was refused: "+location.Detail);
        var plan=PlanBuilder.Build(game,location,new("en","en","en",[]));
        var installer=new TransactionInstaller(Path.Combine(fixture,"state"),new FixtureGuard(root));
        var paths=module.Files.Select(f=>f.Path).ToArray();
        var stock=new[]{game.Executable,CrisolRuntime.Bootstrap}.ToDictionary(p=>p,p=>Paths.Hash(At(p)));
        string Launcher(bool expected)
        {
            var start=CrisolRuntime.StartInfo(root);
            start.ArgumentList.Add("-CheckOnly");
            start.RedirectStandardOutput=start.RedirectStandardError=true;
            using var process=Process.Start(start)!;
            var error=process.StandardError.ReadToEndAsync();
            var output=process.StandardOutput.ReadToEnd()+error.Result;
            if(!process.WaitForExit(60000))throw new IOException("The launcher did not finish");
            if((process.ExitCode==0&&output.Contains("CRISOL_VR_INSTALL_PREFLIGHT_PASS_NO_GAME_LAUNCHED"))!=expected)
                throw new IOException("Unexpected launcher check: "+output);
            return output;
        }
        var receipt=await installer.InstallAsync(plan,archives,null,default);
        if(installer.Verify(root).Count!=0||!GameLauncher.CanLaunch(game,location,receipt))throw new IOException("Invalid installed runtime");
        Launcher(true);
        var export=ManualExporter.Export(plan,archives,Path.Combine(fixture,"manual"),installer,null,default);
        if(paths.Any(p=>Paths.Hash(At(p))!=Paths.Hash(Paths.Safe(export,"files/"+p))))throw new IOException("Manual and managed files differ");
        var profile=At(CrisolRuntime.Support+"InputProfile.ini");
        File.WriteAllText(profile,"[Input]\r\nLeftHanded=1\r\n");
        File.WriteAllText(At(CrisolRuntime.Proxy),"damaged");
        if(installer.Verify(root).Count!=1)throw new IOException("A damaged proxy went undetected");
        Launcher(false);
        await installer.RepairAsync(plan,archives,null,default);
        if(installer.Verify(root).Count!=0)throw new IOException("Repair is incomplete");
        Launcher(true);
        installer.Uninstall(root,default);
        if(paths.Any(p=>File.Exists(At(p)))||installer.Receipt(root)!=null||stock.Any(p=>Paths.Hash(At(p.Key))!=p.Value)||
           File.ReadAllText(profile)!="[Input]\r\nLeftHanded=1\r\n")throw new IOException("Uninstall changed the baseline or the player profile");
        Json.Write(Path.Combine(fixture,"result.json"),new{status="PASS",catalog.Version,archive=module.ArchiveSha256,files=paths.Length,gameLaunched=false,
            checks="Steam detection, install, launcher check, export equality, damaged file, repair, uninstall, player profile"});
        Console.WriteLine("PASS signed Crisol VR package: install, launcher check, export equality, repair, player profile and uninstall");
    }
}

using System.Diagnostics;
using Trilex.Installer.Core;

// GAME is a folder with the real game EXE. The game never starts: the installed launcher runs with -CheckOnly, which checks
// the files, builds and removes the folder of links that the game would run from, and asks for a headset once.
// With a previous release: its players update, also after an interrupted update.
internal static class Kf3Exercise
{
    internal static async Task Run(string catalogPath,string keyPath,string bundle,string gameFiles,string destination,string? previousCatalog=null,string? previousBundle=null)
    {
        var fixture=Path.GetFullPath(destination);
        if(Directory.Exists(fixture)||File.Exists(fixture))throw new IOException("Choose a fresh exercise directory");
        Paths.AssertNoLinks(fixture);
        using var http=new HttpClient();
        var catalogs=new CatalogService(http,File.ReadAllText(keyPath));
        var catalog=catalogs.Verify(File.ReadAllBytes(catalogPath));
        var game=catalog.Games.Single(g=>g.Id==Kf3Runtime.GameId);
        var module=game.Modules.Single();
        var archives=new Dictionary<string,string>{{module.Id,BundleSource.ArchiveAt(bundle,module,game.Id)??throw new IOException("Killing Floor 3 archive missing")}};
        var apps=Path.Combine(fixture,"steamapps");
        // Spaces, an apostrophe and brackets: characters that break careless PowerShell quoting.
        var root=Path.Combine(apps,"common","Nightfall [Player's]");
        string At(string path)=>Paths.Safe(root,path);
        var stock=new Dictionary<string,string>();
        foreach(var path in new[]{game.Executable,"Engine/Binaries/engine.bin","Nightfall/Content/Paks/game.pak",
                    "Nightfall/Binaries/Win64/tbb.dll","Nightfall/Binaries/Win64/D3D12/D3D12Core.dll"})
        {
            Directory.CreateDirectory(Path.GetDirectoryName(At(path))!);
            if(path==game.Executable)File.Copy(Paths.Safe(gameFiles,path),At(path));else File.WriteAllText(At(path),"fixture "+path);
            stock[path]=Paths.Hash(At(path));
        }
        File.WriteAllText(Path.Combine(apps,"appmanifest_1430190.acf"),
            "\"AppState\" { \"appid\" \"1430190\" \"installdir\" \"Nightfall [Player's]\" }");
        var location=new Kf3GameAdapter().Detect([fixture],game).Single();
        if(!location.Compatible)throw new IOException("The supported game build was refused: "+location.Detail);
        var plan=PlanBuilder.Build(game,location,new("en","en","en",[]));
        var installer=new TransactionInstaller(Path.Combine(fixture,"state"),new FixtureGuard(root));
        var paths=module.Files.Select(f=>f.Path).ToArray();
        void Unchanged()
        {
            if(stock.Any(p=>Paths.Hash(At(p.Key))!=p.Value))throw new IOException("A file of the game has changed");
        }
        void Launcher(bool expected)
        {
            var start=Kf3Runtime.StartInfo(root);
            foreach(var argument in new[]{"-CheckOnly","-NoPause"})start.ArgumentList.Add(argument);
            start.CreateNoWindow=start.RedirectStandardOutput=start.RedirectStandardError=true;
            using var process=Process.Start(start)!;
            var error=process.StandardError.ReadToEndAsync();
            var output=process.StandardOutput.ReadToEnd()+error.Result;
            if(!process.WaitForExit(90000))throw new IOException("The launcher did not finish");
            if(output.Contains("KF3VR_FILES_OK")!=expected)throw new IOException("Unexpected launcher check: "+output);
            if(Directory.Exists(Path.Combine(root,"KF3VR","session")))throw new IOException("The launcher left its session folder");
            Unchanged();
        }
        string? previousVersion=null;
        if(previousCatalog!=null)
        {
            var oldGame=catalogs.Verify(File.ReadAllBytes(previousCatalog)).Games.Single(g=>g.Id==game.Id);
            var oldModule=oldGame.Modules.Single();
            var oldPlan=PlanBuilder.Build(oldGame,location,new("en","en","en",[]));
            previousVersion=oldPlan.Version;
            if(previousVersion==plan.Version)throw new IOException("Use two different versions");
            var oldArchive=BundleSource.ArchiveAt(previousBundle!,oldModule,game.Id)??throw new IOException("Previous Killing Floor 3 archive missing");
            await installer.InstallAsync(oldPlan,new(){{oldModule.Id,oldArchive}},null,default);
            Launcher(true);
            try
            {
                await installer.InstallAsync(plan,archives,null,default,i=>{if(i==1)throw new IOException("fixture stop");});
                throw new IOException("Missed interruption");
            }
            catch(IOException e) when(e.Message=="fixture stop"){}
            if(installer.Receipt(root)?.Version!=previousVersion||installer.Verify(root).Count!=0||
               oldModule.Files.Any(f=>!Paths.Same(Paths.Hash(At(f.Path)),f.Sha256!)))throw new IOException("Rollback differs from the previous version");
            Launcher(true);
        }
        var receipt=await installer.InstallAsync(plan,archives,null,default);
        if(receipt.Version!=plan.Version||module.Files.Any(f=>!Paths.Same(Paths.Hash(At(f.Path)),f.Sha256!)))throw new IOException("Installed files differ from the package");
        if(installer.Verify(root).Count!=0||!GameLauncher.CanLaunch(game,location,receipt))throw new IOException("Invalid installed runtime");
        Launcher(true);
        var export=ManualExporter.Export(plan,archives,Path.Combine(fixture,"manual"),installer,null,default);
        if(paths.Any(p=>Paths.Hash(At(p))!=Paths.Hash(Paths.Safe(export,"files/"+p))))throw new IOException("Manual and managed files differ");
        File.Delete(At("KF3VR/kf3vr.dll"));
        if(installer.Verify(root).Count!=1)throw new IOException("A missing mod file went undetected");
        Launcher(false);
        await installer.RepairAsync(plan,archives,null,default);
        if(installer.Verify(root).Count!=0)throw new IOException("Repair is incomplete");
        Launcher(true);
        installer.Uninstall(root,default);
        if(paths.Any(p=>File.Exists(At(p)))||installer.Receipt(root)!=null)throw new IOException("Uninstall left files of the mod");
        Unchanged();
        Json.Write(Path.Combine(fixture,"result.json"),new{status="PASS",catalog.Version,previousVersion,archive=module.ArchiveSha256,files=paths.Length,gameLaunched=false,
            checks="Steam detection, install, launcher check with its folder of links, export equality, missing file, repair, uninstall, game files"});
        if(previousVersion!=null)Console.WriteLine($"PASS {previousVersion} to {plan.Version}, also after an interrupted update");
        Console.WriteLine("PASS signed Killing Floor 3 VR package: install, launcher check, export equality, repair and uninstall, game files unchanged");
    }
}

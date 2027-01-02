using System.Windows;

namespace Trilex.Installer.Desktop;
public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if(e.Args is ["--psvr2-client-smoke",var clientOutput])
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var destination=Path.GetFullPath(clientOutput);
                if(Directory.Exists(destination)||File.Exists(destination))throw new IOException("Client fixture must be a fresh directory");
                var payload=Psvr2ClientSetup.Payload();
                Trilex.Installer.Core.Psvr2ClientRuntime.Install(destination,payload,()=>{});
                Trilex.Installer.Core.Psvr2ClientRuntime.Install(destination,payload,()=>{});
                Psvr2ClientSetup.Export(destination);
                File.WriteAllText(Path.Combine(destination,"PASS.txt"),"PASS embedded resource hashes, fresh per-user client install/reinstall and manual kit; no hardware initialized");
                Shutdown(0);
            }
            catch(Exception ex){File.WriteAllText(Path.GetFullPath(clientOutput)+".failure.txt",ex.ToString());Shutdown(1);}return;
        }
        if(e.Args is ["--guided-export-smoke",var source,var outputFolder])
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                var kit=Trilex.Installer.Core.Json.Read<ManualKit>(Path.Combine(AppContext.BaseDirectory,"manual-kit.json"));
                using var vm=new InstallerViewModel(portable:true);
                vm.SelectGame(kit.GameId);vm.ManualExport=true;vm.GameRoot=source;vm.SelectPackage(kit.Full);
                vm.ExportParent=outputFolder;
                await vm.ManualInstall(default);await vm.Execute(default);
                Shutdown(0);
            }
            catch(Exception ex){File.WriteAllText(outputFolder+".failure.txt",ex.ToString());Shutdown(1);}
            return;
        }
        if(e.Args is ["--guided-smoke" or "--martha-smoke" or "--crisol-smoke" or "--kf3-smoke",var guidedOutput])
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try{await GuidedSmoke.Run(guidedOutput,e.Args[0]=="--martha-smoke",e.Args[0]=="--crisol-smoke",e.Args[0]=="--kf3-smoke");Shutdown(0);}
            catch(Exception ex){File.WriteAllText(guidedOutput+".failure.txt",ex.ToString());Shutdown(1);}
            return;
        }
        // The button for updates against a pretended release page: --updates-smoke <new folder> <older signed catalog> <newer signed catalog>.
        if(e.Args is ["--updates-smoke",var updatesOutput,var olderCatalog,var newerCatalog])
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try{await UpdatesSmoke.Run(updatesOutput,olderCatalog,newerCatalog);Shutdown(0);}
            catch(Exception ex){File.WriteAllText(updatesOutput+".failure.txt",ex.ToString());Shutdown(1);}
            return;
        }
        if(e.Args is ["--ski-smoke",var skiOutput])
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try{SkiWindow.Smoke(skiOutput);Shutdown(0);}
            catch(Exception ex){File.WriteAllText(skiOutput+".failure.txt",ex.ToString());Shutdown(1);}
            return;
        }
        if(e.Args is ["--render-smoke",var output])
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try{UiSmoke.Run(output);Shutdown(0);}catch(Exception ex){Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"failure.txt"),ex.ToString());Shutdown(1);}return;
        }
        if(e.Args is ["--check-idle",var gameRoot,var receipt])
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try{new WindowsProcessGuard().RequireIdle(gameRoot);File.WriteAllText(receipt,"PASS: actual Windows Singularity-process guard permits idle installation; no game writes");Shutdown(0);}
            catch(Exception ex){File.WriteAllText(receipt,ex.ToString());Shutdown(1);}return;
        }
        // Headless check and replacement of this EXE, without restart: --self-update-smoke <result file>.
        if(e.Args is ["--self-update-smoke",var updateResult])
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try
            {
                using var vm=new InstallerViewModel();
                await vm.CheckForUpdates(default);
                var before=vm.InstallerVersionText+" | "+vm.UpdateStatus;
                await vm.SelfUpdate(Environment.ProcessPath!,default);
                File.WriteAllText(updateResult,before+" | applied="+vm.UpdateApplied);
                Shutdown(0);
            }
            catch(Exception ex){File.WriteAllText(updateResult,ex.ToString());Shutdown(1);}
            return;
        }
        if(Environment.ProcessPath is { } self)Trilex.Installer.Core.InstallerUpdate.Cleanup(self);
        DispatcherUnhandledException+=(s,a)=>{MessageBox.Show(a.Exception.Message,"Trilex Mod Installer",MessageBoxButton.OK,MessageBoxImage.Error);a.Handled=true;};
        var marker=Path.Combine(AppContext.BaseDirectory,"manual-kit.json");
        try { new GuidedWindow(File.Exists(marker)?Trilex.Installer.Core.Json.Read<ManualKit>(marker):null).Show(); }
        catch(Exception ex){MessageBox.Show(ex.Message,"Trilex Mod Installer",MessageBoxButton.OK,MessageBoxImage.Error);Shutdown(1);}
    }
}

// Personal support tool. No elevation, downloads, game launch, DLL or installer receipt changes.
using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Security.Cryptography;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class Profile
{
    internal const string Name = "Borderlands3VR.ini";
    internal const string BackupPrefix = Name + ".native90-";
    internal static readonly Dictionary<string,string> Settings = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase) {
        {"XrFrameGen","0"}, {"XrHalfRate","0"}, {"XrFrameGenBackend","2"},
        {"XrHsfgAdaptiveMult","0"}, {"XrOptProfile","3"}, {"ShoulderGrenadeModel","0"},
        {"XrUpscale","0"}, {"XrDlssMode","1"}, {"XrFoveatedDLAA","1"}, {"XrFoveatedDLAAArea","20"},
        {"FoveatedRendering","2"}, {"FoveatedRadius","20"}
    };
    internal static void Require(bool ok, string error) { if (!ok) throw new InvalidDataException(error); }
    internal static string Hash(byte[] bytes)
    {
        using (var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
    }
    internal static bool Installed(string path)
    {
        if(String.IsNullOrWhiteSpace(path)) return false;
        var dir=Path.GetDirectoryName(path);
        return String.Equals(Path.GetFileName(path),Name,StringComparison.OrdinalIgnoreCase) &&
            File.Exists(path) && File.Exists(Path.Combine(dir,"Borderlands3.exe")) &&
            File.Exists(Path.Combine(dir,"xinput1_3.dll")) && File.Exists(Path.Combine(dir,"BL3VR","openxr_loader.dll"));
    }
    static void CheckIdle()
    {
        var running=Process.GetProcessesByName("Borderlands3");
        foreach (var p in running) p.Dispose();
        Require(running.Length==0,"Close Borderlands 3 before changing or restoring your profile.");
    }
    internal static byte[] Read(string path)
    {
        var f=new FileInfo(path);
        Require(f.Exists && (f.Attributes & FileAttributes.ReparsePoint)==0 && f.Length>0 && f.Length<=524288,
            "Select a valid local BL3VR profile. Empty files and links cannot be patched.");
        return File.ReadAllBytes(path);
    }
    // Preserve the full OpenXR section, byte order, BOM, newlines, comments and user settings.
    // Latin-1 is a lossless byte mapping here. Only ASCII numeric values are changed.
    internal static byte[] Patch(byte[] bytes)
    {
        bool wide=bytes.Length>=2 && bytes[0]==255 && bytes[1]==254;
        int skip=wide?2:bytes.Length>=3 && bytes[0]==239 && bytes[1]==187 && bytes[2]==191?3:0;
        Encoding enc=wide?(Encoding)new UnicodeEncoding(false,false,true):Encoding.GetEncoding(28591);
        string text=enc.GetString(bytes,skip,bytes.Length-skip);
        Require(!text.Contains("\0") && !Regex.IsMatch(text,@"<USER>|<REDACTED>",RegexOptions.IgnoreCase),
            "Use the original INI from your game folder. A damaged or redacted profile cannot be installed.");
        var keys=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var sections=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var lines=Regex.Split(text,@"(\r\n|\n|\r)");
        string section="";
        for (int i=0;i<lines.Length;i+=2)
        {
            string line=lines[i].Trim();
            if (line.Length==0 || line[0]==';' || line[0]=='#') continue;
            if (line.StartsWith("[") && line.EndsWith("]"))
            {
                section=line.ToLowerInvariant();
                Require(sections.Add(section),"Duplicate INI section. No changes were made.");
                continue;
            }
            if (section!="[experimental]" && section!="[openxr]") continue;
            int eq=lines[i].IndexOf('=');
            if(eq<1) continue;
            string key=lines[i].Substring(0,eq).Trim();
            Require(keys.Add(section+key),"Duplicate INI key. No changes were made.");
            string value;
            if (section!="[experimental]" || !Settings.TryGetValue(key,out value)) continue;
            var m=Regex.Match(lines[i].Substring(eq+1),@"^([ \t]*)[0-9]+([ \t]*(?:[;#].*)?)$");
            Require(m.Success,"Invalid setting "+key+". No changes were made.");
            lines[i]=lines[i].Substring(0,eq+1)+m.Groups[1].Value+value+m.Groups[2].Value;
        }
        Require(keys.Contains("[openxr]Loader") && keys.Contains("[experimental]ObservePresent"),
            "This is not a complete BL3VR installation profile.");
        foreach (string key in Settings.Keys)
            Require(keys.Contains("[experimental]"+key),"Missing "+key+". Update BL3VR and try again.");
        return bytes.Take(skip).Concat(enc.GetBytes(String.Concat(lines))).ToArray();
    }
    internal static string Commit(string path,byte[] original,byte[] next)
    {
        CheckIdle();
        Require(Installed(path),"Select Borderlands3VR.ini next to Borderlands3.exe in OakGame\\Binaries\\Win64.");
        string dir=Path.GetDirectoryName(path);
        string nonce=Guid.NewGuid().ToString("N");
        string staged=Path.Combine(dir,".bl3vr-"+nonce+".tmp");
        string backup=Path.Combine(dir,BackupPrefix+nonce.Substring(0,12)+"-"+Hash(original)+".bak");
        string replaced=staged+".previous";
        Require(Read(path).SequenceEqual(original),"Your INI changed. Please start again.");
        if(original.SequenceEqual(next)) return null;
        try
        {
            using(var f=new FileStream(backup,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            { f.Write(original,0,original.Length); f.Flush(true); }
            Require(Hash(Read(backup))==Hash(original),"Backup verification failed. Your game profile is unchanged.");
            using(var f=new FileStream(staged,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            { f.Write(next,0,next.Length); f.Flush(true); }
            Require(Read(staged).SequenceEqual(next),"Could not verify the new file.");
            CheckIdle();
            Require(Read(path).SequenceEqual(original),"Your INI changed during the operation. Please start again.");
            File.Replace(staged,path,replaced);
            try
            {
                Require(Read(replaced).SequenceEqual(original) && Read(path).SequenceEqual(next),
                    "The file changed during the operation.");
            }
            catch
            {
                if(File.Exists(replaced) && File.ReadAllBytes(path).SequenceEqual(next))
                    File.Replace(replaced,path,null);
                throw;
            }
            File.Delete(replaced);
            return backup;
        }
        finally { if(File.Exists(staged)) File.Delete(staged); }
    }
    internal static string Apply(string path)
    {
        Require(Installed(path),"Select your installed "+Name+" next to Borderlands3.exe.");
        Require(File.Exists(Path.Combine(Path.GetDirectoryName(path),"BL3VR","nvngx_dlss.dll")),
            "DLAA requires the BL3VR package with DLSS. This installation is missing nvngx_dlss.dll.");
        var bytes=Read(path);
        return Commit(path,bytes,Patch(bytes));
    }
    internal static string Restore(string path,string backup)
    {
        Require(String.Equals(Path.GetDirectoryName(Path.GetFullPath(path)),Path.GetDirectoryName(Path.GetFullPath(backup)),
            StringComparison.OrdinalIgnoreCase),"Choose a backup from the same game folder.");
        var bytes=Read(backup);
        Require(Regex.IsMatch(Path.GetFileName(backup),"^"+Regex.Escape(BackupPrefix)+"(?:[0-9a-f]{12}|[0-9a-f]{32})-"+Hash(bytes)+@"\.bak$",RegexOptions.IgnoreCase),
            "The backup name or SHA-256 does not match. Your current INI is unchanged.");
        return Commit(path,Read(path),bytes);
    }
}
internal sealed class Setup : Form
{
    readonly TextBox path=new TextBox();
    readonly Button apply=new Button(),restore=new Button();
    static IEnumerable<string> Detect()
    {
        var roots=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var steam=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
        if(!String.IsNullOrEmpty(steam))
        {
            roots.Add(steam);
            var file=Path.Combine(steam,@"steamapps\libraryfolders.vdf");
            if(File.Exists(file))
                foreach(Match m in Regex.Matches(File.ReadAllText(file),"\"path\"\\s*\"([^\"]+)\"",RegexOptions.IgnoreCase))
                    roots.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
        }
        foreach(var drive in DriveInfo.GetDrives())
            if(drive.DriveType==DriveType.Fixed)roots.Add(Path.Combine(drive.Name,"SteamLibrary"));
        return roots.Select(x=>Path.GetFullPath(Path.Combine(x,@"steamapps\common\Borderlands 3\OakGame\Binaries\Win64",Profile.Name)))
                    .Where(Profile.Installed).Distinct(StringComparer.OrdinalIgnoreCase);
    }
    void Note(string message,bool error)
    {
        MessageBox.Show(this,message,Text,MessageBoxButtons.OK,error?MessageBoxIcon.Warning:MessageBoxIcon.Information);
    }
    void Browse()
    {
        using(var dialog=new OpenFileDialog{Title="Select the installed "+Profile.Name,Filter="BL3VR profile|Borderlands3VR.ini"})
            if(dialog.ShowDialog(this)==DialogResult.OK)path.Text=dialog.FileName;
    }
    void Run(bool undo)
    {
        try {
            var target=path.Text;
            if(!Profile.Installed(target)){Note("Browse to your installed "+Profile.Name+" first.",true);return;}
            string backup;
            if(undo)
            {
                using(var dialog=new OpenFileDialog{Title="Select the original backup to restore",InitialDirectory=Path.GetDirectoryName(target),
                    Filter="BL3VR profile backups|"+Profile.BackupPrefix+"*.bak"})
                {
                    if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                    backup=Profile.Restore(target,dialog.FileName);
                }
            }
            else backup=Profile.Apply(target);
            Note(backup==null?"The selected settings already match. No files changed.":
              (undo?"Backup restored.":"Test profile applied. Restart Borderlands 3.")+
              "\n\nA verified backup of the previous INI is in the same folder.\n\n"+Path.GetFileName(backup),false);
        } catch(Exception e){Note(e.Message,true);}
    }
    Label Line(string text,int top,int height)
    {
        var l=new Label{Text=text,Left=24,Top=top,Width=564,Height=height};
        Controls.Add(l);return l;
    }
    public Setup()
    {
        Text="Borderlands 3 VR  |  PSVR2 test profile";
        Font=new Font("Segoe UI",10f);
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(612,383);BackColor=Color.White;StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
        Line("RTX 4080   /   Native frames",19,40).Font=new Font("Segoe UI",16f,FontStyle.Bold);
        Line("Frame generation and half rate off. HSFG saved for later.\r\nDLAA with 20% coverage and eye-tracked foveation at 20% radius.\r\n3D grenade search off. The throwing controls stay unchanged.",69,86);
        Line("Close the game. Check the path to your installed profile.",163,28);
        path.SetBounds(24,194,449,32);path.ReadOnly=true;Controls.Add(path);
        var browse=new Button{Text="Browse..."};browse.SetBounds(482,191,106,32);
        browse.Click+=delegate{Browse();};Controls.Add(browse);
        Line("Only the INI changes. Your eye resolution, controls and local paths stay as configured. A backup is saved next to the file.",242,58).ForeColor=Color.FromArgb(65,80,92);
        restore.Text="Restore backup...";restore.SetBounds(24,315,177,44);
        apply.Text="Apply test profile";apply.SetBounds(373,315,215,44);
        apply.BackColor=Color.FromArgb(0,98,105);apply.ForeColor=Color.White;apply.FlatStyle=FlatStyle.Flat;
        Controls.Add(restore);Controls.Add(apply);apply.Click+=delegate{Run(false);};restore.Click+=delegate{Run(true);};
        path.TextChanged+=delegate{apply.Enabled=restore.Enabled=Profile.Installed(path.Text);};
        apply.Enabled=restore.Enabled=false;
        try { var candidates=Detect().ToArray();if(candidates.Length==1)path.Text=candidates[0]; } catch(IOException){} catch(UnauthorizedAccessException){} catch(ArgumentException){}
    }
    [STAThread] static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Setup());
    }
}

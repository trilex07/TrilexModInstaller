// Compile as a separate test driver. Tests the actual shipped executable against a synthetic game folder.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Drawing;
using System.Text;
using System.Collections.Generic;
internal static class Smoke
{
    static Type profile;
    static string Invoke(string name,params object[] args)
    {
        try { return (string)profile.GetMethod(name,BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,args); }
        catch(TargetInvocationException ex){throw ex.InnerException;}
    }
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Reject(Action action)
    {
        try{action();}catch(InvalidDataException){return;}
        throw new Exception("Invalid data accepted");
    }
    [STAThread] static void Main(string[] args)
    {
        var exe=Assembly.LoadFile(Path.GetFullPath(args[0]));
        profile=exe.GetType("Profile",true);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var dir=Path.GetFullPath(args[1]);
        if(Directory.Exists(dir)) throw new Exception("Need a fresh test directory.");
        Directory.CreateDirectory(Path.Combine(dir,"BL3VR"));
        foreach(var file in new[]{"Borderlands3.exe","xinput1_3.dll",@"BL3VR\openxr_loader.dll"})
            File.WriteAllText(Path.Combine(dir,file),"BL3VR validation fixture");
        var path=Path.Combine(dir,"Borderlands3VR.ini");
        var original=File.ReadAllBytes(args[2]);
        var expected=File.ReadAllBytes(args[3]);
        File.WriteAllBytes(path,original);
        Reject(()=>Invoke("Apply",path));
        File.WriteAllText(Path.Combine(dir,@"BL3VR\nvngx_dlss.dll"),"BL3VR validation fixture");
        var backup=Invoke("Apply",path);
        Check(File.ReadAllBytes(path).SequenceEqual(expected),"file differences after install");
        Check(File.ReadAllBytes(backup).SequenceEqual(original),"backup did not match");
        Check(Invoke("Apply",path)==null,"not idempotent");
        var undo=Invoke("Restore",path,backup);
        Check(File.ReadAllBytes(undo).SequenceEqual(expected),"undo backup");
        Check(File.ReadAllBytes(path).SequenceEqual(original),"restore failed");
        File.AppendAllText(backup,"corrupt");
        Reject(()=>Invoke("Restore",path,backup));
        Check(File.ReadAllBytes(path).SequenceEqual(original),"tamper handling");
        var text=File.ReadAllText(path);
        foreach(var invalid in new[]{text+"\0",text+"\n[Experimental]\nXrFrameGen=1",
            text.Replace("XrFrameGen=","xrframegen=1\nXrFrameGen="),text.Replace("XrFrameGen=","Other="),
            text.Replace("XrFrameGen=","XrFrameGen=BAD"),text+"<USER>",""})
        {
            File.WriteAllText(path,invalid);
            Reject(()=>Invoke("Apply",path));
            Check(File.ReadAllText(path)==invalid,"source modified on error");
        }
        File.WriteAllBytes(path,original);
        Invoke("Apply",path);
        using(var setup=(Form)Activator.CreateInstance(exe.GetType("Setup",true)))
        {
            setup.Opacity=0;setup.ShowInTaskbar=false;setup.Show();Application.DoEvents();
            var tb=setup.Controls.OfType<TextBox>().Single();
            tb.Text=path;
            Check(setup.Controls.OfType<Button>().All(b=>b.Enabled),"buttons unavailable");
            tb.Text="";
            using(var bmp=new Bitmap(setup.Width,setup.Height))
            {
                setup.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
                bmp.Save(Path.Combine(dir,"ui.png"),System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        Console.WriteLine("PASS apply, unchanged second apply, backup, undo, tamper, missing DLSS, invalid files, UI controls");
    }
}

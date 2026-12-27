namespace Trilex.Installer.Core;

// Optional, version-pinned pair next to the game proxy. No generic DLL or folder permission.
internal static class VestRuntime
{
    static readonly Dictionary<string,string> Roots = new()
    {
        ["killingfloor3"]="KF3VR/", ["singularity"]="Binaries/", ["darkness2"]="", ["presequel"]="Binaries/Win32/",
        ["borderlands3"]="OakGame/Binaries/Win64/", ["wonderlands"]="OakGame/Binaries/Win64/",
        ["rapture"]="Bin64/", ["trepang2"]="CPPFPS/Binaries/Win64/",
        ["crisol"]="CRToiPrototype/Binaries/Win64/", ["martha"]="MID/Binaries/Win64/"
    };
    const string Library="TrilexVest/bhaptics_library.dll";
    const string Notices="TrilexVest/THIRD_PARTY_NOTICES.txt";
    public static bool Target(string path) => Roots.Values.Any(root =>
        Paths.Same(path.Replace('\\','/'),root+Library) || Paths.Same(path.Replace('\\','/'),root+Notices));

    public static void Validate(string id, ModuleManifest module)
    {
        var pair=module.Files.Where(f=>Target(f.Path)).ToList();
        if(pair.Count==0)return;
        if(!Roots.TryGetValue(id,out var root) || module.Id!="vr-core" || pair.Count!=2 ||
           pair.Any(f=>f.Kind!="copy" || f.Ownership!="licensed" || f.BeforeSha256!=null))
            throw new InvalidDataException("Invalid TactSuit dependency");
        var hash=id is "darkness2" or "singularity" or "presequel" ? "AC556983BF429F7D23B9416111D73070BCCE9806FB3730A5AF1CC2E9A6F49B41" : "399992988DC899173E921BE23409BED6DC8E7E0CBE78F505452F311FEAD06B26";
        if(!pair.Any(f=>f.Path==root+Library && Paths.Same(f.Sha256,hash)) ||
           !pair.Any(f=>f.Path==root+Notices && Paths.Same(f.Sha256,"709A83E9D0CD696EB9030D164EB0BFB0E75E34DB7C3B569DFC8C75AEF578B0D2")))
            throw new InvalidDataException("Unexpected TactSuit runtime or notices");
    }
}

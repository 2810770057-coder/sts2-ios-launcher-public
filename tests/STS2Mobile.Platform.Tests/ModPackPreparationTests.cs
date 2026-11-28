using System.Security.Cryptography;
using System.Text;

namespace STS2Mobile.Platform.Tests;

public sealed class ModPackPreparationTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("sts2-pack-preparation-").FullName;
    private string Input => Path.Combine(_folder, "input.pck");
    private string Output => Path.Combine(_folder, "output.pck");
    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void UnknownResourcePackIsCopiedWithoutChangingEitherContent()
    {
        byte[] pack = TestPack.Build(("images/card.png", [1, 2, 3]));
        File.WriteAllBytes(Input, pack);
        var prepared = ModPackPreparation.Prepare(Input, Output);
        Assert.Empty(prepared.Omitted);
        Assert.Empty(prepared.Scripts);
        Assert.Equal(pack, File.ReadAllBytes(Input));
        Assert.Equal(pack, File.ReadAllBytes(Output));
        Assert.Equal(2, Directory.GetFiles(_folder).Length);
    }

    [Fact]
    public void GodotCSharpExportKeepsItsResourcesAndScenesWithoutItsLeftovers()
    {
        (string Path, byte[] Data)[] resources =
        [
            (".godot/exported/1/export-0f-window.scn", Text("RSRC\0Script\0res://Mod/Window.cs\0PackedScene")),
            ("Mod/scenes/window.tscn.remap", Text("[remap]\npath=\"res://.godot/exported/1/export-0f-window.scn\"\n")),
            (".godot/imported/icon.png-0f.ctex", Text("GST2")),
            ("Mod/icon.png.import", Text("[remap]\npath=\"res://.godot/imported/icon.png-0f.ctex\"\n")),
            ("Mod/localization/eng/ui.json", Text("{}")),
        ];
        (string Path, byte[] Data)[] leftovers =
        [
            ("project.binary", Text("ECFG")),
            (".godot/global_script_class_cache.cfg", Text("list=[]\n")),
            (".godot/uid_cache.bin", [1, 0, 0, 0]),
            ("Mod/Window.cs", Text("\n")),
            ("res://Mod/Entry.cs", []),
            ("Mod/Source.cs", Text("using Godot;")),
        ];
        byte[] pack = TestPack.Build([.. resources[..2], .. leftovers, .. resources[2..]]);
        File.WriteAllBytes(Input, pack);
        using (var original = new MemoryStream(pack)) Assert.Throws<InvalidDataException>(() => ModImport.CheckPack(original));

        var result = ModPackPreparation.Prepare(Input, Output);

        Assert.Equal(["project.binary", ".godot/global_script_class_cache.cfg", ".godot/uid_cache.bin", "Mod/Window.cs", "Mod/Entry.cs", "Mod/Source.cs"], result.Omitted);
        Assert.Empty(result.Scripts);
        byte[] prepared = File.ReadAllBytes(Output);
        Assert.Equal(resources.Select(file => file.Path), TestPack.Paths(prepared));
        foreach (var (path, data) in resources) Assert.Equal(data, TestPack.Read(prepared, path));
        using (var output = new MemoryStream(prepared)) ModImport.CheckPack(output);
        Assert.Equal(pack, File.ReadAllBytes(Input));
    }

    [Fact]
    public void PackWithAScriptIsPreparedAndNamesIt()
    {
        File.WriteAllBytes(Input, TestPack.Build(("project.binary", Text("ECFG")), ("Mod/hack.gd", Text("extends Node")), ("Mod/icon.png", [1])));
        var prepared = ModPackPreparation.Prepare(Input, Output);
        Assert.Equal(["project.binary"], prepared.Omitted);
        Assert.Equal(["Mod/hack.gd"], prepared.Scripts);
        Assert.Equal(["Mod/hack.gd", "Mod/icon.png"], TestPack.Paths(File.ReadAllBytes(Output)));
    }

    [Theory]
    [InlineData("lib.dll", "MZ")]
    [InlineData("override.cfg", "[application]")]
    [InlineData("project.godot", "[application]")]
    [InlineData(".godot/extension_list.cfg", "res://native.gdextension")]
    [InlineData("Mod/uid_cache.bin", "1")]
    [InlineData("Launcher.tscn", "[gd_scene]")]
    public void LibrariesAndFilesTheAppStartsWithAreStillRefused(string path, string data)
    {
        byte[] pack = TestPack.Build(("project.binary", Text("ECFG")), ("Mod/Window.cs", Text("\n")), (path, Text(data)));
        File.WriteAllBytes(Input, pack);
        File.WriteAllText(Output, "previous valid output");
        Assert.Throws<InvalidDataException>(() => ModPackPreparation.Prepare(Input, Output));
        Assert.Equal(pack, File.ReadAllBytes(Input));
        Assert.Equal("previous valid output", File.ReadAllText(Output));
        Assert.Equal(2, Directory.GetFiles(_folder).Length);
    }

    [Fact]
    public void CorruptInputLeavesNoPartialOutput()
    {
        File.WriteAllBytes(Input, [1, 2, 3]);
        Assert.Throws<InvalidDataException>(() => ModPackPreparation.Prepare(Input, Output));
        Assert.Equal([Input], Directory.GetFiles(_folder));
    }

    [Fact]
    public void InputCannotBeItsOwnOutput()
    {
        byte[] pack = TestPack.Build(("images/card.png", [1, 2, 3]));
        File.WriteAllBytes(Input, pack);
        Assert.Throws<ArgumentException>(() => ModPackPreparation.Prepare(Input, Input));
        Assert.Equal(pack, File.ReadAllBytes(Input));
    }

    [LocalModPacksFact]
    public void RealModExportsLoseOnlyTheirExportLeftovers()
    {
        foreach (var (name, sha256, leftovers, kept) in new[]
        {
            ("QuickRestart", "3b7721262cacb78ae9fb9bd52c1772c2af2c9929811075fcc473d8d836dfcec3", 7, 18),
            ("BaseLib", "95e653b9aea9a3dcbc45971b8933c854e314b897488643db71df1e14a76b808d", 275, 65),
            ("DamageTracker", "d0959acc1c9808ce576e73f582d1a606a8621eaf039156bd0cbcec56f3459d0b", 7, 7),
        })
        {
            string input = Path.Combine(LocalModPacksFactAttribute.Folder!, name + ".pck");
            Assert.Equal(sha256, Hash(input));
            var prepared = ModPackPreparation.Prepare(input, Output);
            Assert.Equal(leftovers, prepared.Omitted.Count);
            Assert.Contains("project.binary", prepared.Omitted);
            Assert.Empty(prepared.Scripts);
            Assert.Equal(kept, TestPack.Paths(File.ReadAllBytes(Output)).Count);
            Assert.Equal(sha256, Hash(input));
        }
    }

    [Theory]
    [InlineData("PROJECT.BINARY")]
    [InlineData(".GODOT/GLOBAL_SCRIPT_CLASS_CACHE.CFG")]
    [InlineData("ADDONS/resource.png")]
    [InlineData("res://Launcher.tscn")]
    [InlineData("images\\..\\project.binary")]
    [InlineData("images/a:card.png")]
    [InlineData("images/card.png\0hidden")]
    [InlineData("./project.binary")]
    [InlineData("images//card.png")]
    [InlineData("RES://images/card.png")]
    public void AmbiguousOrProtectedPackPathsAreRefused(string path)
    {
        using var pack = new MemoryStream(TestPack.Build((path, [1, 2, 3])));
        Assert.Throws<InvalidDataException>(() => ModImport.CheckPack(pack));
    }

    [Theory]
    [InlineData("images/card.png", "images/card.png")]
    [InlineData("images/card.png", "res://images/card.png")]
    [InlineData("images/card.png", "IMAGES/CARD.PNG")]
    public void DuplicateNormalizedPackPathsAreRefused(string first, string second)
    {
        using var pack = new MemoryStream(TestPack.Build((first, [1]), (second, [2])));
        Assert.Contains("duplicate", Assert.Throws<InvalidDataException>(() => ModImport.CheckPack(pack)).Message);
    }

    [Theory]
    [InlineData("base overflow")]
    [InlineData("offset overflow")]
    [InlineData("size overflow")]
    [InlineData("header data")]
    [InlineData("directory data")]
    [InlineData("directory in header")]
    [InlineData("truncated path")]
    [InlineData("unknown pack flags")]
    [InlineData("unknown entry flags")]
    [InlineData("invalid utf8")]
    public void MalformedDirectoryIsRefused(string fault)
    {
        byte[] bytes = TestPack.Build(("images/card.png", [1, 2, 3]));
        using var pack = new MemoryStream(bytes);
        using var writer = new BinaryWriter(pack, Encoding.UTF8, leaveOpen: true);
        long directory = BitConverter.ToInt64(bytes, 32);
        int nameLength = BitConverter.ToInt32(bytes, (int)directory + 4);
        long offsetAt = directory + 8 + nameLength;
        switch (fault)
        {
            case "base overflow": pack.Position = 24; writer.Write(ulong.MaxValue); break;
            case "offset overflow": pack.Position = offsetAt; writer.Write(ulong.MaxValue - 100); break;
            case "size overflow": pack.Position = offsetAt + 8; writer.Write(ulong.MaxValue); break;
            case "header data": pack.Position = 20; writer.Write(0u); break;
            case "directory data": pack.Position = offsetAt; writer.Write(directory - 104); break;
            case "directory in header": pack.Position = 32; writer.Write(40L); break;
            case "truncated path": pack.Position = directory + 4; writer.Write(4096u); break;
            case "unknown pack flags": pack.Position = 20; writer.Write(6u); break;
            case "unknown entry flags": pack.Position = offsetAt + 32; writer.Write(4u); break;
            case "invalid utf8": pack.Position = directory + 8; writer.Write((byte)0xff); break;
        }
        Assert.Throws<InvalidDataException>(() => ModImport.CheckPack(pack));
    }

    [Fact]
    public void ResourceSchemePathsRemainSupported()
    {
        using var pack = new MemoryStream(TestPack.Build(("res://images/card.png", [1, 2, 3])));
        ModImport.CheckPack(pack);
    }

    private static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    private static byte[] Text(string text) => Encoding.UTF8.GetBytes(text);
}

/// <summary>Mods' packs as their authors exported them, in the repository's <c>.local/mod-packs</c>. Skipped when they are not there.</summary>
public sealed class LocalModPacksFactAttribute : FactAttribute
{
    public static readonly string? Folder = Find();

    public LocalModPacksFactAttribute()
    {
        if (Folder == null) Skip = "No mod packs in .local/mod-packs on this Mac.";
    }

    private static string? Find()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder != null; folder = folder.Parent)
            if (File.Exists(Path.Combine(folder.FullName, "STS2Mobile.slnx")))
            {
                string packs = Path.Combine(folder.FullName, ".local", "mod-packs");
                return Directory.Exists(packs) ? packs : null;
            }
        return null;
    }
}

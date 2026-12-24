using System.Text.Json;
using PhoneBox.Agent;
using Xunit;

namespace PhoneBox.Agent.Tests;

/// <summary>Battery care with two shortcuts: keys that act on this computer never count as a power switch (#2289).</summary>
[Collection("Shortcut lock hooks")] // LockComputer is static
public sealed class ChargeGuardShortcutTests
{
    [Fact]
    public async Task ALockKeyPickedAsPowerOffNeverLocksTheComputer()
    {
        var before = Shortcuts.LockComputer;
        var locks = 0;
        Shortcuts.LockComputer = () => locks++;
        try
        {
            await using var f = new ChargeRecoveryFixture(gateOff: false);
            f.ConfigureShortcuts("""[{"id":"lock","label":"Lock","cmd":"builtin:lock"}]""", on: "lock", off: "lock");
            foreach (var action in new[] { "off", "on" })
                Assert.Contains("'Lock' acts on this computer", await f.Guard.Switch(f.Settings, action));
            Assert.Equal(0, locks);
        }
        finally { Shortcuts.LockComputer = before; }
    }

    [Theory]
    [InlineData("builtin:lock", null, true)]
    [InlineData(" Builtin:Monitor-Off ", null, true)]
    [InlineData("builtin:screens", null, true)]
    [InlineData("plug.exe", "builtin:mute", true, true)]
    [InlineData("plug.exe", "builtin:mute", false, false)] // not an on / off key: the leftover off command never runs
    [InlineData("uhubctl", null, false)]
    [InlineData("builtin:macro", null, false)] // its steps may switch a plug
    [InlineData("https://plug.local/off", "https://plug.local/on", false, true)]
    public void OnlyKeysForTheComputerItselfAreRefused(string cmd, string? offCmd, bool refused, bool toggle = false) =>
        Assert.Equal(refused, ChargeGuard.ActsOnComputer(new Shortcut { Cmd = cmd, OffCmd = offCmd, Toggle = toggle }));
    [Theory]
    [InlineData("builtin:macro")]
    [InlineData("builtin:cycle")]
    public async Task AMacroOrCycleThatReachesALockKeyNeverLocksTheComputer(string cmd)
    {
        var before = Shortcuts.LockComputer;
        var locks = 0;
        Shortcuts.LockComputer = () => locks++;
        try
        {
            await using var f = new ChargeRecoveryFixture(gateOff: false);
            var indirect = cmd == "builtin:macro"
                ? "{\"id\":\"off-by\",\"label\":\"Off by macro\",\"cmd\":\"builtin:macro\",\"steps\":[\"shortcut:lock\"]}"
                : "{\"id\":\"off-by\",\"label\":\"Off by cycle\",\"cmd\":\"builtin:cycle\",\"cycle\":[\"lock\",\"usb\"]}";
            f.ConfigureShortcuts("[{\"id\":\"lock\",\"label\":\"Lock\",\"cmd\":\"builtin:lock\"},{\"id\":\"usb\",\"label\":\"USB off\",\"cmd\":\"uhubctl\"}," + indirect + "]", on: "usb", off: "off-by");
            Assert.Contains("'Lock' acts on this computer", await f.Guard.Switch(f.Settings, "off"));
            Assert.Equal(0, locks);
        }
        finally { Shortcuts.LockComputer = before; }
    }
    [Theory]
    [InlineData("lock", "power off")]
    [InlineData("macro", "power off")]
    [InlineData("cycle", "power on")]
    public void SaveRefusesBatteryCareWhosePowerShortcutActsOnTheComputer(string chosen, string action)
    {
        const string keys = """
            [{"id":"lock","label":"Lock","cmd":"builtin:lock"},
             {"id":"macro","label":"Macro","cmd":"builtin:macro","steps":["shortcut:lock"]},
             {"id":"cycle","label":"Cycle","cmd":"builtin:cycle","cycle":["lock","usb"]},
             {"id":"usb","label":"USB off","cmd":"uhubctl"}]
            """;
        var on = action == "power on" ? chosen : "usb";
        var off = action == "power off" ? chosen : "usb";
        var dir = Path.Combine(Path.GetTempPath(), "phonebox-charge-acting-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var store = new ConfigStore(Path.Combine(dir, "config.json"));
            var error = store.Save("{\"shortcuts\":" + keys + ",\"charge\":{\"enabled\":true,\"method\":\"shortcuts\",\"onShortcut\":\"" + on + "\",\"offShortcut\":\"" + off + "\"}}");
            Assert.Equal($"Battery care's {action} shortcut 'Lock' acts on this computer and can't switch the phone's power; choose another shortcut", error);
            Assert.False(store.Get().Charge.Enabled);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
    [Fact]
    public void AShorterRouteToAnActingKeyIsStillFound()
    {
        // the long branch reaches x at depth four and its lock at depth five: the shorter root -> x -> lock must still be checked
        var cfg = new AgentConfig
        {
            Shortcuts =
            [
                new Shortcut { Id = "lock", Label = "Lock", Cmd = "builtin:lock" },
                new Shortcut { Id = "x", Label = "X", Cmd = "builtin:macro", Steps = ["shortcut:lock"] },
                new Shortcut { Id = "c", Label = "C", Cmd = "builtin:macro", Steps = ["shortcut:x"] },
                new Shortcut { Id = "b", Label = "B", Cmd = "builtin:macro", Steps = ["shortcut:c"] },
                new Shortcut { Id = "a", Label = "A", Cmd = "builtin:macro", Steps = ["shortcut:b"] },
                new Shortcut { Id = "root", Label = "Root", Cmd = "builtin:macro", Steps = ["if:push:never-set", "shortcut:a", "endif", "shortcut:x"] },
            ],
        };
        Assert.Equal("Lock", ChargeGuard.ActsOnComputer(cfg, "root")?.Label);
    }
    [Theory]
    [InlineData("shortcut :lock")]
    [InlineData("shortcut: lock")]
    [InlineData(" SHORTCUT : lock ")]
    [InlineData("Shortcut:lock")]
    public void MacroStepsAreReadLikeTheExecutor(string step)
    {
        var cfg = new AgentConfig
        {
            Shortcuts =
            [
                new Shortcut { Id = "lock", Label = "Lock", Cmd = "builtin:lock" },
                new Shortcut { Id = "m", Label = "M", Cmd = "builtin:macro", Steps = [step] },
            ],
        };
        Assert.Equal("Lock", ChargeGuard.ActsOnComputer(cfg, "m")?.Label);
    }
    [Fact]
    public void PersistGeneratedStillWritesTokensForARefusedLegacyConfig()
    {
        var dir = Path.Combine(Path.GetTempPath(), "phonebox-charge-acting-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "config.json");
            File.WriteAllText(path, """{"shortcuts":[{"id":"lock","label":"Lock","cmd":"builtin:lock"}],"charge":{"enabled":true,"method":"shortcuts","onShortcut":"lock","offShortcut":"lock"}}""");
            var store = new ConfigStore(path);
            var token = store.Get().Lan.Token;
            Assert.False(string.IsNullOrWhiteSpace(token));
            store.PersistGenerated();
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            Assert.Equal(token, doc.RootElement.GetProperty("lan").GetProperty("token").GetString());
            Assert.NotNull(store.Save(File.ReadAllText(path))); // a settings save of the same config is still refused
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
    [Fact]
    public void SaveStillLetsTheUserTurnBatteryCareOffWhenALockKeyWasSaved()
    {
        const string keys = """[{"id":"lock","label":"Lock","cmd":"builtin:lock"}]""";
        var dir = Path.Combine(Path.GetTempPath(), "phonebox-charge-acting-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "config.json");
            File.WriteAllText(path, "{\"shortcuts\":" + keys + ",\"charge\":{\"enabled\":true,\"method\":\"shortcuts\",\"onShortcut\":\"lock\",\"offShortcut\":\"lock\"}}");
            var store = new ConfigStore(path);
            Assert.Null(store.Save("{\"shortcuts\":" + keys + ",\"charge\":{\"enabled\":false,\"method\":\"shortcuts\",\"onShortcut\":\"lock\",\"offShortcut\":\"lock\"}}"));
            Assert.False(store.Get().Charge.Enabled);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}

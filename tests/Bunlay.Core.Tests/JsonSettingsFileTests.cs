using Bunlay.Core.Settings;

namespace Bunlay.Core.Tests;

public sealed class JsonSettingsFileTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(), "bunlay-tests", Guid.NewGuid().ToString("N"));

    private JsonSettingsFile Store => new(Path.Combine(_root, "settings.json"));

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private sealed class Sample
    {
        public int Number { get; set; } = 7;
        public string Text { get; set; } = "default";
    }

    [Fact]
    public void SaveThenLoad_ReturnsTheStoredValue()
    {
        Store.Save(new Sample { Number = 42, Text = "stored" });

        Sample loaded = Store.Load<Sample>();

        Assert.Equal(42, loaded.Number);
        Assert.Equal("stored", loaded.Text);
    }

    [Fact]
    public void Load_MissingFile_ReturnsDefaults()
    {
        Sample loaded = Store.Load<Sample>();

        Assert.Equal(7, loaded.Number);
        Assert.Equal("default", loaded.Text);
    }

    [Fact]
    public void Load_CorruptFile_ReturnsDefaults()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Path.Combine(_root, "settings.json"), "not json at all");

        Sample loaded = Store.Load<Sample>();

        Assert.Equal(7, loaded.Number);
    }
}

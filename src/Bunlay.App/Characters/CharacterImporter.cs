using System.IO;
using System.IO.Compression;
using Bunlay.Core.Characters;

namespace Bunlay.App.Characters;

/// <summary>The error that blocks an import.</summary>
internal sealed class ImportException(string message) : Exception(message);

/// <summary>Installs a character folder into the user's character root.</summary>
internal static class CharacterImporter
{
    /// <summary>Validates the folder, copies it into the root, and loads
    /// the copy. A failed copy removes its partial folder.</summary>
    /// <returns>The manifest of the installed copy.</returns>
    /// <exception cref="ManifestException">The folder holds no valid
    /// character.</exception>
    /// <exception cref="ImportException">The character name or the folder
    /// name is already installed.</exception>
    public static CharacterManifest Import(string source,
        IReadOnlyList<CharacterManifest> installed, string? folderName = null)
    {
        CharacterManifest manifest = ManifestLoader.Load(source);
        if (installed.Any(c => string.Equals(
            c.Name, manifest.Name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ImportException(
                $"A character with the name '{manifest.Name}' is already installed.");
        }
        string folder = folderName ?? new DirectoryInfo(source).Name;
        string destination = Path.Combine(CharacterLocator.Roots[0], folder);
        if (Directory.Exists(destination))
        {
            throw new ImportException(
                $"A character folder with the name '{folder}' is already installed.");
        }
        try
        {
            CopyFolder(source, destination);
        }
        catch
        {
            Directory.Delete(destination, recursive: true);
            throw;
        }
        return ManifestLoader.Load(destination);
    }

    /// <summary>Extracts the archive and installs the character folder
    /// inside it. The extracted files always release.</summary>
    /// <returns>The manifest of the installed copy.</returns>
    /// <exception cref="ManifestException">The archive holds no valid
    /// character.</exception>
    /// <exception cref="ImportException">The archive holds no manifest
    /// file, or the character is already installed.</exception>
    public static CharacterManifest ImportArchive(
        string archive, IReadOnlyList<CharacterManifest> installed)
    {
        string staging = Path.Combine(Path.GetTempPath(),
            "Bunlay-import-" + Guid.NewGuid().ToString("N"));
        try
        {
            ZipFile.ExtractToDirectory(archive, staging);
            string source = FindManifestFolder(staging)
                ?? throw new ImportException(
                    "The archive holds no manifest.json file.");
            string folder = source == staging
                ? Path.GetFileNameWithoutExtension(archive)
                : new DirectoryInfo(source).Name;
            return Import(source, installed, folder);
        }
        finally
        {
            if (Directory.Exists(staging))
            {
                Directory.Delete(staging, recursive: true);
            }
        }
    }

    /// <summary>Finds the folder that holds the manifest file.</summary>
    /// <returns>The given folder, the first direct subfolder with a
    /// manifest, or null.</returns>
    private static string? FindManifestFolder(string root)
    {
        if (File.Exists(Path.Combine(root, "manifest.json")))
        {
            return root;
        }
        return Directory.EnumerateDirectories(root).FirstOrDefault(
            folder => File.Exists(Path.Combine(folder, "manifest.json")));
    }

    /// <summary>Copies a folder with its files and subfolders.</summary>
    private static void CopyFolder(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (string file in Directory.EnumerateFiles(source))
        {
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));
        }
        foreach (string folder in Directory.EnumerateDirectories(source))
        {
            CopyFolder(folder,
                Path.Combine(destination, new DirectoryInfo(folder).Name));
        }
    }
}

using CommunityToolkit.Mvvm.ComponentModel;
using Garethp.ModsOfMistriaInstallerLib;

namespace Garethp.ModsOfMistriaGUI.Models;

public partial class ModImportItem(ModImportPackage package) : ObservableObject
{
    public ModImportPackage Package { get; } = package;

    [ObservableProperty] private bool _isSelected = true;

    public string DisplayName => $"{Package.Name} {Package.Version} by {Package.Author}";

    public string FileName => Package.FileName;

    public string SourcePath => Package.SourcePath;

    public string SourceLocation => Path.GetDirectoryName(Package.SourcePath) ?? Package.SourcePath;
}

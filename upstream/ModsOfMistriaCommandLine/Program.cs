// See https://aka.ms/new-console-template for more information

using System.Reflection;
using Garethp.ModsOfMistriaInstallerLib;
using Garethp.ModsOfMistriaInstallerLib.Lang;

var currentExe = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
var currentVersionString =
    currentExe.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version ?? "0.1.0";
var informationalVersion =
    currentExe.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
    ?? currentVersionString;

if (args.Contains("--version"))
{
    Console.WriteLine($"MOMI - GML Edition {informationalVersion} (file version {currentVersionString})");
    Environment.Exit(0);
}

if (args.Contains("--help"))
{
    Console.WriteLine("MOMI - GML Edition (Experimental)");
    Console.WriteLine("  --game-dir <path>   Fields of Mistria test directory");
    Console.WriteLine("  --mods-dir <path>   Mod source directory");
    Console.WriteLine("  --config-dir <path> Isolated game config directory");
    Console.WriteLine("  --uninstall         Restore assets.zip from assets.bak.zip");
    Console.WriteLine("  --version           Display application version");
    Environment.Exit(0);
}

ForkRuntimeOptions.Apply(args);

Logger.LogAdded += (_, e) => Console.WriteLine(e.Message);

Logger.Log(Resources.CLIRunningBuild, currentVersionString);

if (Environment.Is64BitOperatingSystem && !Environment.Is64BitProcess)
{
    Logger.Log(Resources.CLIWarning32Bit);
}

if (args.Contains("--uninstall"))
{
    Standalone.UnInstall();
    Logger.Log(Resources.CLIUninstallComplete);
}
else
{
    Standalone.Run();
    Logger.Log(Resources.CLICompleted);
}

if (Environment.GetEnvironmentVariable("EXIT_ON_COMPLETE") != "true")
{
    Console.WriteLine("Press any key to exit.");
    Console.ReadKey();
}

// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Tools;

namespace bottlenoselabs.WatchCode;

internal static class CommandLine
{
    public const int Success = 0;
    public const int Failure = 1;
    public const int Misused = 2;

    private const string UntilInputEndsOption = "--until-input-ends";
    private const string Usage = """
        Builds a game's libraries each time its code is saved, so that a game that's running swaps them.

        Usage: watchcode <game folder> [--until-input-ends] [<options of dotnet build>]

          <game folder>       The folder with the game's project file.
          --until-input-ends  Stops when the standard input ends too, as it does when the program that started WatchCode ends.
          <options>           The options that the game was built with, such as -c Release. It's always built with Zero C#.
        """;

    public static int Run(string[] arguments)
    {
        if (arguments.Length == 0 || arguments[0] is "--help" or "-h")
        {
            Console.WriteLine(Usage);
            return arguments.Length == 0 ? Misused : Success;
        }

        var folder = Path.GetFullPath(arguments[0]);
        var projects = Directory.Exists(folder) ? Directory.GetFiles(folder, "*.csproj") : [];
        if (projects.Length != 1)
        {
            Console.Error.WriteLine($"watchcode: '{folder}' should be a folder with one project file. See watchcode --help.");
            return Misused;
        }

        var buildOptions = arguments.Skip(1).Where(static x => x != UntilInputEndsOption).ToArray();
        var game = GameProject.Read(projects[0], buildOptions);
        if (game == null)
        {
            return Failure;
        }

        if (!Directory.Exists(game.LibrariesFolder))
        {
            Console.Error.WriteLine($"watchcode: The game wasn't built with these options, because '{game.LibrariesFolder}' isn't there. Build it with Zero C# and the same options first.");
            return Failure;
        }

        var builder = new LibraryBuilder(game, Dotnet.TryRead);
        using var inputToEndWith = arguments.Contains(UntilInputEndsOption) ? Console.OpenStandardInput() : null;
        FolderWatcher.Watch(
            game.CodeFolders,
            ["*.cs", "*.csproj"],
            inputToEndWith,
            () =>
            {
                game.WriteCodeState(CodeState.Ready);
                var names = string.Join(", ", game.CodeFolders.Select(Path.GetFileName));
                Console.WriteLine($"watchcode: Watching the code in {names}, to build the libraries in {game.LibrariesFolder}.{(inputToEndWith == null ? " Press Ctrl+C to stop." : string.Empty)}");
            },
            () => Console.WriteLine($"watchcode: {builder.Build()}"));
        game.WriteCodeState(CodeState.Ready);
        Console.WriteLine("watchcode: Stopped watching.");
        return Success;
    }
}

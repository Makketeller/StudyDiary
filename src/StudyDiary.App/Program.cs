// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;

namespace StudyDiary.App;

class Program
{
    /// <summary>
    /// Opens the small window of quick capture in place of the diary. It stands
    /// in people's keyboard settings, so it never changes.
    /// </summary>
    internal const string CaptureArgument = "--capture";

    /// <summary>
    /// Followed by the file that this one was copied from, to delete once the
    /// app that made the copy has closed (DESIGN §10).
    /// </summary>
    internal const string MovedArgument = "--moved-from";

    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp()
        .StartWithClassicDesktopLifetime(args);

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
#if DEBUG
            // Only while developing: on Linux, .NET passes these lines on to
            // the system's log, which is no place for anything about a diary.
            .LogToTrace()
#endif
            ;
}

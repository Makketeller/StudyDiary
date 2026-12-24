// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Threading;
using StudyDiary.App.ViewModels;
using StudyDiary.App.Views;
using StudyDiary.Data;

namespace StudyDiary.App;

public partial class App : Application
{
    // How often an app left open looks whether today has its backup.
    private static readonly TimeSpan DailyBackupCheck = TimeSpan.FromHours(1);

    // How long closing waits for the last backup. A folder on a network that
    // has gone away can hang for minutes, and the next start makes good
    // whatever was missed (DESIGN §7).
    private static readonly TimeSpan LongestWaitWhenClosing = TimeSpan.FromSeconds(10);

    // Held for as long as the app runs. A field, because a lock nobody
    // refers to would be let go when the garbage collector finds it.
    private ProfileLock? _profileLock;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            Start(desktop);

        base.OnFrameworkInitializationCompleted();
    }

    // The startup entry point: it only awaits, so anything StartAsync throws
    // reaches the last-resort handler once there is a window (ARCHITECTURE).
    private async void Start(IClassicDesktopStyleApplicationLifetime desktop) =>
        await StartAsync(desktop);

    // The composition root: the one place that names the real clock and the
    // real data folder (ARCHITECTURE).
    private async Task StartAsync(IClassicDesktopStyleApplicationLifetime desktop)
    {
        var localAppData = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.Create);
        // A Debug build keeps its own diary, so development never opens the
        // one in daily use (ARCHITECTURE).
#if DEBUG
        var profileFolder = DataLayout.DevelopmentProfileFolder(localAppData);
#else
        var profileFolder = DataLayout.DefaultProfileFolder(localAppData);
#endif

        // Before the window shows, so it opens in its theme and in its place
        // rather than changing in front of the user.
        var settings = await AppSettings.LoadAsync(profileFolder);
        var themes = new ThemeKeeper(this, settings);

        if (desktop.Args?.Contains(Program.CaptureArgument) == true)
        {
            await StartCaptureAsync(desktop, profileFolder);
            return;
        }

        var viewModel = new MainWindowViewModel();
        var window = new MainWindow { DataContext = viewModel };
        var lastResort = LastResortHandler.Install(window);
        var placement = WindowKeeper.PutBack(window, settings);
        desktop.MainWindow = window;
        window.Show();

        // Before anything reads the diary: a second copy of the app must not
        // even look at files the first may be writing (DESIGN §7).
        _profileLock = ProfileLock.TryTake(profileFolder);
        if (_profileLock is null)
        {
            viewModel.ShowAlreadyOpen();
            return;
        }

        // Named before it is made: the diary opens quick capture, which hands
        // its thought to the diary.
        DiaryKeeper? keeper = null;
        CaptureWindow? captureWindow = null;
        var quickCapture = new QuickCapture(TheCaptureShortcut(), settings, OpenCapture);
        var appMenu = TheAppMenu(settings);
        appMenu?.FollowProgram();
        keeper = new DiaryKeeper(
            viewModel, new WindowFilePicker(window), TimeProvider.System, settings, themes,
            quickCapture, appMenu, profileFolder);
        CloseAfterLastBackup(window, placement, keeper, lastResort);
        await keeper.OpenAsync();
        window.Activated += (_, _) => TakeInCaptured();
        // Its words are kept, as whenever it closes.
        window.Closed += (_, _) => captureWindow?.Close();
        DispatcherTimer.Run(() => { BackUpOnceADay(keeper); return true; }, DailyBackupCheck);
        // A Debug build would take the shortcut from the diary in daily use.
#if !DEBUG
        await quickCapture.SetUpKeysAsync();
#endif
        await keeper.LoadCaptureKeysAsync();

        // An event handler: it only awaits (ARCHITECTURE).
        async void TakeInCaptured()
        {
            // After a bug nothing more is written.
            if (keeper is null || lastResort.HasFailed)
                return;

            await keeper.TakeInCapturedAsync();
            await keeper.LoadCaptureKeysAsync();
        }

        // From the menu. The window is the same as the shortcut's, and leaves
        // its thought in the same place.
        async void OpenCapture()
        {
            if (captureWindow is not null)
            {
                captureWindow.Activate();
                return;
            }

            captureWindow = new CaptureWindow();
            captureWindow.Closed += (_, _) =>
            {
                captureWindow = null;
                TakeInCaptured();
            };
            await ShowCaptureAsync(captureWindow, profileFolder);
        }
    }

    // Null for a Debug build, which would take the place of the app in daily
    // use, and for a system whose menu is not known.
    private static AppMenu? TheAppMenu(AppSettings settings)
    {
#if DEBUG
        return null;
#else
        IAppMenuEntry? entry =
            OperatingSystem.IsWindows() ? new WindowsAppMenuEntry(StartMenu, ThisProgram)
            : OperatingSystem.IsLinux() ? new LinuxAppMenuEntry(
                ThisProgram, () => AssetLoader.Open(new Uri("avares://Fledge/fledge.png")),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share"),
                DataHome)
            : null;
        return entry is null ? null : new AppMenu(entry, settings);
#endif
    }

    private static string ThisProgram => Environment.ProcessPath
        ?? throw new InvalidOperationException("The program doesn't know its own path.");

    private static string StartMenu => Environment.GetFolderPath(Environment.SpecialFolder.Programs);

    // XDG_DATA_HOME, or null. .NET passes over a relative path in it, as the
    // standard asks.
    private static string? DataHome =>
        Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { } path && Path.IsPathRooted(path) ? path : null;

    // Each system keeps shortcuts in a way of its own (DESIGN §9).
    private static ICaptureShortcut TheCaptureShortcut()
    {
        if (OperatingSystem.IsWindows())
            return new WindowsCaptureShortcut(StartMenu, ThisProgram);

        return GnomeCaptureShortcut.IsFor(Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP"))
            ? new GnomeCaptureShortcut(GnomeCaptureShortcut.RunGsettingsAsync, ThisProgram, DataHome)
            : new CaptureShortcutByHand(ThisProgram);
    }

    // Quick capture (DESIGN §9). It takes no lock and opens no diary: that may
    // be open in another window, or belong to a version this one can't read.
    private static async Task StartCaptureAsync(
        IClassicDesktopStyleApplicationLifetime desktop, string profileFolder)
    {
        var window = new CaptureWindow();
        LastResortHandler.Install(window);
        desktop.MainWindow = window;
        await ShowCaptureAsync(window, profileFolder);
    }

    private static async Task ShowCaptureAsync(CaptureWindow window, string profileFolder)
    {
        var captures = new CapturedFolder(profileFolder);
        IScreenshots screenshots = OperatingSystem.IsWindows()
            ? new WindowsScreenshots(window)
            : new PortalScreenshots(window);
        var capture = new CaptureViewModel(
            captures, new WindowFilePicker(window), screenshots, TheCaptureShortcut(),
            TimeProvider.System, unfinished: await captures.TakeUnfinishedAsync(),
            closed: window.Close);
        window.DataContext = capture;
        window.Show();
        // GNOME gives a new window the keyboard only when asked to, if the
        // program in front was just typed in.
        window.Activate();

        // After it shows: the keys are only said below the box.
        await capture.Shortcut.LoadAsync();
    }

    // The timer's entry point: it only awaits (ARCHITECTURE).
    private static async void BackUpOnceADay(DiaryKeeper keeper) =>
        await keeper.BackUpOnceADayAsync();

    // Closing cannot await, so the first request is turned down, the keeper
    // finishes, and the window is closed again.
    private static void CloseAfterLastBackup(
        Window window, WindowKeeper placement, DiaryKeeper keeper, LastResortHandler lastResort)
    {
        var isFinished = false;

        window.Closing += async (_, closing) =>
        {
            // After a bug nothing more is written. When the computer is
            // shutting down nothing is held up: the next start backs up.
            if (isFinished || lastResort.HasFailed
                || closing.CloseReason == WindowCloseReason.OSShutdown)
                return;

            closing.Cancel = true;
            isFinished = true;
            window.IsEnabled = false;
            try
            {
                await placement.RememberAsync();

                // Awaited twice: the first ends the wait, the second lets a
                // bug in closing reach the last-resort handler.
                await await Task.WhenAny(
                    keeper.CloseAsync(), Task.Delay(LongestWaitWhenClosing));
            }
            finally
            {
                window.IsEnabled = true;
            }

            window.Close();
        };
    }
}

// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Media.Imaging;
using StudyDiary.App.ViewModels;
using Tmds.DBus.Protocol;

namespace StudyDiary.App;

/// <summary>
/// Screenshots through the desktop's portal, which every Linux desktop has for
/// what an app may not do by itself. It opens the desktop's own tool for them.
/// The portal is reached over D-Bus, with the library Avalonia brings along.
/// </summary>
internal sealed class PortalScreenshots(Window window) : IScreenshots
{
    private const string Portal = "org.freedesktop.portal.Desktop";
    private const string PortalPath = "/org/freedesktop/portal/desktop";

    private const string Label = "Screenshot";

    private static readonly TimeSpan BetweenLooks = TimeSpan.FromMilliseconds(200);
    private const int Looks = 5;

    public async Task<NewImage?> TakeAsync()
    {
        var before = await ClipboardImageAsync();
        var file = await OutOfTheWay.WhileAsync(window, AskAsync);
        if (file is not null)
            return new NewImage(Label, () => Task.FromResult<Stream>(File.OpenRead(file)));

        // GNOME can say that nothing was taken when its window closed before
        // the picture was written. It is on the clipboard all the same.
        for (var look = 0; look < Looks; look++)
        {
            if (await ClipboardImageAsync() is { } now && !now.AsSpan().SequenceEqual(before))
                return new NewImage(Label, () => Task.FromResult<Stream>(new MemoryStream(now)));

            await Task.Delay(BetweenLooks);
        }

        return null;
    }

    private async Task<byte[]?> ClipboardImageAsync()
    {
        if (window.Clipboard is not { } clipboard)
            return null;

        using var bitmap = await clipboard.TryGetBitmapAsync();
        if (bitmap is null)
            return null;

        var image = new MemoryStream();
        bitmap.Save(image, PngBitmapEncoderOptions.Default);
        return image.ToArray();
    }

    // The portal answers with a signal, later, on an object whose name both
    // sides know beforehand. Null for no picture.
    private static async Task<string?> AskAsync()
    {
        try
        {
            using var connection = new DBusConnection(
                DBusAddress.Session ?? throw new IOException("There is no session bus."));
            await connection.ConnectAsync();

            var token = $"studydiary{Guid.NewGuid():N}";
            var sender = connection.UniqueName!.TrimStart(':').Replace('.', '_');
            var answer = new TaskCompletionSource<string?>();
            using var _ = await connection.WatchSignalAsync(
                Portal, $"{PortalPath}/request/{sender}/{token}",
                "org.freedesktop.portal.Request", "Response",
                ReadAnswer,
                (Notification<string?> heard) =>
                {
                    if (heard.HasValue)
                        answer.TrySetResult(heard.Value);
                    else
                        answer.TrySetException(heard.Exception ?? new IOException("The portal is gone."));
                },
                flags: ObserverFlags.EmitOnConnectionClosed | ObserverFlags.EmitOnConnectionFailed
                    | ObserverFlags.EmitOnOwnerChanged | ObserverFlags.EmitOnReaderFailed);

            await connection.CallMethodAsync(Request(connection, token));
            return await answer.Task;
        }
        catch (DBusExceptionBase e)
        {
            throw new IOException(e.Message, e);
        }
    }

    private static MessageBuffer Request(DBusConnection connection, string token)
    {
        using var writer = connection.GetMessageWriter();
        writer.WriteMethodCallHeader(
            Portal, PortalPath, "org.freedesktop.portal.Screenshot", "Screenshot", "sa{sv}");
        writer.WriteString("");
        writer.WriteDictionary(new Dictionary<string, VariantValue>
        {
            ["handle_token"] = token,
            // The user marks the part, rather than the whole screen being taken.
            ["interactive"] = true,
        });
        return writer.CreateMessage();
    }

    private static string? ReadAnswer(Message message, object? state)
    {
        var reader = message.GetBodyReader();
        var isTaken = reader.ReadUInt32() == 0;
        var results = reader.ReadDictionaryOfStringToVariantValue();
        return isTaken && results.TryGetValue("uri", out var uri)
            ? new Uri(uri.GetString()).LocalPath
            : null;
    }
}

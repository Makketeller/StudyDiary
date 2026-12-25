// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

namespace StudyDiary.App.ViewModels;

/// <summary>
/// Where the corners of a surface land in a picture, seen from one side. The
/// surface stands in a box that goes from -1 to 1 to the right and to the
/// back, and from <see cref="Floor"/> to <see cref="Ceiling"/> upwards.
/// Nothing gets smaller farther away, so lengths can be compared.
/// </summary>
public readonly struct SurfaceEye
{
    /// <summary>The surface is about half as high as it is wide.</summary>
    public const double Ceiling = 0.52, Floor = -Ceiling;

    /// <summary>Not from below, and not quite from the side or from above.</summary>
    public const double LeastTilt = 7, MostTilt = 86;

    private readonly double _turnSin, _turnCos, _tiltSin, _tiltCos, _middleX, _middleY, _size;

    /// <param name="turn">In degrees.</param>
    /// <param name="tilt">How far from above, in degrees.</param>
    /// <param name="roomX">What stays free on the left and right, for the numbers.</param>
    /// <param name="roomY">The same at the top and at the bottom.</param>
    public SurfaceEye(double turn, double tilt, double width, double height, double roomX, double roomY)
    {
        (_turnSin, _turnCos) = Math.SinCos(turn * Math.PI / 180);
        (_tiltSin, _tiltCos) = Math.SinCos(Math.Clamp(tilt, LeastTilt, MostTilt) * Math.PI / 180);
        (_middleX, _middleY) = (width / 2, height / 2);
        // As large as fits however it is turned, so that turning does not make it grow.
        _size = Math.Max(0, Math.Min(
            (width / 2 - roomX) / Math.Sqrt(2), (height / 2 - roomY) / (Math.Sqrt(2) * _tiltSin + Ceiling * _tiltCos)));
    }

    /// <summary>Which of two walls is behind the surface as it is seen now: -1 for the left one, and 1 for the right.</summary>
    public int BackWallX => _turnSin >= 0 ? -1 : 1;

    /// <summary>The same for the wall at the front, -1, and the one at the back.</summary>
    public int BackWallY => _turnCos >= 0 ? 1 : -1;

    /// <param name="x">To the right, from -1 to 1.</param>
    /// <param name="y">To the back, from -1 to 1.</param>
    /// <returns>Where it is in the picture, and how near. The nearer, the larger.</returns>
    public (double X, double Y, double Near) See(double x, double y, double z)
    {
        // Along the picture and towards the eye, before it is tilted.
        var along = x * _turnCos + y * _turnSin;
        var towards = x * _turnSin - y * _turnCos;
        return (
            _middleX + along * _size,
            _middleY + (towards * _tiltSin - z * _tiltCos) * _size,
            towards * _tiltCos + z * _tiltSin);
    }
}

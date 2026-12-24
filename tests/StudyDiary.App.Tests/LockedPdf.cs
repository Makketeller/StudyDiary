// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.


namespace StudyDiary.App.Tests;

/// <summary>
/// A page that says "Behind the lock", locked with AES-256 as PDF programs do
/// it now. Made with qpdf 11: <c>qpdf --encrypt sésame owner 256</c>.
/// </summary>
internal static class LockedPdf
{
    public const string Password = "sésame";

    public static byte[] Content => Convert.FromBase64String("""
        JVBERi0xLjcKJb/3ov4KMSAwIG9iago8PCAvRXh0ZW5zaW9ucyA8PCAvQURCRSA8PCAvQmFzZVZlcnNpb24gLzEuNyAvRXh0ZW5zaW9uTGV2ZW
        wgOCA+PiA+PiAvUGFnZXMgMiAwIFIgL1R5cGUgL0NhdGFsb2cgPj4KZW5kb2JqCjIgMCBvYmoKPDwgL0NvdW50IDEgL0tpZHMgWyAzIDAgUiBd
        IC9UeXBlIC9QYWdlcyA+PgplbmRvYmoKMyAwIG9iago8PCAvQ29udGVudHMgNCAwIFIgL01lZGlhQm94IFsgMCAwIDMwMCA0MDAgXSAvUGFyZW
        50IDIgMCBSIC9SZXNvdXJjZXMgPDwgL0ZvbnQgPDwgL0YgNSAwIFIgPj4gPj4gL1R5cGUgL1BhZ2UgPj4KZW5kb2JqCjQgMCBvYmoKPDwgL0xl
        bmd0aCA4MCAvRmlsdGVyIC9GbGF0ZURlY29kZSA+PgpzdHJlYW0Ktrk+nlAr36SduC2BiJn1sMY3ovwTqBM7gX0VWrMJmg8Z3XA7CZb2RmfhfD
        EDKB1Tv1WaP9GOPmuxQ2mktpvsaz8L8AoiNyhyplztz6JLPqJlbmRzdHJlYW0KZW5kb2JqCjUgMCBvYmoKPDwgL0Jhc2VGb250IC9IZWx2ZXRp
        Y2EgL1N1YnR5cGUgL1R5cGUxIC9UeXBlIC9Gb250ID4+CmVuZG9iago2IDAgb2JqCjw8IC9DRiA8PCAvU3RkQ0YgPDwgL0F1dGhFdmVudCAvRG
        9jT3BlbiAvQ0ZNIC9BRVNWMyAvTGVuZ3RoIDMyID4+ID4+IC9GaWx0ZXIgL1N0YW5kYXJkIC9MZW5ndGggMjU2IC9PIDxkNjUzYjhkZDhjMGE1
        MzZjMGZiNzI2YzIyY2NiZTYxNzViZWE1N2UxYzgxMjRhOThmNWJiY2I3NmFkNjcyY2YxMDY3NTBlZTk2YjQ5MDZmNTAwZWIxYzE0ZGZjYWMxOD
        Q+IC9PRSA8NmM0OWFhNWVjYWI2ZWM0ZWQzZDMyMjAwZjBlMjNiMDU3MWJiMzAwNjBjZWY3MDk0ZmYzMjZjODQ5YTkyZjhiZT4gL1AgLTQgL1Bl
        cm1zIDw1MDczNjFlMGI2MTQ2Mzk4ODIxOTU1MWQzYTdhOWZjYT4gL1IgNiAvU3RtRiAvU3RkQ0YgL1N0ckYgL1N0ZENGIC9VIDw4NjZiMmYwY2
        JhNjI2MDg2ZTdkMjk5YjU1MGI3OTI5OTViNGEwMjViZmJkZmQ1ODRiOGRlN2IyNjUxNTRmNjllZjE4NmY0ZWVjZTkxZTU1N2M5YTg4NzMxNWE5
        MzY1ZWI+IC9VRSA8NmU1M2M3ZWRjODVmM2MzYjRhYWYwOTNjOTlhZmM1OTE5ZjIwYjJjYjkzZTkzNTRlYThjMDdhNjIwNGU5Nzk1Mz4gL1YgNS
        A+PgplbmRvYmoKeHJlZgowIDcKMDAwMDAwMDAwMCA2NTUzNSBmIAowMDAwMDAwMDE1IDAwMDAwIG4gCjAwMDAwMDAxMzAgMDAwMDAgbiAKMDAw
        MDAwMDE4OSAwMDAwMCBuIAowMDAwMDAwMzE2IDAwMDAwIG4gCjAwMDAwMDA0NjYgMDAwMDAgbiAKMDAwMDAwMDUzNiAwMDAwMCBuIAp0cmFpbG
        VyIDw8IC9Sb290IDEgMCBSIC9TaXplIDcgL0lEIFs8YjQzNTFkYzEyMTBmMzc1OThhZGQ3YTg5NmViZGMwNjQ+PGI0MzUxZGMxMjEwZjM3NTk4
        YWRkN2E4OTZlYmRjMDY0Pl0gL0VuY3J5cHQgNiAwIFIgPj4Kc3RhcnR4cmVmCjEwODMKJSVFT0YK
        """);
}

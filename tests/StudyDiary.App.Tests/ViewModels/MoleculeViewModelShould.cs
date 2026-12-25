// StudyDiary — local-first study diary with spaced repetition.
// Copyright (C) 2026 Markus Wallin
//
// This program is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License as published by the
// Free Software Foundation, either version 3 of the License, or (at your
// option) any later version. See LICENSE for details.

using StudyDiary.App.ViewModels;
using StudyDiary.Data.Tests;
using StudyDiary.Domain.Scheduling;

namespace StudyDiary.App.Tests.ViewModels;

/// <summary>The sheet that finds a molecule or puts one together.</summary>
public class MoleculeViewModelShould
{
    private (string Name, string Code)? _done;
    private bool _cancelled;

    private MoleculeViewModel ASheet() => new((name, code) => _done = (name, code), () => _cancelled = true);

    private MoleculeViewModel ASheetWith(string words)
    {
        var sheet = ASheet();
        sheet.Words = words;
        sheet.TakeBest();
        return sheet;
    }

    // Finding

    [Fact]
    public void FindCaffeineFromItsFirstLetters()
    {
        var sheet = ASheet();

        sheet.Words = "caff";

        Assert.Equal("Caffeine", sheet.Found[0].Name);
        Assert.Equal("C\u2088H\u2081\u2080N\u2084O\u2082", sheet.Found[0].Formula);
        Assert.Null(sheet.NothingFound);
    }

    [Fact]
    public void ShowWhatWasTakenAndClearTheSearch()
    {
        var sheet = ASheetWith("caffeine");

        Assert.Equal("Caffeine", sheet.Name);
        Assert.Equal(14, sheet.Molecule.Atoms.Length);
        Assert.Equal("", sheet.Words);
        Assert.False(sheet.IsSearching);
    }

    [Fact]
    public void SayByWhichOtherNameItWasFound()
    {
        var sheet = ASheet();

        sheet.Words = "acetylsalicylic";

        Assert.Equal("Aspirin", sheet.Found[0].Name);
        Assert.NotNull(sheet.Found[0].ByName);
    }

    // As Wikipedia writes it, and not as the app's own list does.
    [Fact]
    public void KnowAspirinByAPastedCode()
    {
        var sheet = ASheetWith("O=C(C)Oc1ccccc1C(=O)O");

        Assert.Equal("Aspirin", sheet.Name);

        sheet.Done();
        Assert.Equal(("Aspirin", "O=C(C)Oc1ccccc1C(=O)O"), _done);
    }

    [Fact]
    public void DrawACodeNobodyHasNamed()
    {
        var sheet = ASheetWith("FC(Cl)(Br)CCCCI");

        Assert.False(sheet.IsEmpty);
        Assert.Equal("", sheet.Name);

        sheet.Done();
        Assert.Equal(("C5H8BrClFI", "FC(Cl)(Br)CCCCI"), _done);
    }

    [Fact]
    public void SayWhatToDoWhenTheNameIsNotKnown()
    {
        var sheet = ASheet();

        sheet.Words = "no such thing";

        Assert.Empty(sheet.Found);
        Assert.Contains("Wikipedia", sheet.NothingFound);
    }

    [Fact]
    public void SayThatACodeIsWrong()
    {
        var sheet = ASheet();

        sheet.Words = "CC(=O";

        Assert.StartsWith("This code can't be drawn.", sheet.NothingFound);
    }

    [Fact]
    public void SayWhyWhatWasClickedCannotBeDrawn()
    {
        var sheet = ASheet();
        sheet.Words = "caffeine";

        sheet.Take(sheet.Found[0] with { Code = "C1CC" });

        Assert.Equal("A ring in it is not closed.", sheet.Problem);
        Assert.False(sheet.IsSearching);
        Assert.True(sheet.IsEmpty);
    }

    [Fact]
    public void TakeNothingWhenNothingIsFound()
    {
        var sheet = ASheetWith("no such thing");

        Assert.True(sheet.IsEmpty);
        Assert.False(sheet.CanUndo);
    }

    // Building

    [Fact]
    public void PutTolueneTogetherFromARingAndABond()
    {
        var sheet = ASheet();

        sheet.Add(MoleculePiece.Benzene);
        sheet.ChooseAtom(0);
        sheet.Add(MoleculePiece.Bond);

        Assert.Equal("Toluene", sheet.Name);
        sheet.Done();
        Assert.Equal("Toluene", _done?.Name);
    }

    [Fact]
    public void GoFromAtomToBondToAtomWithTheArrows()
    {
        var sheet = ASheet();
        Assert.False(sheet.ChooseBeside(1, 0));
        sheet.Add(MoleculePiece.Bond);
        var isDrawnToTheRight = sheet.Molecule.Atoms[1].X > sheet.Molecule.Atoms[0].X;
        var ahead = isDrawnToTheRight ? 1 : -1;
        sheet.ChooseNothing();

        Assert.True(sheet.ChooseBeside(ahead, 0));
        Assert.Equal((0, null), (sheet.Atom, sheet.Bond));
        Assert.True(sheet.ChooseBeside(ahead, 0));
        Assert.Equal((null, 0), (sheet.Atom, sheet.Bond));
        Assert.True(sheet.ChooseBeside(ahead, 0));
        Assert.Equal((1, null), (sheet.Atom, sheet.Bond));

        Assert.False(sheet.ChooseBeside(ahead, 0));
        Assert.Equal((1, null), (sheet.Atom, sheet.Bond));
    }

    // Or the keyboard could not change all of what it can find.
    [Fact]
    public void ReachEveryAtomAndBondOfEveryKnownMoleculeWithTheArrows()
    {
        Assert.All(KnownMolecule.All, known =>
        {
            var molecule = MoleculeReader.Read(known.Code).Molecule!;
            Assert.Equal(molecule.Atoms.Length + molecule.Bonds.Length, ReachedIn(molecule));
        });

        static int ReachedIn(Molecule molecule)
        {
            var (reached, waiting) = (new HashSet<(int?, int?)>(), new Queue<(int? Atom, int? Bond)>([(0, null)]));
            while (waiting.TryDequeue(out var place))
            {
                if (place is (null, null) || !reached.Add(place))
                    continue;
                foreach (var (right, down) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    waiting.Enqueue(molecule.Beside(place.Atom, place.Bond, right, down));
            }
            return reached.Count;
        }
    }

    [Fact]
    public void OfferWhatFitsWhatIsChosen()
    {
        var sheet = ASheet();
        Assert.False(sheet.HasNothingChosen);

        sheet.Add(MoleculePiece.Benzene);
        Assert.True(sheet.HasNothingChosen);

        sheet.ChooseAtom(2);
        Assert.True(sheet.HasAtom);
        Assert.Equal("Add to this carbon", sheet.AddTitle);
        Assert.Equal("C", Assert.Single(sheet.Elements, element => element.IsOn).Symbol);

        sheet.ChooseBond(1);
        Assert.True(sheet.HasBond);
        Assert.False(sheet.HasAtom);
    }

    [Fact]
    public void SayWhyAStepCannotBeDoneAndLeaveTheMoleculeAlone()
    {
        var sheet = ASheetWith("CC(C)(C)C");
        var middle = Enumerable.Range(0, 5).Single(atom => sheet.Molecule.NeighboursOf(atom).Count() == 4);
        var before = sheet.Molecule;

        sheet.ChooseAtom(middle);
        sheet.Add(MoleculePiece.Bond);

        Assert.NotNull(sheet.Problem);
        Assert.Same(before, sheet.Molecule);

        sheet.ChooseNothing();
        Assert.Null(sheet.Problem);
    }

    [Fact]
    public void KeepTheAtomChosenSoThatMoreCanBeAddedToIt()
    {
        var sheet = ASheet();
        sheet.Add(MoleculePiece.Bond);
        sheet.ChooseAtom(1);

        sheet.Add(MoleculePiece.Bond);
        sheet.Add(MoleculePiece.Bond);

        Assert.Equal(1, sheet.Atom);
        Assert.Equal(4, sheet.Molecule.Atoms.Length);
    }

    [Fact]
    public void LoseTheNameOnceItIsAnotherMolecule()
    {
        var sheet = ASheetWith("caffeine");

        sheet.ChooseAtom(0);
        sheet.Remove();

        Assert.NotEqual("Caffeine", sheet.Name);
    }

    [Fact]
    public void TakeEveryStepBack()
    {
        var sheet = ASheetWith("caffeine");
        sheet.ChooseAtom(0);
        sheet.Remove();
        sheet.Clear();
        Assert.True(sheet.IsEmpty);

        sheet.Undo();
        sheet.Undo();
        Assert.Equal("Caffeine", sheet.Name);

        sheet.Undo();
        Assert.True(sheet.IsEmpty);
        Assert.False(sheet.CanUndo);
        sheet.Undo();
    }

    [Fact]
    public void DoNothingWithNothingChosen()
    {
        var sheet = ASheetWith("caffeine");
        var before = sheet.Molecule;

        sheet.Add(MoleculePiece.Benzene);
        sheet.ChangeTo("N");
        sheet.MakeDouble();
        sheet.TiltToFront();
        sheet.Remove();

        Assert.Same(before, sheet.Molecule);
    }

    // Done

    [Fact]
    public void NotFinishWithAnEmptyPage()
    {
        var sheet = ASheet();
        Assert.False(sheet.CanFinish);

        sheet.Done();

        Assert.Null(_done);
    }

    [Fact]
    public void OnlySayThatItWasCancelled()
    {
        var sheet = ASheetWith("caffeine");

        sheet.Cancel();

        Assert.True(_cancelled);
        Assert.Null(_done);
    }

    // In the writing sheet

    [Fact]
    public async Task WriteTheMoleculeWhereTheUserIs()
    {
        var (writing, written) = (await AWritingSheet(), "");

        writing.StartMolecule(words => written = words);
        Assert.True(writing.IsCoveredBySheet);
        writing.Molecule!.Words = "toluene";
        writing.Molecule.TakeBest();
        writing.Molecule.Done();

        Assert.StartsWith("![Toluene](smiles:", written);
        Assert.Null(writing.Molecule);
        Assert.False(writing.IsCoveredBySheet);
    }

    [Fact]
    public async Task WriteNothingWhenCancelled()
    {
        var (writing, written) = (await AWritingSheet(), "");

        writing.StartMolecule(words => written = words);
        writing.Molecule!.Cancel();

        Assert.Equal("", written);
        Assert.Null(writing.Molecule);
    }

    [Fact]
    public async Task PutTheChangedMoleculeInThePlaceOfTheOldOne()
    {
        var writing = await AWritingSheet();
        writing.Title = "What is ![Benzene](smiles:c1ccccc1)?";
        writing.Body = "Not ![Ethanol](smiles:CCO)";

        writing.ChangeMolecule(new MoleculePart("c1ccccc1", "Benzene"));
        Assert.Equal("Benzene", writing.Molecule!.Name);
        writing.Molecule.ChooseAtom(0);
        writing.Molecule.Add(MoleculePiece.Bond);
        writing.Molecule.Done();

        Assert.StartsWith("What is ![Toluene](smiles:", writing.Title);
        Assert.EndsWith(")?", writing.Title);
        Assert.Equal("Not ![Ethanol](smiles:CCO)", writing.Body);
    }

    private static async Task<WritingViewModel> AWritingSheet()
    {
        var clock = new ManualTimeProvider(new(2026, 12, 22, 9, 0, 0, TimeSpan.FromHours(1)));
        var diary = await DiaryViewModel.LoadAsync(
            new InMemoryEntryStore([]), clock, new LeitnerScheduler(), LeitnerLadder.Default, new Random(1),
            new FakeDiaryKeeper(), new FakeFilePicker(), new FakeThemeKeeper(), new FakePaperOpener(), new FakeShownDays(), new FakeQuickCapture(), new FakeSessionSize(), new FakeGuideKeeper());
        diary.StartNewEntry();
        return diary.Writing!;
    }
}

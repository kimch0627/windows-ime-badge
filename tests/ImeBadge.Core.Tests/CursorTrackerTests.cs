using System.Collections.Generic;
using System.Drawing;
using Xunit;

namespace ImeBadge.Tests;

public sealed class CursorTrackerTests
{
    const int Fg = 0xD2D4D9, Blue = 0x9DC2D9, Purple = 0x875FFF;
    static readonly Size Window = new(800, 600);

    static BlockCandidate Cell(int x, int y, int color = Fg, bool bar = false) => new(new Rectangle(x, y, 9, 18), color, bar);
    static readonly BlockCandidate Cursor = Cell(100, 200);
    static readonly BlockCandidate Block = Cell(300, 400, Blue);           // e.g. a "█" a program printed
    static readonly BlockCandidate LimitBar = Cell(40, 500, Purple, bar: true);

    static CursorPick Feed(CursorTracker t, long ms, params BlockCandidate[] items) => t.Next(new List<BlockCandidate>(items), Window, ms);

    [Fact]
    public void ALoneCursorIsTakenAtOnce()
    {
        var pick = Feed(new CursorTracker(), 0, Cursor, LimitBar);

        Assert.Equal(Cursor.Rect, pick.Rect);
        Assert.Equal(CursorSource.Seen, pick.Source);
        Assert.False(pick.Confirmed);
    }

    [Fact]
    public void OnlyProgressBarsGivesNoAnswer()
    {
        var pick = Feed(new CursorTracker(), 0, LimitBar, Cell(40, 480, Blue, bar: true));

        Assert.Null(pick.Rect);
        Assert.Equal("bars", pick.Why);
    }

    [Fact]
    public void TwoColoursWithNothingToTellThemApartGiveNoAnswer()
    {
        var pick = Feed(new CursorTracker(), 0, Cursor, Block);

        Assert.Null(pick.Rect);
        Assert.Equal("ambiguous", pick.Why);
    }

    [Fact]
    public void TheBlockThatBlinksIsTheCursor()
    {
        var t = new CursorTracker();
        Feed(t, 0, Cursor, Block);
        Feed(t, 500, Block);                       // cursor blinked off
        var pick = Feed(t, 1000, Cursor, Block);    // and on again

        Assert.Equal(Cursor.Rect, pick.Rect);
        Assert.True(pick.Confirmed);
        Assert.Equal("blink", pick.Why);
    }

    [Fact]
    public void TheBlockThatMovesIsTheCursor()
    {
        var t = new CursorTracker();
        var typedOne = Cell(109, 200);
        var printed = Cell(300, 400);              // same colour as the cursor, never moves
        Feed(t, 0, Cursor, printed);
        var pick = Feed(t, 200, typedOne, printed);

        Assert.Equal(typedOne.Rect, pick.Rect);
        Assert.Equal("move", pick.Why);
    }

    [Fact]
    public void AMoveRightAfterAKeyPressIsTheCursor()
    {
        var t = new CursorTracker();
        var typedOne = Cell(109, 200);
        t.Next(new List<BlockCandidate> { Cursor, Block }, Window, 0, keyMs: long.MinValue);
        var pick = t.Next(new List<BlockCandidate> { typedOne, Block }, Window, 200, keyMs: 150);

        Assert.Equal(typedOne.Rect, pick.Rect);
        Assert.True(pick.Confirmed);
        Assert.Equal("move", pick.Why);
    }

    [Fact]
    public void ABlockThatMovesWithoutAKeyPressIsNotTheCursor()
    {
        // A spinner or animation a program draws moves by itself; the cursor moves when the user types.
        var t = new CursorTracker();
        t.Next(new List<BlockCandidate> { Cursor, Block }, Window, 0, keyMs: long.MinValue);
        var pick = t.Next(new List<BlockCandidate> { Cursor, Cell(309, 400, Blue) }, Window, 200, keyMs: long.MinValue);

        Assert.Null(pick.Rect);
        Assert.Equal("ambiguous", pick.Why);
    }

    [Fact]
    public void AKeyPressedBeforeTheEarlierCaptureDoesNotCount()
    {
        var t = new CursorTracker();
        t.Next(new List<BlockCandidate> { Cursor, Block }, Window, 1000, keyMs: 500);
        var pick = t.Next(new List<BlockCandidate> { Cursor, Cell(309, 400, Blue) }, Window, 1200, keyMs: 500);

        Assert.False(pick.Confirmed);
        Assert.NotEqual("move", pick.Why);
    }

    [Fact]
    public void ForAWhileAfterTheKeyTheRedrawStillCounts()
    {
        // The key was pressed just before the earlier capture, but the app drew the moved cursor only afterwards.
        var t = new CursorTracker();
        var typedOne = Cell(109, 200);
        t.Next(new List<BlockCandidate> { Cursor, Block }, Window, 1000, keyMs: 960);
        var pick = t.Next(new List<BlockCandidate> { typedOne, Block }, Window, 1200, keyMs: 960);

        Assert.Equal(typedOne.Rect, pick.Rect);
        Assert.Equal("move", pick.Why);
    }

    [Fact]
    public void MovingAfterABlinkStillCounts()
    {
        var t = new CursorTracker();
        Feed(t, 0, Cursor, Block);
        Feed(t, 300, Block);
        var pick = Feed(t, 600, Cell(118, 200), Block);

        Assert.Equal(new Rectangle(118, 200, 9, 18), pick.Rect);
        Assert.Equal("move", pick.Why);
    }

    [Fact]
    public void AGrowingProgressBarIsNotMovement()
    {
        // A new filled cell appears beside the old one, which stays.
        var t = new CursorTracker();
        Feed(t, 0, Cursor, Block, Cell(500, 100, Blue));
        var pick = Feed(t, 200, Cursor, Block, Cell(500, 100, Blue), Cell(509, 100, Blue));

        Assert.False(pick.Confirmed);
    }

    [Fact]
    public void ScrollingEverythingIsNotMovement()
    {
        var t = new CursorTracker();
        Feed(t, 0, Cell(100, 200), Cell(300, 200));
        var pick = Feed(t, 200, Cell(100, 182), Cell(300, 182));

        Assert.False(pick.Confirmed);
    }

    [Fact]
    public void AConfirmedCursorIsHeldWhileBlinkedOffInsteadOfJumpingToABar()
    {
        var t = new CursorTracker();
        Feed(t, 0, Cursor, LimitBar);
        Feed(t, 500, LimitBar);
        Feed(t, 1000, Cursor, LimitBar);           // confirmed by blinking
        var pick = Feed(t, 1500, LimitBar, Block);  // off again, and something blue appeared

        Assert.Equal(Cursor.Rect, pick.Rect);
        Assert.Equal(CursorSource.Held, pick.Source);
    }

    [Fact]
    public void AConfirmedCursorIsFollowedAsItMoves()
    {
        var t = new CursorTracker();
        Feed(t, 0, Cursor, Block);
        Feed(t, 500, Block);
        Feed(t, 1000, Cursor, Block);
        var pick = Feed(t, 1100, Cell(100, 218), Cell(160, 300), Block);   // Enter: next line; and another white block appeared

        Assert.Equal(new Rectangle(100, 218, 9, 18), pick.Rect);
        Assert.True(pick.Confirmed);
    }

    [Fact]
    public void HoldingEndsAfterAWhile()
    {
        var t = new CursorTracker();
        Feed(t, 0, Cursor);
        Assert.Equal(CursorSource.Held, Feed(t, CursorTracker.HoldMs, LimitBar).Source);
        Assert.Null(Feed(t, CursorTracker.HoldMs + 1, LimitBar).Rect);
    }

    [Fact]
    public void KeepsTheColourItPickedBeforeWhenAnotherAppears()
    {
        var t = new CursorTracker();
        Feed(t, 0, Cursor);
        var pick = Feed(t, 200, Cursor, Block);

        Assert.Equal(Cursor.Rect, pick.Rect);
        Assert.Equal("last", pick.Why);
    }

    [Fact]
    public void ResizingTheWindowForgetsEverything()
    {
        var t = new CursorTracker();
        Feed(t, 0, Cursor);
        var pick = t.Next(new List<BlockCandidate> { Cursor, Block }, new Size(900, 600), 200);

        Assert.Null(pick.Rect);
        Assert.Null(t.Last);
    }

    [Fact]
    public void PreeditKeepsTheBadgeAlongTheUnderline()
    {
        var t = new CursorTracker();
        Feed(t, 0, Cursor);
        var underline = new Rectangle(109, 200, 14, 18);
        t.Preedit(underline, 300);

        Assert.Equal(underline, t.Last);
        Assert.Equal(underline, t.Hold(300 + CursorTracker.HoldMs).Rect);
    }
}

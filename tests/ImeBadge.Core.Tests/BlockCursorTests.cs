using System;
using System.Drawing;
using Xunit;

namespace ImeBadge.Tests;

public sealed class BlockCursorTests
{
    // Values measured in herdr-app 0.1.20 (graphite theme, Geist Mono 15, 100%): background #17191d,
    // text and cursor #d2d4d9, a 9×17 cell, prompt cursor at (555,770).
    const int Bg = 0x17191D, Fg = 0xD2D4D9, Blue = 0x9DC2D9;
    const int W = 400, H = 200;

    static int[] Canvas(int color = Bg)
    {
        var px = new int[W * H];
        Array.Fill(px, unchecked((int)0xFF000000) | color);
        return px;
    }

    static void Fill(int[] px, int x, int y, int w, int h, int color)
    {
        for (int yy = y; yy < y + h; yy++)
            for (int xx = x; xx < x + w; xx++)
                px[yy * W + xx] = unchecked((int)0xFF000000) | color;
    }

    /// <summary>Text-like strokes: thin vertical and horizontal lines in a glyph-sized area, never a solid cell.</summary>
    static void Glyphs(int[] px, int x, int y, int count, int color)
    {
        for (int i = 0; i < count; i++)
        {
            int gx = x + i * 9;
            Fill(px, gx + 1, y + 4, 1, 10, color);      // vertical stroke
            Fill(px, gx + 1, y + 13, 6, 1, color);      // baseline stroke
            Fill(px, gx + 5, y + 7, 2, 6, color);
        }
    }

    [Fact]
    public void FindsSolidBlockCursorAmongText()
    {
        var px = Canvas();
        Glyphs(px, 10, 20, 30, Fg);
        Glyphs(px, 10, 38, 20, Blue);
        Fill(px, 190, 38, 9, 17, Fg);

        var hit = BlockCursor.Find(px, W, H);

        Assert.NotNull(hit);
        Assert.Equal(new Rectangle(190, 38, 9, 17), hit!.Value.Rect);
        Assert.Equal(Fg, hit.Value.Color);
    }

    [Fact]
    public void FindsBlockCursorWithGlyphInside()
    {
        // A block cursor over a letter draws the letter in the background colour inside the block.
        var px = Canvas();
        Fill(px, 100, 50, 9, 17, Fg);
        Fill(px, 102, 54, 1, 9, Bg);
        Fill(px, 102, 62, 5, 1, Bg);

        var hit = BlockCursor.Find(px, W, H);

        Assert.Equal(new Rectangle(100, 50, 9, 17), hit?.Rect);
    }

    [Fact]
    public void IgnoresHollowCursorOfUnfocusedPane()
    {
        var px = Canvas();
        Fill(px, 100, 50, 9, 1, Fg);
        Fill(px, 100, 66, 9, 1, Fg);
        Fill(px, 100, 50, 1, 17, Fg);
        Fill(px, 108, 50, 1, 17, Fg);

        Assert.Null(BlockCursor.Find(px, W, H));
    }

    [Fact]
    public void IgnoresWideFilledBarsSuchAsPromptSegments()
    {
        var px = Canvas();
        Fill(px, 20, 100, 120, 17, Blue);
        Glyphs(px, 24, 100, 10, Bg);

        Assert.Null(BlockCursor.Find(px, W, H));
    }

    [Fact]
    public void IgnoresBlockThatBlendsIntoBackground()
    {
        var px = Canvas();
        Fill(px, 100, 50, 9, 17, Bg + 0x010101);

        Assert.Null(BlockCursor.Find(px, W, H));
    }

    [Fact]
    public void IgnoresTinySquaresAndTallBars()
    {
        var px = Canvas();
        Fill(px, 50, 50, 4, 4, Fg);      // a dot icon
        Fill(px, 80, 50, 9, 60, Fg);     // a scroll bar thumb
        Fill(px, 120, 50, 2, 17, Fg);    // a thin rule

        Assert.Null(BlockCursor.Find(px, W, H));
    }

    [Fact]
    public void ChoosesTheCandidateWithThePreviousColour()
    {
        var px = Canvas();
        Fill(px, 40, 150, 9, 17, Blue);   // e.g. a single "█" printed by a program, lower on screen
        Fill(px, 200, 60, 9, 17, Fg);

        var hit = BlockCursor.Find(px, W, H, previousColor: Fg);

        Assert.Equal(new Rectangle(200, 60, 9, 17), hit?.Rect);
        Assert.Equal(2, hit?.Candidates);
    }

    [Fact]
    public void ChoosesTheCandidateNearestThePreviousPosition()
    {
        var px = Canvas();
        Fill(px, 40, 150, 9, 17, Fg);
        Fill(px, 200, 60, 9, 17, Fg);

        var hit = BlockCursor.Find(px, W, H, previous: new Rectangle(191, 60, 9, 17), previousColor: Fg);

        Assert.Equal(new Rectangle(200, 60, 9, 17), hit?.Rect);
    }

    [Fact]
    public void WithoutHistoryChoosesTheLowestCandidate()
    {
        // The shell prompt is usually the lowest line in use.
        var px = Canvas();
        Fill(px, 200, 60, 9, 17, Fg);
        Fill(px, 40, 150, 9, 17, Fg);

        var hit = BlockCursor.Find(px, W, H);

        Assert.Equal(new Rectangle(40, 150, 9, 17), hit?.Rect);
    }

    [Fact]
    public void FindsBlockCursorWhoseGlyphTouchesOneEdge()
    {
        // Measured in herdr: the "P" under the cursor is anti-aliased and reaches the right edge column for six rows.
        var px = Canvas();
        Fill(px, 100, 50, 9, 20, Fg);
        Fill(px, 101, 54, 8, 2, 0x2E3438);
        Fill(px, 101, 56, 8, 4, 0x3970A8);
        Fill(px, 101, 60, 3, 6, 0x251E1D);

        Assert.Equal(new Rectangle(100, 50, 9, 20), BlockCursor.Find(px, W, H)?.Rect);
    }

    // Claude Code's status line draws progress bars whose filled cells are cursor-sized blocks: a #585858 cell
    // followed by a #303030 track, below the prompt.
    const int BarFill = 0x585858, BarTrack = 0x303030;

    static int[] PromptAboveProgressBar()
    {
        var px = Canvas();
        Glyphs(px, 10, 20, 30, Fg);
        Glyphs(px, 10, 60, 30, Fg);
        Fill(px, 100, 100, 9, 20, Fg);              // the cursor on the prompt
        Fill(px, 120, 160, 9, 20, BarFill);         // the progress bar, lower on screen
        Fill(px, 129, 160, 200, 20, BarTrack);
        return px;
    }

    [Fact]
    public void PrefersTheTextColouredBlockOverALowerProgressBarCell()
    {
        var hit = BlockCursor.Find(PromptAboveProgressBar(), W, H);

        Assert.Equal(new Rectangle(100, 100, 9, 20), hit?.Rect);
        Assert.Equal(2, hit?.Candidates);
    }

    [Fact]
    public void LeavesAProgressBarCellPickedEarlier()
    {
        var hit = BlockCursor.Find(PromptAboveProgressBar(), W, H, previous: new Rectangle(120, 160, 9, 20), previousColor: BarFill);

        Assert.Equal(new Rectangle(100, 100, 9, 20), hit?.Rect);
    }

    // Measured in herdr on 2026-12-05, on a nearly empty screen: Claude Code's status line with "5시간 한도" (#0087ff) and
    // "7일 한도" (#875fff, two cells) bars over a #303030 track, and "Effort" in the same purple. The cursor colour covered
    // fewer pixels (323) than the purple (433), so the most-seen-colour rule alone picked the 7-day bar.
    const int Hour5 = 0x0087FF, Day7 = 0x875FFF;

    static int[] NearlyEmptyScreenWithLimitBars()
    {
        var px = Canvas();
        Glyphs(px, 10, 20, 6, Fg);
        Fill(px, 100, 20, 8, 18, Fg);              // the cursor after a short prompt
        Fill(px, 40, 120, 8, 18, Hour5);           // 5-hour bar: one cell, then the track
        Fill(px, 48, 120, 120, 18, BarTrack);
        Fill(px, 40, 140, 16, 18, Day7);           // 7-day bar: two cells, then the track
        Fill(px, 56, 140, 112, 18, BarTrack);
        Fill(px, 200, 60, 30, 6, Day7);            // "Effort" pips and other purple text
        Fill(px, 240, 60, 20, 6, Day7);
        return px;
    }

    [Fact]
    public void Scan_MarksProgressBarCellsAndNotTheCursor()
    {
        var found = BlockCursor.Scan(NearlyEmptyScreenWithLimitBars(), W, H);

        Assert.Equal(3, found.Count);
        Assert.Contains(new BlockCandidate(new Rectangle(100, 20, 8, 18), Fg, false), found);
        Assert.Contains(new BlockCandidate(new Rectangle(40, 120, 8, 18), Hour5, true), found);
        Assert.Contains(new BlockCandidate(new Rectangle(40, 140, 16, 18), Day7, true), found);
    }

    [Fact]
    public void Scan_DoesNotMarkACursorBetweenLetters()
    {
        var px = Canvas();
        Glyphs(px, 10, 50, 10, Fg);
        Fill(px, 100, 50, 9, 17, Fg);              // over the 11th letter, more letters follow
        Glyphs(px, 109, 50, 5, Fg);

        Assert.False(Assert.Single(BlockCursor.Scan(px, W, H)).Bar);
    }

    [Fact]
    public void PrefersTheCursorOverABarWhoseColourIsMoreCommon()
    {
        Assert.Equal(new Rectangle(100, 20, 8, 18), BlockCursor.Find(NearlyEmptyScreenWithLimitBars(), W, H)?.Rect);
    }

    [Fact]
    public void FindsWideCursorOverCjkCharacter()
    {
        var px = Canvas();
        Fill(px, 100, 50, 18, 17, Fg);

        Assert.Equal(new Rectangle(100, 50, 18, 17), BlockCursor.Find(px, W, H)?.Rect);
    }

    [Fact]
    public void FindsCursorTouchingTheImageEdge()
    {
        var px = Canvas();
        Fill(px, W - 9, H - 17, 9, 17, Fg);

        Assert.Equal(new Rectangle(W - 9, H - 17, 9, 17), BlockCursor.Find(px, W, H)?.Rect);
    }

    // While a Hangul syllable is being composed, herdr hides the block cursor and underlines the syllable instead:
    // 1 px, 14 px wide, on the second-to-last row of the cell (measured: cell y 769..786, underline y 785).
    static readonly Rectangle LastCursor = new(100, 50, 9, 17);

    [Fact]
    public void Preedit_FindsCompositionUnderlineNearTheLastCursor()
    {
        var px = Canvas();
        Fill(px, 101, 52, 7, 1, Fg);    // glyph strokes of "ㅁ" (short, mid-cell)
        Fill(px, 101, 57, 7, 1, Fg);
        Fill(px, 101, 65, 14, 1, Fg);   // the underline

        Assert.Equal(new Rectangle(101, 50, 14, 17), BlockCursor.FindPreedit(px, W, H, LastCursor));
    }

    [Fact]
    public void Preedit_FollowsTypingToTheNextCells()
    {
        var px = Canvas();
        Fill(px, 133, 65, 14, 2, Fg);   // two syllables later, 2 px thick

        Assert.Equal(new Rectangle(133, 50, 14, 17), BlockCursor.FindPreedit(px, W, H, LastCursor));
    }

    [Fact]
    public void Preedit_IgnoresGlyphStrokesAndFarAwayUnderlines()
    {
        var px = Canvas();
        Fill(px, 101, 57, 7, 1, Fg);     // a short stroke in the right row
        Fill(px, 102, 58, 14, 1, Fg);    // a long stroke, but mid-cell
        Fill(px, 300, 65, 40, 1, Blue);  // a link underline far to the right
        Fill(px, 100, 120, 30, 1, Blue); // a link underline on another row
        Fill(px, 140, 65, 90, 1, Fg);    // a rule much wider than a composition

        Assert.Null(BlockCursor.FindPreedit(px, W, H, LastCursor));
    }

    [Fact]
    public void Preedit_IgnoresSolidAreas()
    {
        // The bottom row of a filled area (e.g. a prompt segment) is not an underline.
        var px = Canvas();
        Fill(px, 101, 55, 14, 11, Blue);

        Assert.Null(BlockCursor.FindPreedit(px, W, H, LastCursor));
    }

    [Fact]
    public void RejectsBufferSmallerThanSize()
    {
        Assert.Throws<ArgumentException>(() => BlockCursor.Find(new int[10], W, H));
    }
}

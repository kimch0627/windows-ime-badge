using System;
using System.Collections.Generic;
using System.Drawing;

namespace ImeBadge;

/// <summary>A block cursor found in a captured window image. <paramref name="Candidates"/> counts every block that qualified.</summary>
public readonly record struct BlockHit(Rectangle Rect, int Color, int Candidates);

/// <summary>
/// One cursor-shaped block in an image. <paramref name="Bar"/>: a column right beside it is filled with one other colour, as with the
/// filled cell of a progress bar and its track, so it is most likely not the cursor.
/// </summary>
public readonly record struct BlockCandidate(Rectangle Rect, int Color, bool Bar);

/// <summary>
/// 화면 이미지에서 터미널의 블록 커서(글자 한 칸 크기의 꽉 찬 사각형)를 찾는다. 커서 위치를 Windows 에 알려 주지 않는 앱
/// (herdr-app: Win32 caret 도, UI Automation 도 없다)의 마지막 수단이다.
/// <para>
/// 커서 색은 글자색과 같은 경우가 많아(herdr graphite 테마는 둘 다 #d2d4d9) 색만으로는 가릴 수 없다. 대신 모양을 본다.
/// 글자는 가는 획이라 한 칸을 꽉 채우지 않고, 커서는 한 칸을 같은 색으로 채운다(그 아래 글자는 배경색으로 뚫려 보인다).
/// </para>
/// <list type="bullet">
/// <item>윗변: 같은 색이 가로로 이어진 구간이고, 그 바로 위 줄은 대부분 다른 색이다.</item>
/// <item>왼쪽·오른쪽 변이 같은 색으로 아래로 이어지는 만큼이 높이다. 아랫변도 대부분 같은 색이고, 그 아래 줄과 양옆 바깥은 대부분 다른 색이다.</item>
/// <item>크기가 글자 한 칸(넓은 글자는 두 칸)답고, 안쪽의 절반 이상이 그 색이며(속이 빈 사각형은 포커스 없는 창의 커서다), 둘레와 충분히 다르다.</item>
/// </list>
/// 바로 옆 세로줄이 다른 한 가지 색으로 채워진 덩어리는 진행 막대의 채운 칸(옆에 막대의 빈 부분이 이어진다. Claude Code 상태줄의
/// 한도·Render 막대)으로 보고 <see cref="BlockCandidate.Bar"/> 로 표시한다. 커서 옆은 배경이거나 가는 글자 획이다.
/// <see cref="Find"/> 는 한 장만 보고 고른다: 막대가 아닌 것 → 화면에 가장 많이 보이는 색(글자색) → 지난번 커서와 같은 색 →
/// 지난번 자리에서 가까운 것 → 화면에서 가장 아래 순서. 여러 장을 이어 보며 깜빡임·움직임으로 고르는 것은 <see cref="CursorTracker"/> 다.
/// 막대(|)·밑줄 모양 커서는 찾지 않는다(글자의 세로획과 가릴 수 없다).
/// </summary>
public static class BlockCursor
{
    public const int MinHeight = 10, MaxHeight = 96, MinWidth = 3;
    /// <summary>폭 ÷ 높이. 고정폭 글꼴 한 칸은 0.45~0.65, 한글·한자 같은 넓은 글자 위의 커서는 그 두 배.</summary>
    const double MinAspect = 0.3, MaxAspect = 1.35;
    /// <summary>사각형 안쪽에서 커서 색이 차지해야 하는 비율.</summary>
    const double MinFill = 0.5;
    /// <summary>사각형 바로 바깥(위·아래·양옆)에서 커서 색과 같아도 되는 비율. 넘으면 더 큰 색 덩어리의 일부다.</summary>
    const double MaxOutsideSame = 0.2;
    /// <summary>아랫변에서 커서 색이어야 하는 비율(아래로 내려오는 글자 획이 아랫변을 조금 뚫을 수 있다).</summary>
    const double MinBottomRow = 0.8;
    /// <summary>둘레 색과의 최소 차이(R·G·B 차이의 합). 배경과 거의 같은 색 덩어리는 커서가 아니다.</summary>
    const int MinContrast = 90;
    /// <summary>옆 세로줄에서 한 가지 색이어야 하는 비율. 넘으면 진행 막대의 채운 칸으로 본다.</summary>
    const double BarSide = 0.8;

    const int Rgb = 0xFFFFFF;

    /// <param name="pixels">위에서 아래로, 한 줄에 <paramref name="width"/> 픽셀(0xAARRGGBB, 알파는 보지 않는다).</param>
    /// <param name="previous">지난번에 찾은 커서(같은 이미지 좌표). 여럿일 때 가까운 것을 고른다.</param>
    /// <param name="previousColor">지난번 커서 색(0xRRGGBB). 여럿일 때 같은 색을 먼저 고른다.</param>
    public static BlockHit? Find(ReadOnlySpan<int> pixels, int width, int height, Rectangle? previous = null, int? previousColor = null)
    {
        var found = Scan(pixels, width, height);
        if (found.Count == 0) return null;

        int? textColor = MostSeenColor(pixels, width * height, found);
        Rectangle best = default;
        int bestColor = 0;
        double bestScore = double.MaxValue;
        foreach (var (rect, color, bar) in found)
        {
            double score = Score(rect, color, previous, previousColor)
                + (textColor is { } tc && tc != color ? 2e9 : 0)
                + (bar ? 4e9 : 0);
            if (score < bestScore) { bestScore = score; best = rect; bestColor = color; }
        }
        return new BlockHit(best, bestColor, found.Count);
    }

    /// <summary>이미지 안의 커서 모양 덩어리를 모두. 위에서 아래, 왼쪽에서 오른쪽 순서.</summary>
    /// <param name="pixels">위에서 아래로, 한 줄에 <paramref name="width"/> 픽셀(0xAARRGGBB, 알파는 보지 않는다).</param>
    public static List<BlockCandidate> Scan(ReadOnlySpan<int> pixels, int width, int height)
    {
        if (width <= 0 || height <= 0 || pixels.Length < (long)width * height)
            throw new ArgumentException("pixel buffer is smaller than width × height", nameof(pixels));

        int maxWidth = (int)(MaxHeight * MaxAspect);
        // 배경색으로 둘러싸인 칸 크기의 구멍(속이 빈 커서·네모 글자 안쪽)도 모양은 같다. 커서는 배경색으로 그리지 않으므로 뺀다.
        int background = DominantColor(pixels, width * height);
        var found = new List<BlockCandidate>();

        for (int y = 0; y + MinHeight <= height; y++)
        {
            int row = y * width;
            int x = 0;
            while (x < width)
            {
                int color = pixels[row + x] & Rgb;
                int x0 = x;
                while (x < width && (pixels[row + x] & Rgb) == color) x++;
                int w = x - x0;
                if (w < MinWidth || w > maxWidth || color == background) continue;
                if (y > 0 && SameInRow(pixels, width, y - 1, x0, w, color) > w * MaxOutsideSame) continue;   // 윗변이 아니다
                if (Block(pixels, width, height, x0, y, w, color) is not { } rect) continue;

                bool bar = FilledColumn(pixels, width, rect.X - 1, rect, background) || FilledColumn(pixels, width, rect.Right, rect, background);
                found.Add(new BlockCandidate(rect, color, bar));
            }
        }
        return found;
    }

    /// <summary>
    /// <paramref name="x"/> 세로줄의 <paramref name="rect"/> 높이만큼이 배경이 아닌 한 가지 색으로 거의 다 채워졌는가.
    /// 진행 막대의 채운 칸 옆에는 막대의 빈 부분(다른 색으로 채운 띠)이 붙는다. 커서 옆은 배경이거나, 글자라면 가는 획과 그 사이 배경이다.
    /// </summary>
    static bool FilledColumn(ReadOnlySpan<int> px, int width, int x, Rectangle rect, int background)
    {
        if (x < 0 || x >= width) return false;
        int color = px[(rect.Y + rect.Height / 2) * width + x] & Rgb;
        if (color == background) return false;
        return SameInColumn(px, width, x, rect.Y, rect.Height, color) >= rect.Height * BarSide;
    }

    /// <summary>후보 색이 둘 이상이면 그중 이미지에 가장 많이 보이는 색(글자색일 가능성이 크다). 하나뿐이면 고를 것이 없어 null.</summary>
    static int? MostSeenColor(ReadOnlySpan<int> px, int length, List<BlockCandidate> found)
    {
        var colors = new List<int>();
        foreach (var (_, color, _) in found) if (!colors.Contains(color)) colors.Add(color);
        if (colors.Count < 2) return null;
        // 후보 색은 몇 개뿐이라 사전보다 배열을 차례로 비교하는 편이 빠르다. 창 전체를 세면 느려(4K 창에서 수십 ms) 표본만 센다.
        // 글자색은 화면의 수천 픽셀이라 20만 표본이면 진행 막대 몇 칸과 충분히 가려진다.
        var palette = colors.ToArray();
        var counts = new long[palette.Length];
        int step = Math.Max(1, length / 200_000) | 1;   // 홀수 간격이라 줄마다 같은 열만 세지 않는다
        for (int i = 0; i < length; i += step)
        {
            int c = px[i] & Rgb;
            for (int k = 0; k < palette.Length; k++) if (palette[k] == c) { counts[k]++; break; }
        }
        int best = 0;
        for (int k = 1; k < palette.Length; k++) if (counts[k] > counts[best]) best = k;
        return palette[best];
    }

    /// <summary>
    /// 한글을 조합하는 동안 herdr 는 블록 커서를 지우고 조합 중인 글자에 밑줄(1~2px)만 긋는다. 연달아 치면 커서가 거의 보이지 않으므로,
    /// 지난번 커서(<paramref name="near"/>)가 있던 줄의 아래쪽에서 그 밑줄을 찾아 조합 중인 글자 자리를 돌려준다(높이는 지난번 커서와 같게).
    /// <list type="bullet">
    /// <item>밑줄은 그 줄 칸의 아래쪽 몇 줄 안에 있다. 글자 획(ㅁ·ㅡ 의 가로획)은 칸 가운데쯤이라 걸리지 않는다.</item>
    /// <item>폭은 칸 높이의 0.6배 이상(짧은 글자 획이 아니다), 4배 이하(가로줄·긴 링크 밑줄이 아니다).</item>
    /// <item>위아래가 다른 색이라 얇다(채운 영역의 아랫변이 아니다). 지난번 커서에서 왼쪽 두 칸~오른쪽 세 칸 안에서 시작한다.</item>
    /// </list>
    /// </summary>
    public static Rectangle? FindPreedit(ReadOnlySpan<int> pixels, int width, int height, Rectangle near)
    {
        if (width <= 0 || height <= 0 || pixels.Length < (long)width * height)
            throw new ArgumentException("pixel buffer is smaller than width × height", nameof(pixels));
        int cell = near.Height;
        if (cell < MinHeight) return null;

        int minW = (int)Math.Ceiling(cell * 0.6), maxW = cell * 4;
        int xFrom = near.Left - 2 * cell, xTo = near.Right + 3 * cell;
        int yFrom = Math.Max(1, near.Bottom - 4), yTo = Math.Min(height - 2, near.Bottom + 1);
        int background = DominantColor(pixels, width * height);
        Rectangle? best = null;
        int bestDistance = int.MaxValue;

        for (int y = yFrom; y <= yTo; y++)
        {
            int row = y * width;
            int x = 0;
            while (x < width)   // 한 줄 전체를 나눠야 밑줄이 찾는 범위 밖까지 이어지는지(긴 줄인지) 안다
            {
                int color = pixels[row + x] & Rgb;
                int x0 = x;
                while (x < width && (pixels[row + x] & Rgb) == color) x++;
                int w = x - x0;
                if (x0 < xFrom || x0 > xTo || w < minW || w > maxW || color == background) continue;
                if (SameInRow(pixels, width, y - 1, x0, w, color) > w * MaxOutsideSame) continue;
                int below = y + 1;
                if (SameInRow(pixels, width, below, x0, w, color) >= w * MinBottomRow) below++;   // 2px 굵기
                if (below < height && SameInRow(pixels, width, below, x0, w, color) > w * MaxOutsideSame) continue;
                if (Distance(color, background) < MinContrast) continue;

                int distance = Math.Abs(x0 - near.Left);
                if (distance < bestDistance) { bestDistance = distance; best = new Rectangle(x0, near.Y, w, near.Height); }
            }
        }
        return best;
    }

    /// <summary>(x0, y) 에서 시작하는 폭 w 의 윗변 아래로 커서다운 사각형이 있으면 그 사각형.</summary>
    static Rectangle? Block(ReadOnlySpan<int> px, int width, int height, int x0, int y, int w, int color)
    {
        int x1 = x0 + w - 1;
        int bottom = y;
        // 커서 안의 글자 획이 한쪽 변에 닿을 수 있다(Geist Mono 의 P 는 오른쪽 변까지 뚫는다). 양쪽 변 중 하나가 이어지거나
        // 그 줄의 절반 이상이 커서 색이면 아직 커서 안이다.
        while (bottom + 1 < height && bottom + 1 - y < MaxHeight)
        {
            int next = (bottom + 1) * width;
            bool edge = (px[next + x0] & Rgb) == color || (px[next + x1] & Rgb) == color;
            if (!edge && SameInRow(px, width, bottom + 1, x0, w, color) < w * MinFill) break;
            bottom++;
        }
        int h = bottom - y + 1;
        if (h < MinHeight || h > MaxHeight) return null;
        double aspect = (double)w / h;
        if (aspect < MinAspect || aspect > MaxAspect) return null;

        if (SameInRow(px, width, bottom, x0, w, color) < w * MinBottomRow) return null;
        if (bottom + 1 < height && SameInRow(px, width, bottom + 1, x0, w, color) > w * MaxOutsideSame) return null;
        if (x0 > 0 && SameInColumn(px, width, x0 - 1, y, h, color) > h * MaxOutsideSame) return null;
        if (x1 + 1 < width && SameInColumn(px, width, x1 + 1, y, h, color) > h * MaxOutsideSame) return null;

        long filled = 0;
        for (int yy = y; yy <= bottom; yy++) filled += SameInRow(px, width, yy, x0, w, color);
        if (filled < (long)w * h * MinFill) return null;

        if (Contrast(px, width, height, x0, y, w, h, color) < MinContrast) return null;
        return new Rectangle(x0, y, w, h);
    }

    /// <summary>사각형 바로 바깥 둘레 픽셀과 커서 색의 차이 평균. 둘레가 이미지 밖이면 그쪽은 빼고 잰다.</summary>
    static double Contrast(ReadOnlySpan<int> px, int width, int height, int x0, int y, int w, int h, int color)
    {
        long sum = 0;
        int n = 0;
        void Add(int p) { sum += Distance(p & Rgb, color); n++; }
        for (int yy = y; yy < y + h; yy++)
        {
            if (x0 > 0) Add(px[yy * width + x0 - 1]);
            if (x0 + w < width) Add(px[yy * width + x0 + w]);
        }
        for (int xx = x0; xx < x0 + w; xx++)
        {
            if (y > 0) Add(px[(y - 1) * width + xx]);
            if (y + h < height) Add(px[(y + h) * width + xx]);
        }
        return n == 0 ? 0 : (double)sum / n;
    }

    /// <summary>가장 많이 보이는 색(배경). 모든 픽셀을 셀 필요는 없어 일정 간격으로 표본을 센다.</summary>
    static int DominantColor(ReadOnlySpan<int> px, int length)
    {
        var counts = new System.Collections.Generic.Dictionary<int, int>();
        int step = Math.Max(1, length / 20_000) | 1;   // 홀수 간격이라 줄마다 같은 열만 세지 않는다
        int best = 0, bestCount = 0;
        for (int i = 0; i < length; i += step)
        {
            int c = px[i] & Rgb;
            counts.TryGetValue(c, out int n);
            counts[c] = ++n;
            if (n > bestCount) { bestCount = n; best = c; }
        }
        return best;
    }

    static int Distance(int a, int b) =>
        Math.Abs(((a >> 16) & 0xFF) - ((b >> 16) & 0xFF)) + Math.Abs(((a >> 8) & 0xFF) - ((b >> 8) & 0xFF)) + Math.Abs((a & 0xFF) - (b & 0xFF));

    static int SameInRow(ReadOnlySpan<int> px, int width, int y, int x0, int w, int color)
    {
        int n = 0, row = y * width;
        for (int x = x0; x < x0 + w; x++) if ((px[row + x] & Rgb) == color) n++;
        return n;
    }

    static int SameInColumn(ReadOnlySpan<int> px, int width, int x, int y0, int h, int color)
    {
        int n = 0;
        for (int y = y0; y < y0 + h; y++) if ((px[y * width + x] & Rgb) == color) n++;
        return n;
    }

    /// <summary>작을수록 좋다. 다른 색은 같은 색 뒤로, 그 안에서는 지난번 자리에서 가까운 순, 기록이 없으면 아래에 있는 순.</summary>
    static double Score(Rectangle rect, int color, Rectangle? previous, int? previousColor)
    {
        double penalty = previousColor is { } pc && pc != color ? 1e9 : 0;
        if (previous is { } p)
        {
            double dx = (rect.X + rect.Width / 2.0) - (p.X + p.Width / 2.0);
            double dy = (rect.Y + rect.Height / 2.0) - (p.Y + p.Height / 2.0);
            return penalty + Math.Sqrt(dx * dx + dy * dy);
        }
        return penalty - (rect.Bottom * 100_000.0 + rect.X);
    }
}

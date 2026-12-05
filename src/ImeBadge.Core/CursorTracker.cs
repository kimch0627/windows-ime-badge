using System;
using System.Collections.Generic;
using System.Drawing;

namespace ImeBadge;

/// <summary>Where <see cref="CursorTracker.Next"/> got its answer.</summary>
public enum CursorSource
{
    /// <summary>The cursor is in this capture.</summary>
    Seen,
    /// <summary>Not in this capture (blinked off, being redrawn); the last place is kept for a moment.</summary>
    Held,
    /// <summary>No answer: nothing found, or several possible cursors and nothing to tell them apart.</summary>
    None,
}

/// <param name="Rect">The cursor, in image coordinates. Null with <see cref="CursorSource.None"/>.</param>
/// <param name="Confirmed">The cursor was seen to blink or move, so this is not a guess from one image.</param>
/// <param name="Why">A short word for the debug log: blink, move, tracked, only, last, held, bars, ambiguous, empty.</param>
public readonly record struct CursorPick(Rectangle? Rect, CursorSource Source, bool Confirmed, string Why);

/// <summary>
/// 연달아 캡처한 이미지의 커서 후보(<see cref="BlockCursor.Scan"/>)를 이어 보며 어느 것이 커서인지 정한다. 창 하나에 하나씩 쓴다.
/// <para>
/// 한 장만으로는 진행 막대의 채운 칸, 프로그램이 찍은 "█" 같은 덩어리와 커서를 늘 가릴 수는 없다. 그러나 커서는
/// <b>깜빡이고</b>(같은 자리에서 사라졌다 다시 나타난다) <b>타자를 치면 옮겨 간다</b>(한 자리에서 사라지고 같은 색·같은 크기로 다른 자리에 나타난다).
/// 막대는 늘 켜져 있고, 길어질 때도 원래 칸은 그대로 둔 채 옆 칸이 더해진다. 그렇게 확인된 커서는 그 색으로 계속 따라간다.
/// </para>
/// <para>
/// 움직임은 사용자가 키를 눌렀을 때만 커서의 증거로 센다(<c>keyMs</c>). 프로그램이 그리는 스피너·애니메이션의 "█" 는 혼자 움직이지만,
/// 커서는 사용자가 글자를 칠 때 옮겨 간다. 그래서 첫 글자를 치자마자 커서가 확인되고, 저절로 움직이는 덩어리는 커서로 확인되지 않는다.
/// </para>
/// 아직 확인되지 않았을 때는 막대가 아닌 후보가 한 가지 색뿐이거나 지난번과 같은 색이 있을 때만 고른다. 색이 다른 후보가 여럿이면
/// 짐작하지 않고 <see cref="CursorSource.None"/> 을 돌려준다(부르는 쪽은 창의 기본 자리에 배지를 둔다). 엉뚱한 칸에 붙는 것보다 낫고,
/// 커서는 1초 안에 깜빡이거나 첫 글자를 치면 움직이므로 곧 확인된다.
/// </summary>
public sealed class CursorTracker
{
    /// <summary>커서가 이 캡처에 없을 때(깜빡여 꺼짐·다시 그리는 중) 마지막 자리를 이만큼 더 쓴다. 깜빡임 반 주기(약 0.5초)보다 길게.</summary>
    public const int HoldMs = 1200;
    /// <summary>깜빡임·움직임을 찾을 때 돌아보는 시간. 깜빡임 한 주기(약 1초)를 넉넉히 담는다.</summary>
    public const int HistoryMs = 3000;
    /// <summary>키를 누른 뒤 화면에 그려지기까지의 여유. 키를 누른 시각이 앞 캡처보다 이만큼 이르더라도 그 캡처 뒤의 입력으로 본다.</summary>
    public const int KeySlackMs = 100;

    readonly List<(long Time, List<BlockCandidate> Items)> _frames = new();
    Size _size;
    (Rectangle Rect, int Color)? _confirmed;
    Rectangle? _last;
    int _lastColor;
    long _lastMs;

    /// <summary>마지막으로 돌려준 커서 자리(이미지 좌표). 없으면 null.</summary>
    public Rectangle? Last => _last;

    /// <summary>이번 캡처의 후보로 커서를 정한다. <paramref name="size"/> 가 바뀌면(창 크기 변경) 좌표가 달라지므로 기록을 버린다.</summary>
    /// <param name="keyMs">
    /// 사용자가 마지막으로 키를 누른 시각(<paramref name="now"/> 와 같은 시계). 움직임은 그 키가 앞 캡처 뒤에 눌렸을 때만 센다.
    /// 누른 적이 없으면 <see cref="long.MinValue"/>. null 이면 키 입력을 알 수 없는 것으로 보고 따지지 않는다.
    /// </param>
    public CursorPick Next(IReadOnlyList<BlockCandidate> candidates, Size size, long now, long? keyMs = null)
    {
        if (size != _size) { Reset(); _size = size; }
        _frames.RemoveAll(f => now - f.Time > HistoryMs);

        var plain = new List<BlockCandidate>();
        foreach (var c in candidates) if (!c.Bar) plain.Add(c);

        string? why = null;
        if (Blinked(plain) is { } blink) { _confirmed = (blink.Rect, blink.Color); why = "blink"; }
        else if (Moved(plain, keyMs) is { } move) { _confirmed = (move.Rect, move.Color); why = "move"; }
        _frames.Add((now, new List<BlockCandidate>(candidates)));

        if (_confirmed is { } confirmed)
        {
            if (Nearest(plain, confirmed.Color, confirmed.Rect) is { } seen)
            {
                _confirmed = (seen.Rect, seen.Color);
                return Pick(seen, now, true, why ?? "tracked");
            }
            if (Held(now) is { } held) return held;
            _confirmed = null;   // 오래 안 보이면(창 내용이 바뀌었다) 처음부터 다시 찾는다
        }

        if (plain.Count == 0)
            return Held(now) ?? new CursorPick(null, CursorSource.None, false, candidates.Count == 0 ? "empty" : "bars");

        if (_last is { } last && Nearest(plain, _lastColor, last) is { } same) return Pick(same, now, false, "last");

        int color = plain[0].Color;
        foreach (var c in plain)
            if (c.Color != color) return Held(now) ?? new CursorPick(null, CursorSource.None, false, "ambiguous");

        // 한 가지 색뿐이면 가장 아래(프롬프트는 보통 쓰는 줄 중 맨 아래), 같은 줄이면 오른쪽.
        var lowest = plain[0];
        foreach (var c in plain)
            if (c.Rect.Bottom > lowest.Rect.Bottom || (c.Rect.Bottom == lowest.Rect.Bottom && c.Rect.X > lowest.Rect.X)) lowest = c;
        return Pick(lowest, now, false, "only");
    }

    /// <summary>블록 커서 대신 조합 중인 글자의 밑줄을 찾았을 때. 그 자리를 마지막 커서 자리로 삼아 계속 따라간다.</summary>
    public void Preedit(Rectangle rect, long now)
    {
        _last = rect;
        _lastMs = now;
    }

    /// <summary>캡처하지 못했을 때(시간 초과 등). 잠깐 전 자리가 있으면 그대로.</summary>
    public CursorPick Hold(long now) => Held(now) ?? new CursorPick(null, CursorSource.None, false, "empty");

    CursorPick? Held(long now) =>
        _last is { } last && now - _lastMs <= HoldMs ? new CursorPick(last, CursorSource.Held, _confirmed is not null, "held") : null;

    CursorPick Pick(BlockCandidate c, long now, bool confirmed, string why)
    {
        _last = c.Rect;
        _lastColor = c.Color;
        _lastMs = now;
        return new CursorPick(c.Rect, CursorSource.Seen, confirmed, why);
    }

    void Reset()
    {
        _frames.Clear();
        _confirmed = null;
        _last = null;
    }

    /// <summary>
    /// 깜빡인 후보: 이번 캡처에 있고, 돌아본 기록에서 있었다가 없어진 적이 있다(있음 → 없음 → 지금 있음).
    /// 막대는 늘 켜져 있어 걸리지 않는다. 여럿이면 지난번 커서와 같은 색인 것, 그것도 여럿이면 고르지 않는다.
    /// </summary>
    BlockCandidate? Blinked(List<BlockCandidate> plain)
    {
        var blinked = new List<BlockCandidate>();
        foreach (var c in plain)
        {
            bool seen = false;
            foreach (var (_, items) in _frames)
            {
                bool here = Contains(items, c);
                if (here) seen = true;
                else if (seen) { blinked.Add(c); break; }
            }
        }
        return One(blinked);
    }

    /// <summary>
    /// 옮겨 간 후보: 이번 캡처에 새로 나타났고, 같은 색·같은 크기 후보가 있던 가장 최근 캡처에서 그 후보는 이번에 사라졌다.
    /// 진행 막대가 길어질 때는 원래 칸이 남아 있어 걸리지 않는다. 여럿이 한꺼번에 움직였으면(화면이 스크롤됐다) 고르지 않는다.
    /// <paramref name="keyMs"/> 가 있으면 그 캡처 뒤에 키를 누른 움직임만 센다(저절로 움직이는 스피너·애니메이션을 뺀다).
    /// </summary>
    BlockCandidate? Moved(List<BlockCandidate> plain, long? keyMs)
    {
        var moved = new List<BlockCandidate>();
        foreach (var c in plain)
        {
            for (int i = _frames.Count - 1; i >= 0; i--)
            {
                var items = _frames[i].Items;
                bool any = false, left = false;
                foreach (var p in items)
                {
                    if (p.Bar || p.Color != c.Color || Math.Abs(p.Rect.Width - c.Rect.Width) > 1 || Math.Abs(p.Rect.Height - c.Rect.Height) > 1) continue;
                    any = true;
                    if (p.Rect != c.Rect && !Contains(plain, p)) left = true;
                }
                if (!any) continue;   // 그 캡처엔 이 색 커서가 없었다(깜빡여 꺼짐). 더 앞을 본다
                bool typed = keyMs is not { } key || key >= _frames[i].Time - KeySlackMs;
                if (!Contains(items, c) && left && typed) moved.Add(c);
                break;
            }
        }
        return moved.Count == 1 ? moved[0] : null;
    }

    BlockCandidate? One(List<BlockCandidate> list)
    {
        if (list.Count == 1) return list[0];
        if (list.Count == 0 || _last is null) return null;
        var sameColor = list.FindAll(c => c.Color == _lastColor);
        return sameColor.Count == 1 ? sameColor[0] : null;
    }

    static bool Contains(List<BlockCandidate> items, BlockCandidate c)
    {
        foreach (var p in items) if (p.Rect == c.Rect && p.Color == c.Color) return true;
        return false;
    }

    /// <summary><paramref name="color"/> 후보 중 <paramref name="near"/> 에서 가장 가까운 것.</summary>
    static BlockCandidate? Nearest(List<BlockCandidate> plain, int color, Rectangle near)
    {
        BlockCandidate? best = null;
        double bestDistance = double.MaxValue;
        foreach (var c in plain)
        {
            if (c.Color != color) continue;
            double dx = c.Rect.X - near.X, dy = c.Rect.Y - near.Y;
            double d = dx * dx + dy * dy;
            if (d < bestDistance) { bestDistance = d; best = c; }
        }
        return best;
    }
}

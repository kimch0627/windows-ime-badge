using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace ImeBadge;

/// <summary>
/// 커서 위치를 Windows 에 전혀 알려 주지 않는 앱(herdr-app: Win32 caret 도, UI Automation 요소도, IME 조합 창 위치도 없다)에서
/// 창을 캡처해 그 안에 그려진 블록 커서를 찾는다(<see cref="BlockCursor"/>). herdr-app 에서 다른 방법으로 커서를 못 찾았을 때 늘 쓴다.
/// <para>
/// 캡처는 <c>PrintWindow(PW_CLIENTONLY | PW_RENDERFULLCONTENT)</c> 로 그 창 자신의 내용만 얻는다. 화면을 그대로 복사하면 위에 떠 있는
/// 우리 배지와 다른 창까지 담겨 커서로 잘못 볼 수 있다. 픽셀은 메모리에서만 보고 저장하지 않는다.
/// PrintWindow 는 대상 창에 그려 달라고 부탁하는 것이라 그 앱이 바쁘면 늦을 수 있어, <see cref="A11yCaret"/> 처럼 작업 스레드에서 하고 잠깐만 기다린다.
/// </para>
/// </summary>
static class ScreenCaret
{
    const int WaitMs = 150;
    const int AbandonAfterMs = 2000;
    const int MaxAbandoned = 2;
    /// <summary>이보다 큰 창은 캡처하지 않는다(8K 두 장 넓이). 메모리와 시간을 아끼려고.</summary>
    const long MaxPixels = 7680L * 4320 * 2;

    static readonly DeadlineWorker<Capture?> Worker = new("ImeBadge caret (screen)", WaitMs, AbandonAfterMs, MaxAbandoned,
        wait: (h, ms) => Native.WaitForSingleObject(h.SafeWaitHandle.DangerousGetHandle(), (uint)ms) == Native.WAIT_OBJECT_0);

    /// <summary>캡처가 이보다 오래 걸리면 디버그 로그에 따로 남긴다. 줄마다 시간을 적으면 같은 줄을 거르지 못해 로그가 폴링마다 쌓인다.</summary>
    const int SlowLogMs = 80;

    /// <summary>
    /// 작업 스레드가 돌려주는 결과. 좌표는 창의 클라이언트 좌표. <paramref name="Preedit"/>: 지난번 커서 근처에서 찾은 조합 중인 글자의 밑줄
    /// (블록 커서가 이번 캡처에 없을 때만 쓴다).
    /// </summary>
    sealed record Capture(List<BlockCandidate> Candidates, Rectangle? Preedit, int Width, int Height, long Ms);

    // 창마다의 커서 기록(깜빡임·움직임으로 커서를 확인한다). 다른 앱에 갔다 돌아와도 확인된 커서를 이어 쓴다. UI 스레드에서만 읽고 쓴다.
    // 창이 움직여도 맞게 화면 좌표는 매번 다시 구한다.
    static readonly Dictionary<IntPtr, CursorTracker> Trackers = new();
    /// <summary>기억하는 창 수의 한도. 넘으면 닫힌 창부터, 그래도 많으면 모두 잊는다.</summary>
    const int MaxTrackers = 16;

    // 키 입력 알아채기(키보드 훅 없이). GetLastInputInfo 는 키보드와 마우스를 가리지 않으므로, 마지막 입력 시각이 바뀌었는데
    // 마우스가 그 자리이고 버튼도 안 눌려 있으면 키를 누른 것으로 본다. 휠만 굴린 것도 섞이지만 그때는 화면 전체가 움직여 커서로 확인되지 않는다.
    static long _seenInput = long.MinValue;
    static Point _seenMouse;
    static long _keyMs = long.MinValue;

    // 캡처 버퍼. 작업 스레드마다 하나(오래 묶여 버려진 스레드가 아직 쓰는 중에 새 스레드가 돌 수 있다). 창 크기가 바뀌면 다시 만든다.
    [ThreadStatic] static int[]? _pixels;

    /// <summary><paramref name="hwnd"/> 창 안의 블록 커서를 화면 좌표로. 못 찾거나 어느 것인지 확신하지 못하면 null.</summary>
    public static Rectangle? Find(IntPtr hwnd, StringBuilder? dump)
    {
        var tracker = TrackerFor(hwnd);
        NoteKeys();
        Rectangle? near = tracker.Last;
        var outcome = Worker.Run(() => Grab(hwnd, near), out var capture);
        long now = Environment.TickCount64;

        if (capture is not null && capture.Ms >= SlowLogMs) Log.Write($"SLOW screen capture {capture.Ms}ms {capture.Width}x{capture.Height}");
        if (outcome != DeadlineWorker<Capture?>.Outcome.Done || capture is null)
        {
            dump?.Append(outcome switch
            {
                DeadlineWorker<Capture?>.Outcome.TimedOut => " screen:timeout",
                DeadlineWorker<Capture?>.Outcome.Busy => " screen:busy",
                _ => " screen:nocapture",
            });
            return Answer(hwnd, tracker.Hold(now), 0, dump);
        }

        var pick = tracker.Next(capture.Candidates, new Size(capture.Width, capture.Height), now, _keyMs);
        // 한글을 조합하는 동안은 블록 커서가 없고 조합 중인 글자에 밑줄만 있다.
        if (pick.Source != CursorSource.Seen && capture.Preedit is { } underline)
        {
            tracker.Preedit(underline, now);
            dump?.Append($" caret:screen-preedit({underline.X},{underline.Y},{underline.Width}x{underline.Height})");
            return ToScreen(hwnd, underline);
        }
        return Answer(hwnd, pick, capture.Candidates.Count, dump);
    }

    static CursorTracker TrackerFor(IntPtr hwnd)
    {
        if (Trackers.TryGetValue(hwnd, out var tracker)) return tracker;
        if (Trackers.Count >= MaxTrackers)
        {
            foreach (var old in new List<IntPtr>(Trackers.Keys))
                if (!Native.IsWindow(old)) Trackers.Remove(old);
            if (Trackers.Count >= MaxTrackers) Trackers.Clear();
        }
        return Trackers[hwnd] = new CursorTracker();
    }

    /// <summary>지난번 뒤에 키를 눌렀으면 그 시각을 <see cref="_keyMs"/> 에 적는다.</summary>
    static void NoteKeys()
    {
        long input = Native.LastInputMs();
        var mouse = System.Windows.Forms.Control.MousePosition;
        // 시각은 두 시계의 차로 구해 1ms 쯤 흔들릴 수 있어 그만큼은 바뀐 것으로 보지 않는다.
        if (input != long.MinValue && (_seenInput == long.MinValue || input > _seenInput + 5))
        {
            if (_seenInput != long.MinValue && mouse == _seenMouse && !Native.IsMouseButtonDown()) _keyMs = input;
            _seenInput = input;
        }
        _seenMouse = mouse;
    }

    static Rectangle? Answer(IntPtr hwnd, CursorPick pick, int candidates, StringBuilder? dump)
    {
        if (pick.Rect is not { } r) { dump?.Append($" screen:none({pick.Why} n={candidates})"); return null; }
        dump?.Append($" caret:screen-{pick.Why}{(pick.Confirmed ? "+" : "")}({r.X},{r.Y},{r.Width}x{r.Height} n={candidates})");
        return ToScreen(hwnd, r);
    }

    static Rectangle? ToScreen(IntPtr hwnd, Rectangle client)
    {
        var origin = new Native.POINT(client.X, client.Y);
        return Native.ClientToScreen(hwnd, ref origin) ? new Rectangle(origin.X, origin.Y, client.Width, client.Height) : null;
    }

    /// <summary>작업 스레드에서 돈다. 창을 캡처해 커서를 찾는다. 캡처하지 못하면 null.</summary>
    static Capture? Grab(IntPtr hwnd, Rectangle? near)
    {
        long t0 = Environment.TickCount64;
        if (!Native.GetClientRect(hwnd, out var rc)) return null;
        int w = rc.Right - rc.Left, h = rc.Bottom - rc.Top;
        if (w < BlockCursor.MinWidth || h < BlockCursor.MinHeight || (long)w * h > MaxPixels) return null;

        IntPtr screen = Native.GetDC(IntPtr.Zero);
        IntPtr mem = Native.CreateCompatibleDC(screen);
        // 위에서 아래로 쌓인 32비트 DIB(biHeight 음수). 픽셀은 0xAARRGGBB 로 읽힌다.
        var bmi = new Native.BITMAPINFOHEADER
        {
            biSize = Marshal.SizeOf<Native.BITMAPINFOHEADER>(), biWidth = w, biHeight = -h, biPlanes = 1, biBitCount = 32,
        };
        IntPtr dib = Native.CreateDIBSection(screen, ref bmi, 0, out IntPtr bits, IntPtr.Zero, 0);
        try
        {
            if (mem == IntPtr.Zero || dib == IntPtr.Zero || bits == IntPtr.Zero) return null;
            IntPtr old = Native.SelectObject(mem, dib);
            bool ok = Native.PrintWindow(hwnd, mem, Native.PW_CLIENTONLY | Native.PW_RENDERFULLCONTENT);
            Native.SelectObject(mem, old);
            if (!ok) return null;

            int n = w * h;
            var pixels = _pixels is { } buffer && buffer.Length == n ? buffer : (_pixels = new int[n]);
            Marshal.Copy(bits, pixels, 0, n);
            var candidates = BlockCursor.Scan(pixels, w, h);
            Rectangle? preedit = near is { } last ? BlockCursor.FindPreedit(pixels, w, h, last) : null;
            return new Capture(candidates, preedit, w, h, Environment.TickCount64 - t0);
        }
        finally
        {
            if (dib != IntPtr.Zero) Native.DeleteObject(dib);
            if (mem != IntPtr.Zero) Native.DeleteDC(mem);
            Native.ReleaseDC(IntPtr.Zero, screen);
        }
    }
}

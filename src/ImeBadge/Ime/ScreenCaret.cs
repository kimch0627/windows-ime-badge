using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace ImeBadge;

/// <summary>
/// 커서 위치를 Windows 에 전혀 알려 주지 않는 앱(herdr-app: Win32 caret 도, UI Automation 요소도, IME 조합 창 위치도 없다)에서
/// 창을 캡처해 그 안에 그려진 블록 커서를 찾는다(<see cref="BlockCursor"/>). 실험 기능 "herdr 커서를 화면에서 찾기" 를 켰을 때만 쓴다.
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
    /// <summary>커서가 깜빡여 꺼져 있거나 화면을 다시 그리는 중이라 못 찾았을 때, 이만큼 지나지 않은 같은 창의 커서는 그대로 쓴다.</summary>
    const int ReuseMs = 1200;
    /// <summary>이보다 큰 창은 캡처하지 않는다(8K 두 장 넓이). 메모리와 시간을 아끼려고.</summary>
    const long MaxPixels = 7680L * 4320 * 2;

    static readonly DeadlineWorker<Capture?> Worker = new("ImeBadge caret (screen)", WaitMs, AbandonAfterMs, MaxAbandoned,
        wait: (h, ms) => Native.WaitForSingleObject(h.SafeWaitHandle.DangerousGetHandle(), (uint)ms) == Native.WAIT_OBJECT_0);

    /// <summary>캡처가 이보다 오래 걸리면 디버그 로그에 따로 남긴다. 줄마다 시간을 적으면 같은 줄을 거르지 못해 로그가 폴링마다 쌓인다.</summary>
    const int SlowLogMs = 80;

    /// <summary>작업 스레드가 돌려주는 결과. 좌표는 창의 클라이언트 좌표. <paramref name="Preedit"/> 면 블록 커서가 아니라 조합 중인 글자의 밑줄로 찾았다.</summary>
    sealed record Capture(BlockHit? Hit, bool Preedit, int Width, int Height, long Ms);

    // 마지막으로 찾은 커서(클라이언트 좌표). UI 스레드에서만 읽고 쓴다. 창이 움직여도 맞게 화면 좌표는 매번 다시 구한다.
    static IntPtr _lastWindow;
    static Rectangle _last;
    static int _lastColor;
    static long _lastMs;

    // 캡처 버퍼. 작업 스레드마다 하나(오래 묶여 버려진 스레드가 아직 쓰는 중에 새 스레드가 돌 수 있다). 창 크기가 바뀌면 다시 만든다.
    [ThreadStatic] static int[]? _pixels;

    /// <summary><paramref name="hwnd"/> 창 안의 블록 커서를 화면 좌표로. 못 찾으면 null.</summary>
    public static Rectangle? Find(IntPtr hwnd, StringBuilder? dump)
    {
        bool same = hwnd == _lastWindow;
        Rectangle? previous = same ? _last : null;
        int? previousColor = same ? _lastColor : null;
        var outcome = Worker.Run(() => Grab(hwnd, previous, previousColor), out var capture);
        long now = Environment.TickCount64;

        if (capture is not null && capture.Ms >= SlowLogMs) Log.Write($"SLOW screen capture {capture.Ms}ms {capture.Width}x{capture.Height}");
        if (outcome == DeadlineWorker<Capture?>.Outcome.Done && capture?.Hit is { } hit)
        {
            dump?.Append($" caret:screen{(capture.Preedit ? "-preedit" : "")}({hit.Rect.X},{hit.Rect.Y},{hit.Rect.Width}x{hit.Rect.Height} n={hit.Candidates})");
            _lastWindow = hwnd; _last = hit.Rect; _lastColor = hit.Color; _lastMs = now;
            return ToScreen(hwnd, hit.Rect);
        }

        dump?.Append(outcome switch
        {
            DeadlineWorker<Capture?>.Outcome.TimedOut => " screen:timeout",
            DeadlineWorker<Capture?>.Outcome.Busy => " screen:busy",
            _ => capture is null ? " screen:nocapture" : $" screen:none({capture.Width}x{capture.Height})",
        });
        if (same && now - _lastMs <= ReuseMs) { dump?.Append(" screen:reuse"); return ToScreen(hwnd, _last); }
        return null;
    }

    static Rectangle? ToScreen(IntPtr hwnd, Rectangle client)
    {
        var origin = new Native.POINT(client.X, client.Y);
        return Native.ClientToScreen(hwnd, ref origin) ? new Rectangle(origin.X, origin.Y, client.Width, client.Height) : null;
    }

    /// <summary>작업 스레드에서 돈다. 창을 캡처해 커서를 찾는다. 캡처하지 못하면 null.</summary>
    static Capture? Grab(IntPtr hwnd, Rectangle? previous, int? previousColor)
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
            var hit = BlockCursor.Find(pixels, w, h, previous, previousColor);
            // 한글을 조합하는 동안은 블록 커서가 없고 조합 중인 글자에 밑줄만 있다. 지난번 커서가 있던 줄에서 그 밑줄을 찾는다.
            bool preedit = false;
            if (hit is null && previous is { } near && BlockCursor.FindPreedit(pixels, w, h, near) is { } underline)
            {
                hit = new BlockHit(underline, previousColor ?? 0, 1);
                preedit = true;
            }
            return new Capture(hit, preedit, w, h, Environment.TickCount64 - t0);
        }
        finally
        {
            if (dib != IntPtr.Zero) Native.DeleteObject(dib);
            if (mem != IntPtr.Zero) Native.DeleteDC(mem);
            Native.ReleaseDC(IntPtr.Zero, screen);
        }
    }
}

using System.Globalization;
using System.Windows;
using System.Windows.Media;
using EmrDemo.Core.Forms;

namespace EmrDemo.Wpf;

/// <summary>
/// 종이·화면형 서식의 장식(표 칸 바탕·테두리, 탭 줄, 로고·Mallampati 그림, 그래프 격자). WinForms판 PaperDrawing과 같은 모양을
/// <see cref="FormDecorations"/>가 그린다. 장식이라 UIA에 보이지 않는다.
/// </summary>
static class PaperDrawing
{
    public static readonly Brush PaperLabel = Hex("#f5f5f3");
    public static readonly Brush PaperLine = Hex("#6b6b6b");
    public static readonly Brush ScreenLabel = Hex("#e8eef7");
    public static readonly Brush ScreenLine = Hex("#c3ccd9");
    public static readonly Brush RequiredText = Hex("#d0021b");
    public static readonly Brush TabFace = Hex("#eceef2");
    public static readonly Brush TabLine = Hex("#9aa6b8");

    static readonly CultureInfo Korean = CultureInfo.GetCultureInfo("ko-KR");

    /// <summary>라벨 칸 글자색: 필수 항목은 빨강(웹 td.req).</summary>
    public static Brush LabelColor(LayoutItem item) => item.Style.HasFlag(CellStyle.Required) ? RequiredText : Brushes.Black;

    public static void Cell(DrawingContext dc, LayoutItem item, Rect r)
    {
        var screen = item.Style.HasFlag(CellStyle.Screen);
        if (item.Style.HasFlag(CellStyle.Label))
        {
            dc.DrawRectangle(screen ? ScreenLabel : PaperLabel, null, r);
        }

        if (!item.Style.HasFlag(CellStyle.NoBorder))
        {
            // 이웃 칸과 테두리 선을 공유한다(웹 border-collapse)
            dc.DrawRectangle(null, new Pen(screen ? ScreenLine : PaperLine, 1), new Rect(r.X + 0.5, r.Y + 0.5, r.Width, r.Height));
        }
    }

    /// <summary>탭 줄의 탭 하나. 열린 탭만 흰 바탕·빨간 굵은 글자다.</summary>
    public static void Tab(DrawingContext dc, LayoutItem item, Rect r)
    {
        var open = item.Control is TabsControl tabs && tabs.Active == item.OptionIndex;
        dc.DrawRectangle(open ? Brushes.White : TabFace, null, r);
        var side = new Pen(open ? TabLine : ScreenLine, 1);
        dc.DrawLine(side, new Point(r.Left + 0.5, r.Bottom), new Point(r.Left + 0.5, r.Top + 0.5));
        dc.DrawLine(side, new Point(r.Left + 0.5, r.Top + 0.5), new Point(r.Right - 0.5, r.Top + 0.5));
        dc.DrawLine(side, new Point(r.Right - 0.5, r.Top + 0.5), new Point(r.Right - 0.5, r.Bottom));
        if (!open)
        {
            dc.DrawLine(new Pen(TabLine, 1), new Point(r.Left, r.Bottom - 0.5), new Point(r.Right, r.Bottom - 0.5));
        }

        Text(dc, item.Text ?? "", r, open ? RequiredText : Brushes.DimGray, open);
    }

    public static void Image(DrawingContext dc, string name, Rect r)
    {
        if (name == "logo")
        {
            Logo(dc, r);
        }
        else if (name.StartsWith("mallampati", StringComparison.Ordinal) && int.TryParse(name["mallampati".Length..], out var grade))
        {
            Mouth(dc, r, Math.Clamp(grade, 1, 4));
        }
    }

    /// <summary>병원 로고는 비식별화한 자리표시 로고(회색 십자 + "예시병원")로 그린다.</summary>
    static void Logo(DrawingContext dc, Rect r)
    {
        var size = Math.Min(r.Height, 24);
        var box = new Rect(r.X, r.Y + (r.Height - size) / 2, size, size);
        dc.DrawRoundedRectangle(Hex("#5b6b80"), null, box, 5, 5);
        var u = size / 24;
        var arm = new Rect(box.X + 10 * u, box.Y + 5 * u, 4 * u, 14 * u);
        dc.DrawRectangle(Brushes.White, null, arm);
        dc.DrawRectangle(Brushes.White, null, new Rect(box.X + 5 * u, box.Y + 10 * u, 14 * u, 4 * u));
        var text = Formatted("예시병원", Hex("#3e4a5a"), bold: true, size: 14.67);
        dc.DrawText(text, new Point(box.Right + 4, r.Y + (r.Height - text.Height) / 2));
    }

    /// <summary>Mallampati 입 모양을 줄인 그림: 입·목구멍·혀(등급이 높을수록 혀가 올라온다).</summary>
    static void Mouth(DrawingContext dc, Rect r, int grade)
    {
        double sx = r.Width / 80, sy = r.Height / 100;
        void Ellipse(string color, double cx, double cy, double rx, double ry) =>
            dc.DrawEllipse(Hex(color), null, new Point(r.X + cx * sx, r.Y + cy * sy), rx * sx, ry * sy);
        Ellipse("#c62f3a", 40, 50, 37, 47);
        Ellipse("#6e1220", 40, 50, 29, 39);
        Ellipse("#d9707f", 40, 34, 21, 14);
        double tongueTop = new[] { 0, 60, 52, 44, 34 }[grade];
        Ellipse("#f2a9b6", 40, (tongueTop + 88) / 2, 25, (88 - tongueTop) / 2);
    }

    /// <summary>활력징후 그래프 격자: 10mmHg 가로선(20마다 진하게), 5분 세로선(15분마다 굵게).</summary>
    public static void Chart(DrawingContext dc, ChartControl chart, Rect r)
    {
        var light = new Pen(Hex("#aaaaaa"), 0.5);
        var dark = new Pen(Hex("#555555"), 0.8);
        var minor = new Pen(Hex("#999999"), 0.5);
        var major = new Pen(Hex("#222222"), 1.4);
        for (var v = chart.Min; v <= chart.Max; v += 10)
        {
            var y = r.Y + ChartY(chart.Min, chart.Max, r.Height, v);
            dc.DrawLine(v % 20 == 0 ? dark : light, new Point(r.X, y), new Point(r.Right, y));
        }

        var cw = r.Width / chart.Columns;
        for (var c = 1; c < chart.Columns; c++)
        {
            var x = r.X + c * cw;
            dc.DrawLine(c % 3 == 0 ? major : minor, new Point(x, r.Y), new Point(x, r.Bottom));
        }
    }

    public static void Legend(DrawingContext dc, LegendControl legend, Rect r)
    {
        string[] keys = ["○ SPONT", "⊘ ASSIST", "⊗ CONTROL", "∧∨ BP", "• PULSE", "× ANESTHESIA", "⊙ OPERATION"];
        var step = (r.Height - 12) / keys.Length;
        for (var i = 0; i < keys.Length; i++)
        {
            var text = Formatted(keys[i], Brushes.Black);
            dc.DrawText(text, new Point(r.X + 3, r.Y + 6 + i * step + (step - text.Height) / 2));
        }

        for (var v = 20; v <= 200; v += 20)
        {
            if (v < legend.Min || v > legend.Max)
            {
                continue;
            }

            var text = Formatted(v.ToString(CultureInfo.InvariantCulture), Brushes.Black);
            dc.DrawText(text, new Point(r.Right - 4 - text.Width, r.Y + ChartY(legend.Min, legend.Max, r.Height, v) - text.Height / 2));
        }
    }

    static double ChartY(int min, int max, double height, int value) => Math.Round((max - value) / (double)(max - min) * height);

    static void Text(DrawingContext dc, string text, Rect r, Brush fore, bool bold)
    {
        var formatted = Formatted(text, fore, bold);
        formatted.MaxTextWidth = Math.Max(1, r.Width - 4);
        formatted.MaxLineCount = 1;
        formatted.Trimming = TextTrimming.CharacterEllipsis;
        formatted.TextAlignment = TextAlignment.Center;
        dc.DrawText(formatted, new Point(r.X + 2, r.Y + (r.Height - formatted.Height) / 2));
    }

    static FormattedText Formatted(string text, Brush fore, bool bold = false, double size = Theme.FontSize) =>
        new(text, Korean, FlowDirection.LeftToRight,
            new Typeface(Theme.Font, FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal),
            size, fore, pixelsPerDip: 1.0);

    static Brush Hex(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }
}

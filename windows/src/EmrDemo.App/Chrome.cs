using System.Drawing.Drawing2D;
using EmrDemo.Core;

namespace EmrDemo.App;

/// <summary>
/// 직접 그리는 장식 컨트롤의 바탕. 글자와 표를 화면에만 그리므로 UIA에는 Pane 하나로만 보인다. 둘레를 조밀하게 채워도
/// UIA 트리가 커지지 않고, 그린 글자가 환자번호 읽기(Text 요소 찾기)에 섞이지 않는다.
/// </summary>
abstract class Painted : Control
{
    protected Painted()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        Font = Theme.Font;
        BackColor = Theme.Face;
    }

    /// <summary>96dpi 기준 길이를 지금 화면 배율의 픽셀로 바꾼다.</summary>
    protected int D(int logical) => LogicalToDeviceUnits(logical);
}

static class Draw
{
    const TextFormatFlags Base = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter
        | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;

    static readonly Color ButtonTop = Color.White;
    static readonly Color ButtonBottom = ColorTranslator.FromHtml("#e1e4ea");
    static readonly Color ButtonLine = ColorTranslator.FromHtml("#9aa3b0");

    public static void Text(Graphics g, string text, Font font, Rectangle r, Color color,
        HorizontalAlignment align = HorizontalAlignment.Left)
    {
        if (r.Width <= 0 || r.Height <= 0 || text.Length == 0)
        {
            return;
        }

        var flags = Base | align switch
        {
            HorizontalAlignment.Center => TextFormatFlags.HorizontalCenter,
            HorizontalAlignment.Right => TextFormatFlags.Right,
            _ => TextFormatFlags.Left,
        };
        TextRenderer.DrawText(g, text, font, r, color, flags);
    }

    public static int Measure(Graphics g, string text, Font font) =>
        TextRenderer.MeasureText(g, text, font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;

    public static void Box(Graphics g, Rectangle r, Color back, Color line)
    {
        if (r.Width <= 0 || r.Height <= 0)
        {
            return;
        }

        using var brush = new SolidBrush(back);
        g.FillRectangle(brush, r);
        using var pen = new Pen(line);
        g.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);
    }

    public static void Fill(Graphics g, Rectangle r, Color back)
    {
        using var brush = new SolidBrush(back);
        g.FillRectangle(brush, r);
    }

    public static void Line(Graphics g, Color color, int x1, int y1, int x2, int y2)
    {
        using var pen = new Pen(color);
        g.DrawLine(pen, x1, y1, x2, y2);
    }

    public static void Gradient(Graphics g, Rectangle r, Color top, Color bottom)
    {
        if (r.Width <= 0 || r.Height <= 0)
        {
            return;
        }

        // 붓의 범위를 한 줄씩 넓혀 위·아래 끝에 반대쪽 색이 한 줄 비치는 것을 막는다.
        using var brush = new LinearGradientBrush(new Rectangle(r.X, r.Y - 1, r.Width, r.Height + 2), top, bottom, 90f);
        g.FillRectangle(brush, r);
    }

    /// <summary>모양만 낸 단추.</summary>
    public static void Button(Graphics g, Rectangle r, string text, Font font, Color? fore = null)
    {
        Gradient(g, r, ButtonTop, ButtonBottom);
        using var pen = new Pen(ButtonLine);
        g.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);
        Text(g, text, font, r, fore ?? Color.Black, HorizontalAlignment.Center);
    }

    /// <summary>모양만 낸 드롭다운·입력 칸.</summary>
    public static void Input(Graphics g, Rectangle r, string text, Font font, bool dropDown)
    {
        Box(g, r, Color.White, Theme.Line);
        var arrow = dropDown ? r.Height : 0;
        Text(g, text, font, new Rectangle(r.X + 3, r.Y, r.Width - 4 - arrow, r.Height), Color.Black);
        if (!dropDown)
        {
            return;
        }

        var box = new Rectangle(r.Right - arrow, r.Y + 1, arrow - 1, r.Height - 2);
        Gradient(g, box, ButtonTop, ButtonBottom);
        var cx = box.X + box.Width / 2;
        var cy = box.Y + box.Height / 2;
        var s = Math.Max(2, r.Height / 6);
        using var brush = new SolidBrush(ColorTranslator.FromHtml("#3c4654"));
        g.FillPolygon(brush, [new Point(cx - s, cy - s / 2), new Point(cx + s + 1, cy - s / 2), new Point(cx, cy + s)]);
    }

    /// <summary>패널 머리줄(제목과 오른쪽 덧말).</summary>
    public static void Caption(Graphics g, Rectangle r, string title, string note = "")
    {
        Gradient(g, r, Theme.CaptionTop, Theme.CaptionBottom);
        using var pen = new Pen(Theme.Line);
        g.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);
        var noteWidth = note.Length > 0 ? Math.Min(r.Width / 2 + 40, Measure(g, note, Theme.Font) + 8) : 0;
        Text(g, title, Theme.Bold, new Rectangle(r.X + 5, r.Y, r.Width - 8 - noteWidth, r.Height), Theme.CaptionText);
        Text(g, note, Theme.Font, new Rectangle(r.Right - noteWidth - 4, r.Y, noteWidth, r.Height), Theme.Muted, HorizontalAlignment.Right);
    }

    public static void Chip(Graphics g, Rectangle r, string text, Color back, Color line, Color fore, Font font)
    {
        var radius = r.Height / 2;
        using var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, radius * 2, r.Height - 1, 90, 180);
        path.AddArc(r.Right - radius * 2 - 1, r.Y, radius * 2, r.Height - 1, 270, 180);
        path.CloseFigure();
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var brush = new SolidBrush(back);
        g.FillPath(brush, path);
        using var pen = new Pen(line);
        g.DrawPath(pen, path);
        g.SmoothingMode = smoothing;
        Text(g, text, font, r, fore, HorizontalAlignment.Center);
    }
}

/// <summary>메뉴 아래 아이콘 도구 모음. 누르면 이름만 알린다(화면은 없다).</summary>
sealed class RibbonBar : Painted
{
    sealed record Item(string Glyph, string Caption, Color Tint);

    static readonly Color Blue = ColorTranslator.FromHtml("#2460a8");
    static readonly Color Teal = ColorTranslator.FromHtml("#0f766e");
    static readonly Color Purple = ColorTranslator.FromHtml("#6b46c1");
    static readonly Color Orange = ColorTranslator.FromHtml("#b7561c");
    static readonly Color Green = ColorTranslator.FromHtml("#2f7d4f");
    static readonly Color Red = ColorTranslator.FromHtml("#c0392b");
    static readonly Color Slate = ColorTranslator.FromHtml("#47505c");

    static readonly Item?[] Items =
    [
        new("", "환자조회", Blue),
        new("", "접수현황", Blue),
        new("", "응급실현황", Red),
        new("", "병상현황", Blue),
        null,
        new("", "진료기록", Teal),
        new("", "처방", Teal),
        new("", "약속처방", Teal),
        new("", "검사결과", Purple),
        new("", "영상조회", Purple),
        new("", "서식", Teal),
        new("", "기록복사", Teal),
        null,
        new("", "협진", Orange),
        new("", "입원결정", Orange),
        new("", "전원", Orange),
        new("", "예약", Green),
        new("", "수납조회", Green),
        new("", "진단서", Green),
        null,
        new("", "간호기록", Slate),
        new("", "투약", Slate),
        new("", "출력", Slate),
        new("", "메시지", Slate),
        new("", "환경설정", Slate),
    ];

    static readonly string[] Weekdays = ["일", "월", "화", "수", "목", "금", "토"];

    readonly List<(Rectangle Bounds, Item Item)> _hits = [];
    Item? _hot;

    public RibbonBar()
    {
        Dock = DockStyle.Top;
        Height = 44;
    }

    public event Action<string>? ItemClicked;

    Rectangle SessionBounds => new(Width - D(292), 0, D(292), Height);

    /// <summary>시계만 다시 그린다.</summary>
    public void Tick() => Invalidate(SessionBounds);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Draw.Gradient(g, ClientRectangle, ColorTranslator.FromHtml("#fbfaf6"), ColorTranslator.FromHtml("#e3e1d8"));
        Draw.Line(g, Theme.Line2, 0, Height - 1, Width, Height - 1);

        _hits.Clear();
        var x = D(4);
        var limit = SessionBounds.Left - D(8);
        foreach (var item in Items)
        {
            if (item is null)
            {
                Draw.Line(g, Theme.Line2, x + D(3), D(6), x + D(3), Height - D(8));
                Draw.Line(g, Color.White, x + D(4), D(6), x + D(4), Height - D(8));
                x += D(8);
                continue;
            }

            var bounds = new Rectangle(x, D(2), D(55), Height - D(4));
            if (bounds.Right > limit)
            {
                break;
            }

            if (item == _hot)
            {
                Draw.Box(g, bounds, Theme.Hot, Theme.HotLine);
            }

            Draw.Text(g, item.Glyph, Theme.Glyph, new Rectangle(bounds.X, bounds.Y, bounds.Width, D(24)), item.Tint,
                HorizontalAlignment.Center);
            Draw.Text(g, item.Caption, Theme.Font, new Rectangle(bounds.X, bounds.Bottom - D(16), bounds.Width, D(15)),
                Color.Black, HorizontalAlignment.Center);
            _hits.Add((bounds, item));
            x += D(55);
        }

        PaintSession(g);
    }

    void PaintSession(Graphics g)
    {
        var area = SessionBounds;
        Draw.Line(g, Theme.Line2, area.X, D(6), area.X, Height - D(8));
        var text = new Rectangle(area.X + D(86), 0, area.Width - D(94), Height);
        Draw.Text(g, $"{Roster.UserDepartment}  {Roster.UserName} (전문의)", Theme.Bold,
            new Rectangle(text.X, D(1), text.Width, D(15)), Theme.CaptionText, HorizontalAlignment.Right);
        Draw.Text(g, "근무 D (07:00~15:00)  ·  내선 5119", Theme.Font,
            new Rectangle(text.X, D(15), text.Width, D(14)), Theme.Muted, HorizontalAlignment.Right);
        var now = DateTime.Now;
        Draw.Text(g, $"{now:yyyy-MM-dd} ({Weekdays[(int)now.DayOfWeek]}) {now:HH:mm:ss}", Theme.Bold,
            new Rectangle(text.X, D(28), text.Width, D(15)), Color.Black, HorizontalAlignment.Right);

        PaintBadge(g, new Rectangle(area.X + D(10), D(4), D(32), D(34)), "", "3", "알림");
        PaintBadge(g, new Rectangle(area.X + D(46), D(4), D(32), D(34)), "", "5", "쪽지");
    }

    void PaintBadge(Graphics g, Rectangle r, string glyph, string count, string caption)
    {
        Draw.Text(g, glyph, Theme.Glyph, new Rectangle(r.X, r.Y, r.Width, D(22)), ColorTranslator.FromHtml("#47505c"),
            HorizontalAlignment.Center);
        Draw.Text(g, caption, Theme.Small, new Rectangle(r.X - D(4), r.Y + D(22), r.Width + D(8), D(13)), Theme.Muted,
            HorizontalAlignment.Center);
        var dot = new Rectangle(r.Right - D(15), r.Y - D(3), D(15), D(13));
        Draw.Chip(g, dot, count, Theme.High, Theme.High, Color.White, Theme.Small);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hot = _hits.FirstOrDefault(h => h.Bounds.Contains(e.Location)).Item;
        if (hot != _hot)
        {
            _hot = hot;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hot is not null)
        {
            _hot = null;
            Invalidate();
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (_hits.FirstOrDefault(h => h.Bounds.Contains(e.Location)).Item is { } item)
        {
            ItemClicked?.Invoke(item.Caption);
        }
    }
}

/// <summary>
/// 환자 정보 띠. "환자 번호" 라벨과 그 값만 진짜 Label(UIA Text)이고 나머지 칸은 그림이다. 입력 모듈과 록스타가
/// "환자 번호" 라벨 옆의 Text를 환자번호로 읽으므로, 이 컨트롤의 Text 자식은 그 둘뿐이어야 한다.
/// </summary>
sealed class PatientBanner : Painted
{
    sealed record Field(string Label, string Value, Color Back);

    const int LabelWidth = 60;
    const int ValueWidth = 98;
    const int Gap = 5;
    const int RowHeight = 19;
    const int RowStep = 21;
    const int Left0 = 5;
    const int Top0 = 4;
    const int Columns = 9;
    const int TallHeight = 72;
    const int ShortHeight = 49;

    /// <summary>칸 아홉 개의 오른쪽에 주의정보를 둘 자리가 있는 폭.</summary>
    const int WideWidth = Left0 + Columns * (LabelWidth + ValueWidth + Gap) + 420;

    readonly Label _noCaption = new()
    {
        Text = "환자 번호",
        TextAlign = ContentAlignment.MiddleCenter,
        BackColor = Theme.Label,
        Font = Theme.Font,
        AutoSize = false,
    };

    readonly Label _no = new()
    {
        TextAlign = ContentAlignment.MiddleLeft,
        BackColor = Theme.Cream,
        Font = Theme.Bold,
        AutoSize = false,
        AutoEllipsis = true,
    };

    Field[][] _rows = [];
    IReadOnlyList<AlertChip> _alerts = [];
    string _footer = "";
    DateTime? _arrived;

    public PatientBanner()
    {
        Dock = DockStyle.Top;
        Height = TallHeight;
        Controls.Add(_noCaption);
        Controls.Add(_no);
    }

    public void Show(PatientProfile profile, string department, string visitDate, ClinicalBackdrop backdrop, DateTime arrived)
    {
        _no.Text = profile.Id;
        var emergency = backdrop.VisitKind == "응급";
        _arrived = emergency && visitDate == DateTime.Today.ToString("yyyy-MM-dd") ? arrived : null;
        var arrivedText = emergency ? $"{visitDate} {arrived:HH:mm}" : $"{visitDate} {9 + Stable.Pick(Stable.Hash(profile.Id), 140, 7):00}:{Stable.Pick(Stable.Hash(profile.Id), 141, 6) * 10:00}";
        var revisit = backdrop.Visits.Skip(1).Any(v => v.Department == department);
        _rows =
        [
            [
                new("환자 번호", "", Theme.Cream),
                new("환자 성명", profile.Name, Theme.Cream),
                new("성별/나이", profile.SexAge, Theme.Cream),
                new("생년월일", profile.BirthDate, Theme.Gray),
                new("진 료 과", department, Color.White),
                new("주 치 의", backdrop.Doctor, Color.White),
                new("내원구분", backdrop.VisitKind, Theme.Gray),
                new("초 / 재진", revisit ? "재진" : "초진", Theme.Gray),
                new("보험유형", profile.Insurance, Theme.Mint),
            ],
            [
                new("내원일시", arrivedText, Theme.Cream),
                new("내원경로", backdrop.Route, Theme.Gray),
                new("구역/병상", backdrop.Location, Color.White),
                new("체류시간", "", Theme.Cream),
                new("혈 액 형", profile.BloodType, Theme.Gray),
                new("키 / 체중", $"{profile.HeightCm}cm / {profile.WeightKg}kg", Theme.Gray),
                new("연 락 처", profile.Phone, Color.White),
                new("주    소", profile.Address, Color.White),
                new("보 호 자", profile.Guardian, Theme.Gray),
            ],
        ];
        _alerts = backdrop.Alerts;
        var last = backdrop.Visits.Count > 1 ? backdrop.Visits[1] : null;
        _footer = (last is null ? "" : $"최근 내원 {last.Date} {last.Department}  ·  ") + $"수진 {backdrop.Visits.Count}회  ·  합성 데이터(교육·시연용)";
        Invalidate();
    }

    /// <summary>체류시간만 다시 그린다.</summary>
    public void Tick()
    {
        if (_arrived is not null)
        {
            Invalidate(new Rectangle(0, D(Top0 + RowStep), Width, D(RowHeight)));
        }
    }

    Rectangle LabelBounds(int row, int column) =>
        new(D(Left0 + column * (LabelWidth + ValueWidth + Gap)), D(Top0 + row * RowStep), D(LabelWidth), D(RowHeight));

    Rectangle ValueBounds(int row, int column)
    {
        var label = LabelBounds(row, column);
        return new Rectangle(label.Right - 1, label.Y, D(ValueWidth), label.Height);
    }

    /// <summary>창이 넓으면 주의정보가 칸 오른쪽으로 올라가 띠가 두 줄이 된다(서식이 보이는 높이를 늘린다).</summary>
    bool Wide => Width >= D(WideWidth);

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        var height = D(Wide ? ShortHeight : TallHeight);
        if (Height != height)
        {
            Height = height;
            Invalidate();
        }
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        _noCaption.Bounds = Rectangle.Inflate(LabelBounds(0, 0), -1, -1);
        var value = Rectangle.Inflate(ValueBounds(0, 0), -1, -1);
        _no.Bounds = new Rectangle(value.X + D(2), value.Y, value.Width - D(2), value.Height);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.Face);
        Draw.Line(g, Theme.Line2, 0, Height - 1, Width, Height - 1);
        for (var row = 0; row < _rows.Length; row++)
        {
            for (var column = 0; column < _rows[row].Length; column++)
            {
                var field = _rows[row][column];
                var label = LabelBounds(row, column);
                var value = ValueBounds(row, column);
                Draw.Box(g, label, Theme.Label, Theme.Line);
                Draw.Box(g, value, field.Back, Theme.Line);
                if (row == 0 && column == 0)
                {
                    continue;
                }

                Draw.Text(g, field.Label, Theme.Font, label, Color.Black, HorizontalAlignment.Center);
                var text = field.Label == "체류시간" ? Stay() : field.Value;
                var bold = field.Label is "환자 성명" or "성별/나이";
                Draw.Text(g, text, bold ? Theme.Bold : Theme.Font, new Rectangle(value.X + D(4), value.Y, value.Width - D(6), value.Height),
                    field.Label == "체류시간" && _arrived is not null ? Theme.High : Color.Black);
            }
        }

        PaintAlerts(g);
    }

    string Stay()
    {
        if (_arrived is not { } arrived)
        {
            return "-";
        }

        var stay = DateTime.Now - arrived;
        return stay < TimeSpan.Zero ? "0시간 00분" : $"{(int)stay.TotalHours}시간 {stay.Minutes:00}분";
    }

    void PaintAlerts(Graphics g)
    {
        var wide = Wide;
        var left = wide ? D(Left0 + Columns * (LabelWidth + ValueWidth + Gap) + 4) : D(Left0);
        var y = wide ? D(Top0) : D(Top0 + 2 * RowStep + 1);
        var height = D(RowHeight);
        var caption = new Rectangle(left, y, D(LabelWidth), height);
        Draw.Box(g, caption, ColorTranslator.FromHtml("#fbe9e7"), Theme.Line);
        Draw.Text(g, "주의정보", Theme.Bold, caption, Theme.High, HorizontalAlignment.Center);
        var x = caption.Right + D(6);
        foreach (var alert in _alerts)
        {
            var (back, line, fore) = alert.Level switch
            {
                "danger" => (ColorTranslator.FromHtml("#fde3e1"), ColorTranslator.FromHtml("#d9534f"), ColorTranslator.FromHtml("#a61b17")),
                "warn" => (ColorTranslator.FromHtml("#fff0d6"), ColorTranslator.FromHtml("#e0962b"), ColorTranslator.FromHtml("#8a5200")),
                "info" => (ColorTranslator.FromHtml("#e2edfb"), ColorTranslator.FromHtml("#7fa8dc"), ColorTranslator.FromHtml("#1d4f91")),
                _ => (ColorTranslator.FromHtml("#eef0f2"), Theme.Line2, Theme.Muted),
            };
            var width = Draw.Measure(g, alert.Text, Theme.Font) + D(18);
            Draw.Chip(g, new Rectangle(x, y + D(1), width, height - D(2)), alert.Text, back, line, fore, Theme.Font);
            x += width + D(5);
        }

        var footer = wide
            ? new Rectangle(left, D(Top0 + RowStep), Width - left - D(8), height)
            : new Rectangle(x + D(10), y, Width - x - D(18), height);
        Draw.Text(g, _footer, Theme.Font, footer, Theme.Muted, HorizontalAlignment.Right);
    }
}

/// <summary>열린 화면 탭 줄(모양만). 마지막 탭이 지금 화면이다.</summary>
sealed class DocTabs : Painted
{
    static readonly string[] Fixed = ["응급실 환자현황", "통합처방", "검사결과 조회", "새록 인터페이스"];

    string _active = "차트 / 슬립";

    public DocTabs()
    {
        Dock = DockStyle.Top;
        Height = 22;
    }

    public void SetActive(string name)
    {
        _active = name;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.Face);
        Draw.Line(g, Theme.Line, 0, Height - 1, Width, Height - 1);
        var x = D(6);
        foreach (var name in Fixed.Append(_active))
        {
            var active = ReferenceEquals(name, _active);
            var width = Draw.Measure(g, name, active ? Theme.Bold : Theme.Font) + D(34);
            var tab = new Rectangle(x, active ? D(2) : D(4), width, Height - (active ? D(2) : D(4)));
            Draw.Box(g, tab, active ? Color.White : Theme.Face2, Theme.Line);
            if (active)
            {
                Draw.Fill(g, new Rectangle(tab.X, tab.Y, tab.Width, D(2)), Theme.Selection);
                Draw.Line(g, Color.White, tab.X + 1, Height - 1, tab.Right - 2, Height - 1);
            }

            Draw.Text(g, name, active ? Theme.Bold : Theme.Font, new Rectangle(tab.X + D(9), tab.Y, width - D(28), tab.Height),
                active ? Theme.CaptionText : Color.Black);
            Draw.Text(g, "", Theme.GlyphSmall, new Rectangle(tab.Right - D(19), tab.Y, D(14), tab.Height), Theme.Muted,
                HorizontalAlignment.Center);
            x += width + D(2);
        }
    }
}

/// <summary>환자 목록 위의 조회 조건(모양만)과 구분 탭, 목록 머리줄.</summary>
sealed class PatientSearch : Painted
{
    public const int PanelHeight = 5 + 3 * 22 + 23 + 19;

    IReadOnlyList<(string Name, int Count)> _groups = [];

    public PatientSearch() => Height = PanelHeight;

    public void SetGroups(IReadOnlyList<(string Name, int Count)> groups)
    {
        _groups = groups;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.Face);
        var today = DateTime.Today.ToString("yyyy-MM-dd");
        var label = D(52);
        var h = D(19);
        var y = D(3);
        Draw.Text(g, "진료일", Theme.Font, new Rectangle(D(2), y, label, h), Color.Black);
        Draw.Input(g, new Rectangle(label, y, D(88), h), today, Theme.Font, dropDown: true);
        Draw.Text(g, "~", Theme.Font, new Rectangle(label + D(88), y, D(12), h), Color.Black, HorizontalAlignment.Center);
        Draw.Input(g, new Rectangle(label + D(100), y, Width - label - D(102), h), today, Theme.Font, dropDown: true);
        y += D(22);
        Draw.Text(g, "진료과", Theme.Font, new Rectangle(D(2), y, label, h), Color.Black);
        Draw.Input(g, new Rectangle(label, y, D(88), h), "전체", Theme.Font, dropDown: true);
        Draw.Text(g, "의사", Theme.Font, new Rectangle(label + D(92), y, D(28), h), Color.Black);
        Draw.Input(g, new Rectangle(label + D(120), y, Width - label - D(122), h), "전체", Theme.Font, dropDown: true);
        y += D(22);
        Draw.Text(g, "환자검색", Theme.Font, new Rectangle(D(2), y, label, h), Color.Black);
        Draw.Input(g, new Rectangle(label, y, Width - label - D(52), h), "", Theme.Font, dropDown: false);
        Draw.Button(g, new Rectangle(Width - D(50), y, D(48), h), "조회", Theme.Font);
        y += D(24);

        var x = 0;
        for (var i = 0; i < _groups.Count; i++)
        {
            var text = $"{_groups[i].Name} {_groups[i].Count}";
            var width = i == _groups.Count - 1 ? Width - x : Draw.Measure(g, text, Theme.Font) + D(14);
            var tab = new Rectangle(x, y, width, D(21));
            Draw.Box(g, tab, i == 0 ? Color.White : Theme.Face2, Theme.Line);
            if (i == 0)
            {
                Draw.Fill(g, new Rectangle(tab.X, tab.Y, tab.Width, D(2)), Theme.Selection);
            }

            Draw.Text(g, text, i == 0 ? Theme.Bold : Theme.Font, tab, i == 0 ? Theme.CaptionText : Color.Black, HorizontalAlignment.Center);
            x += width - 1;
        }

        y += D(21);
        var header = new Rectangle(0, y, Width, Height - y);
        Draw.Box(g, header, Theme.TableHead, Theme.Line);
        PatientColumns.Each(Width - SystemInformation.VerticalScrollBarWidth - 2, D, (column, bounds) =>
        {
            Draw.Text(g, column.Header, Theme.Font, new Rectangle(bounds.X + 1, y, bounds.Width, header.Height), Color.Black,
                HorizontalAlignment.Center);
            if (bounds.Right < Width - 4)
            {
                Draw.Line(g, Theme.Line2, bounds.Right + 1, y + 3, bounds.Right + 1, header.Bottom - 4);
            }
        });
    }
}

/// <summary>환자 목록의 열(머리줄과 줄 그리기가 함께 쓴다). 폭 0은 남는 폭이다.</summary>
static class PatientColumns
{
    public sealed record Column(string Header, int Width, HorizontalAlignment Align);

    public static readonly Column[] All =
    [
        new("No", 20, HorizontalAlignment.Center),
        new("환자명", 48, HorizontalAlignment.Left),
        new("S/A", 38, HorizontalAlignment.Center),
        new("등록번호", 60, HorizontalAlignment.Center),
        new("과", 38, HorizontalAlignment.Center),
        new("상태", 0, HorizontalAlignment.Center),
    ];

    static readonly Dictionary<string, string> Codes = new()
    {
        ["응급의학과"] = "EM", ["안과"] = "OPH", ["소화기내과"] = "GI", ["내과"] = "IM", ["이비인후과"] = "ENT",
        ["정형외과"] = "OS", ["산부인과"] = "OBGY", ["마취통증의학과"] = "ANE",
    };

    public static string Code(string department) => Codes.GetValueOrDefault(department, department);

    public static void Each(int width, Func<int, int> scale, Action<Column, Rectangle> visit)
    {
        var x = 0;
        foreach (var column in All)
        {
            var w = column.Width > 0 ? scale(column.Width) : Math.Max(scale(30), width - x);
            visit(column, new Rectangle(x, 0, w, 0));
            x += w;
        }
    }
}

sealed record TableColumn(string Header, int Width, HorizontalAlignment Align = HorizontalAlignment.Left);

sealed record TableRow(string[] Cells, Color? Fore = null, bool Bold = false, Color? Back = null, int Indent = 0);

/// <summary>머리줄과 표를 그리는 읽기 전용 패널(검사결과·수진이력·복용약 등). 폭 0인 열이 남는 폭을 갖는다.</summary>
sealed class TablePanel : Painted
{
    const int CaptionHeight = 20;
    const int HeaderHeight = 18;
    const int RowHeight = 18;

    string _caption;
    string _note = "";
    readonly TableColumn[] _columns;
    IReadOnlyList<TableRow> _rows = [];
    string _empty = "";

    readonly bool _showHeader;

    public TablePanel(string caption, bool showHeader, params TableColumn[] columns)
    {
        _caption = caption;
        _showHeader = showHeader;
        _columns = columns;
        BackColor = Color.White;
    }

    /// <summary>머리줄과 표 머리, 줄 수에 맞는 높이(96dpi 기준).</summary>
    public static int HeightFor(int rows, bool header = true) => CaptionHeight + (header ? HeaderHeight : 0) + rows * RowHeight + 2;

    public void Load(IReadOnlyList<TableRow> rows, string note = "", string empty = "", string? caption = null)
    {
        _rows = rows;
        _note = note;
        _empty = empty;
        _caption = caption ?? _caption;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Color.White);
        var caption = new Rectangle(0, 0, Width, D(CaptionHeight));
        Draw.Caption(g, caption, _caption, _note);
        var y = caption.Bottom - 1;
        var widths = Widths();
        if (_showHeader)
        {
            var header = new Rectangle(0, y, Width, D(HeaderHeight));
            Draw.Box(g, header, Theme.TableHead, Theme.Line);
            var hx = 0;
            for (var i = 0; i < _columns.Length; i++)
            {
                Draw.Text(g, _columns[i].Header, Theme.Font, new Rectangle(hx + 1, y, widths[i], header.Height), Color.Black,
                    HorizontalAlignment.Center);
                hx += widths[i];
                if (i < _columns.Length - 1)
                {
                    Draw.Line(g, Theme.Line2, hx, y + 1, hx, header.Bottom - 2);
                }
            }

            y = header.Bottom - 1;
        }

        var rowHeight = D(RowHeight);
        var index = 0;
        foreach (var row in _rows)
        {
            if (y + rowHeight > Height)
            {
                break;
            }

            var bounds = new Rectangle(1, y + 1, Width - 2, rowHeight - 1);
            Draw.Fill(g, bounds, row.Back ?? (index % 2 == 1 ? Theme.RowAlt : Color.White));
            var x = 0;
            for (var i = 0; i < _columns.Length && i < row.Cells.Length; i++)
            {
                var indent = i == 0 ? D(row.Indent) : 0;
                var cell = new Rectangle(x + D(4) + indent, y + 1, widths[i] - D(7) - indent, rowHeight - 1);
                Draw.Text(g, row.Cells[i], row.Bold ? Theme.Bold : Theme.Font, cell, row.Fore ?? Color.Black, _columns[i].Align);
                x += widths[i];
                if (_showHeader && i < _columns.Length - 1)
                {
                    Draw.Line(g, Theme.CellLine, x, y + 1, x, y + rowHeight);
                }
            }

            y += rowHeight;
            Draw.Line(g, Theme.CellLine, 1, y, Width - 2, y);
            index++;
        }

        if (_rows.Count == 0 && _empty.Length > 0)
        {
            Draw.Text(g, _empty, Theme.Font, new Rectangle(0, y, Width, Math.Max(0, Math.Min(D(40), Height - y))), Theme.Muted,
                HorizontalAlignment.Center);
        }

        using var pen = new Pen(Theme.Line);
        g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    int[] Widths()
    {
        var widths = _columns.Select(c => D(c.Width)).ToArray();
        var flexible = _columns.Count(c => c.Width == 0);
        var rest = Math.Max(0, Width - widths.Sum());
        for (var i = 0; i < widths.Length; i++)
        {
            if (_columns[i].Width == 0)
            {
                widths[i] = rest / flexible;
            }
        }

        return widths;
    }
}

/// <summary>기록 작성 도구 줄(제목 라벨 오른쪽). 왼쪽 단추들은 모양만이고, 오른쪽에 진짜 단추(초기화·새로고침·저장)를 얹는다.</summary>
sealed class RecordBar : Painted
{
    static readonly string[] Buttons = ["신규", "이전기록", "기록복사", "상용구", "임시저장", "인쇄", "전자서명"];

    readonly FlowLayoutPanel _actions = new()
    {
        Dock = DockStyle.Right,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        WrapContents = false,
        BackColor = Color.Transparent,
        Padding = new Padding(0, 1, 2, 0),
        Margin = Padding.Empty,
    };

    string _status = "";

    public RecordBar(params Control[] actions)
    {
        Height = 26;
        _actions.Controls.AddRange(actions);
        Controls.Add(_actions);
    }

    public void SetStatus(string status)
    {
        _status = status;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Draw.Gradient(g, ClientRectangle, ColorTranslator.FromHtml("#f6f5f0"), Theme.Face2);
        using var pen = new Pen(Theme.Line);
        g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        var x = D(4);
        foreach (var name in Buttons)
        {
            var width = Draw.Measure(g, name, Theme.Font) + D(14);
            if (x + width > _actions.Left - D(4))
            {
                break;
            }

            Draw.Button(g, new Rectangle(x, D(3), width, Height - D(7)), name, Theme.Font);
            x += width + D(3);
        }

        if (_actions.Left - x - D(16) >= Draw.Measure(g, _status, Theme.Font))
        {
            Draw.Text(g, _status, Theme.Font, new Rectangle(x + D(8), 0, _actions.Left - x - D(12), Height), Theme.Muted);
        }
    }
}

/// <summary>처방 표 아래 단추 줄(모양만).</summary>
sealed class OrderBar : Painted
{
    static readonly string[] Buttons = ["약속처방", "묶음처방", "이전처방", "DUR 점검", "처방전달"];

    public OrderBar() => Height = 26;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.Face);
        var x = 0;
        foreach (var name in Buttons)
        {
            var width = Draw.Measure(g, name, Theme.Font) + D(14);
            Draw.Button(g, new Rectangle(x, D(2), width, Height - D(6)), name, Theme.Font);
            x += width + D(3);
        }

        Draw.Text(g, "D/C  ·  PRN  ·  STAT", Theme.Font, new Rectangle(x + D(6), 0, Width - x - D(8), Height - D(2)), Theme.Muted,
            HorizontalAlignment.Right);
    }
}

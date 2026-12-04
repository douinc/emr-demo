using System.Reflection;
using EmrDemo.Core;
using EmrDemo.Core.Forms;

namespace EmrDemo.App;

sealed class MainForm : Form
{
    static readonly GridColumn[] VitalColumns =
    [
        new("측정일", 74, nameof(VitalSign.Date)),
        new("시간", 44, nameof(VitalSign.Time)),
        new("SBP", 38, nameof(VitalSign.Sbp)),
        new("DBP", 38, nameof(VitalSign.Dbp)),
        new("맥박", 38, nameof(VitalSign.Pulse)),
        new("체온", 38, nameof(VitalSign.Temp)),
    ];

    static readonly GridColumn[] DiagnosisColumns =
    [
        new("발행일", 74, nameof(Diagnosis.Date)),
        new("코드", 46, nameof(Diagnosis.Code)),
        new("상병명", 100, nameof(Diagnosis.Name)),
    ];

    static readonly GridColumn[] OrderColumns =
    [
        new("처방명", 210, nameof(Order.Name)),
        new("용량", 50, nameof(Order.Dose)),
        new("횟수", 44, nameof(Order.Frequency)),
        new("일수", 44, nameof(Order.Days)),
        new("용법", 80, nameof(Order.Route)),
    ];

    readonly AppOptions _options;
    readonly bool _elevated;
    readonly EmrStore _store;
    readonly EventLog _log;
    readonly List<Patient> _roster;

    readonly ITextField _chart;
    readonly IFormView _formView;
    TableLayoutPanel _main = null!;
    TableLayoutPanel _chartColumn = null!;
    Control _midColumn = null!;
    readonly ITextField _medicalMemo;
    readonly ITextField _patientMemo;
    readonly IGridField _vitals;
    readonly IGridField _orders;
    readonly StandardGridField _diagnoses;

    readonly ListBox _patientList = new();
    readonly Label _chartTitle = SectionLabel("");
    readonly ToolStripStatusLabel _message = new("준비") { AutoSize = false, Width = 330, TextAlign = ContentAlignment.MiddleLeft };
    readonly ToolStripStatusLabel _savedStatus = new() { Spring = true, TextAlign = ContentAlignment.MiddleRight };

    readonly RibbonBar _ribbon = new();
    readonly PatientBanner _banner = new();
    readonly DocTabs _tabs = new();
    readonly PatientSearch _search = new();
    readonly RecordBar _recordBar;
    readonly TablePanel _records = new("기록지 목록", false, new TableColumn("기록", 0), new TableColumn("상태", 56, HorizontalAlignment.Right));
    readonly TablePanel _labs = new("검사결과 (최근)", true,
        new TableColumn("검사명", 0), new TableColumn("결과", 56, HorizontalAlignment.Right), new TableColumn("판정", 34, HorizontalAlignment.Center),
        new TableColumn("참고치", 92, HorizontalAlignment.Center), new TableColumn("단위", 62));
    readonly TablePanel _visits = new("수진이력", true,
        new TableColumn("내원일", 74, HorizontalAlignment.Center), new TableColumn("구분", 36, HorizontalAlignment.Center),
        new TableColumn("진료과", 84), new TableColumn("주치의", 48, HorizontalAlignment.Center), new TableColumn("진단명", 0));
    readonly TablePanel _meds = new("복용약 · 최근 처방", true,
        new TableColumn("약품명", 0), new TableColumn("용량", 40, HorizontalAlignment.Center), new TableColumn("용법", 118),
        new TableColumn("일수", 34, HorizontalAlignment.Center));
    readonly TablePanel _plans = new("예약 · 협진", true,
        new TableColumn("일자", 74, HorizontalAlignment.Center), new TableColumn("구분", 44, HorizontalAlignment.Center), new TableColumn("내용", 0));
    readonly TablePanel _worklist = new("알림 · 업무", false, new TableColumn("내용", 0), new TableColumn("시각", 44, HorizontalAlignment.Right));
    readonly TablePanel _timeline = new("진료 진행 · 간호기록", true,
        new TableColumn("시각", 44, HorizontalAlignment.Center), new TableColumn("내용", 0), new TableColumn("담당", 62, HorizontalAlignment.Center));
    readonly System.Windows.Forms.Timer _clock = new() { Interval = 1000 };
    readonly DateTime _started = DateTime.Now;
    TableLayoutPanel _right = null!;
    Control _rightExtra = null!;

    Patient _current = new();

    public MainForm(AppOptions options, bool elevated)
    {
        _options = options;
        _elevated = elevated;
        _store = new EmrStore(options.DataDir);
        _log = new EventLog(options.DataDir, options.UiMode, elevated);
        _roster = _store.LoadAll();

        var custom = options.UiMode == UiMode.Custom;
        _chart = custom ? new CustomTextField() : new StandardTextField("chartText", multiline: true);
        _formView = custom ? new CustomFormCanvas() : new StandardFormView();
        _vitals = custom ? new CustomGridField(VitalColumns) : new StandardGridField("vitalGrid", VitalColumns, readOnly: false);
        _orders = custom ? new CustomGridField(OrderColumns) : new StandardGridField("orderGrid", OrderColumns, readOnly: false);
        _medicalMemo = new StandardTextField("medicalMemo", multiline: true);
        _patientMemo = new StandardTextField("patientMemo", multiline: true);
        _diagnoses = new StandardGridField("diagnosisGrid", DiagnosisColumns, readOnly: true);

        Font = Theme.Font;
        BackColor = Theme.Face;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);
        ClientSize = new Size(1540, 960);
        MinimumSize = new Size(1100, 640);
        StartPosition = FormStartPosition.Manual;
        Location = new Point(0, 0);

        _recordBar = new RecordBar(
            ActionButton("resetButton", "초기화", ResetPatient),
            ActionButton("refreshButton", "새로고침", () => SwitchPatient(_current.Id)),
            ActionButton("saveButton", "저장", Save));

        BuildLayout();
        WireFields();

        var first = options.Patient is null ? 0 : _roster.FindIndex(p => p.Id == options.Patient);
        _patientList.SelectedIndex = first >= 0 ? first : throw new ArgumentException($"환자 번호가 없습니다: {options.Patient}");
        _ribbon.ItemClicked += name => _message.Text = $"[{name}] 사용 권한이 없는 화면입니다.";
        var ticks = 0;
        _clock.Tick += (_, _) =>
        {
            _ribbon.Tick();
            if (++ticks % 20 == 0)
            {
                _banner.Tick();
            }
        };
        _clock.Start();
    }

    /// <summary>
    /// 창을 띄우지 않고 화면을 그림 파일로 남긴다(문서용 화면, 모양 확인). 창은 끝까지 보이지 않는다.
    /// </summary>
    public void RenderTo(string path, Size? clientSize, string? patientId)
    {
        _clock.Stop();
        ShowInTaskbar = false;
        if (clientSize is { } size)
        {
            ClientSize = size;
        }

        if (patientId is not null)
        {
            var index = _roster.FindIndex(p => p.Id == patientId);
            _patientList.SelectedIndex = index >= 0 ? index : throw new ArgumentException($"환자 번호가 없습니다: {patientId}");
        }

        // 보이지 않는 창은 자식 컨트롤의 핸들을 만들지 않는다. 숨긴 채로 모두 만들고 배치한다.
        typeof(Control).GetMethod("CreateControl", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(bool)])!
            .Invoke(this, [true]);
        PerformLayout();
        using var bitmap = new Bitmap(Width, Height);
        DrawToBitmap(bitmap, new Rectangle(Point.Empty, Size));
        bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
    }

    void BuildLayout()
    {
        var main = _main = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            Padding = new Padding(2, 3, 2, 1),
            BackColor = Theme.Face,
        };
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LeftWidth));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, MidWidth));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        main.Controls.Add(BuildPatientColumn(), 0, 0);
        main.Controls.Add(BuildChartColumn(), 1, 0);
        _midColumn = BuildMidColumn();
        main.Controls.Add(_midColumn, 2, 0);
        main.Controls.Add(BuildOrderColumn(), 3, 0);

        Controls.Add(main);
        Controls.Add(_tabs);
        Controls.Add(_banner);
        Controls.Add(_ribbon);
        Controls.Add(BuildMenu());
        Controls.Add(BuildStatus());
    }

    const int LeftWidth = 280;
    const int MidWidth = 280;

    static readonly (string Name, string[] Items)[] Menus =
    [
        ("진료환자정보", ["환자 조회", "응급실 환자현황", "외래 진료대기", "재원 환자 조회", "-", "환자 기본정보", "수진이력 조회", "보험·자격 조회"]),
        ("기본기능", ["통합처방", "약속처방 관리", "처방 조회·변경", "-", "진단명 등록", "검사결과 조회", "영상 조회(PACS)", "투약 이력"]),
        ("추가기능", ["협진 의뢰·회신", "입원 결정", "전원 의뢰", "수술 예약", "-", "진단서·소견서", "의뢰·회송"]),
        ("보조기능", ["상용구 관리", "서식 즐겨찾기", "메모", "계산기(BMI·GFR)", "약품 정보(DUR)"]),
        ("Clinical Pathway", ["CP 적용 환자", "CP 등록", "변이 기록"]),
        ("간호업무", ["간호정보조사", "간호기록", "활력징후", "투약 수행", "낙상·욕창 평가"]),
        ("상담업무", ["의료사회복지 의뢰", "영양 상담", "퇴원 계획"]),
        ("진료지원자료조회", ["검사 접수 현황", "판독 조회", "병리 결과", "내시경 결과", "기능검사 결과"]),
        ("통계", ["진료 실적", "응급실 지표", "재실 시간 현황"]),
        ("설정", ["사용자 환경설정", "글꼴·화면 배율", "출력 장치", "비밀번호 변경"]),
        ("도움말", ["사용자 설명서", "원격 지원 요청", "공지사항"]),
    ];

    MenuStrip BuildMenu()
    {
        var menu = new MenuStrip { BackColor = Theme.Face, Font = Theme.Font, Padding = new Padding(2, 0, 0, 0) };
        var file = new ToolStripMenuItem("File");
        file.DropDownItems.Add("프로그램 정보", null, (_, _) => MessageBox.Show(this,
            $"처방관리 Ver. 2.0.0.122\n\n시험·시연용 프로그램입니다. 환자와 기록은 모두 지어낸 합성 데이터입니다.\n\nUI 모드: {_options.UiMode.ToString().ToLowerInvariant()}\n권한: {(_elevated ? "관리자" : "일반")}\n데이터: {_options.DataDir}",
            "프로그램 정보", MessageBoxButtons.OK, MessageBoxIcon.Information));
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add("종료", null, (_, _) => Close());
        menu.Items.Add(file);
        foreach (var (name, items) in Menus)
        {
            var top = new ToolStripMenuItem(name);
            foreach (var item in items)
            {
                top.DropDownItems.Add(item == "-" ? new ToolStripSeparator() : new ToolStripMenuItem(item, null, (_, _) =>
                    _message.Text = $"[{item}] 사용 권한이 없는 화면입니다."));
            }

            menu.Items.Add(top);
        }

        MainMenuStrip = menu;
        return menu;
    }

    Control BuildPatientColumn()
    {
        _patientList.Name = "patientList";
        _patientList.AccessibleName = "patientList";
        _patientList.Dock = DockStyle.Fill;
        _patientList.BorderStyle = BorderStyle.FixedSingle;
        _patientList.IntegralHeight = false;
        _patientList.ItemHeight = LogicalToDeviceUnits(19);
        _patientList.DrawMode = DrawMode.OwnerDrawFixed;
        foreach (var patient in _roster)
        {
            _patientList.Items.Add($"{patient.Id}  {patient.Name}  {patient.Department}");
        }

        _patientList.DrawItem += DrawPatientItem;
        _patientList.SelectedIndexChanged += (_, _) =>
        {
            if (_patientList.SelectedIndex >= 0)
            {
                SwitchPatient(_roster[_patientList.SelectedIndex].Id);
            }
        };

        _search.SetGroups(
        [
            ("전체", _roster.Count),
            ("응급", _roster.Count(p => p.Department == "응급의학과")),
            ("외래", _roster.Count(p => p.Department is not ("응급의학과" or "마취통증의학과"))),
            ("입원", _roster.Count(p => p.Department == "마취통증의학과")),
            ("협진", 2),
        ]);
        return Stack((_search, PatientSearch.PanelHeight), (_patientList, 0), (_records, TablePanel.HeightFor(8, header: false)));
    }

    static readonly string[] States = ["진료대기", "진료중", "검사중", "결과대기", "진료완료", "수납대기"];

    PatientProfile ProfileOf(Patient patient)
    {
        var example = patient.FormId is { } formId ? FormCatalog.Get(formId).Patient : null;
        return Roster.Profile(patient.Id, patient.Name, DateOnly.FromDateTime(DateTime.Today),
            example?.GetValueOrDefault("sex"), example?.GetValueOrDefault("age"));
    }

    void DrawPatientItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0)
        {
            return;
        }

        var selected = (e.State & DrawItemState.Selected) != 0;
        using var back = new SolidBrush(selected ? Theme.Selection : e.Index % 2 == 1 ? Theme.RowAlt : Color.White);
        e.Graphics.FillRectangle(back, e.Bounds);
        var patient = _roster[e.Index];
        var profile = ProfileOf(patient);
        var current = patient.Id == _current.Id;
        var state = current ? "진료중" : States[Stable.Pick(Stable.Hash(patient.Id), 160, States.Length)];
        var fore = selected ? Color.White : Color.Black;
        string[] cells = [(e.Index + 1).ToString(), patient.Name, $"{profile.Sex}/{profile.Age}", patient.Id,
            PatientColumns.Code(patient.Department), state];
        var index = 0;
        PatientColumns.Each(e.Bounds.Width, LogicalToDeviceUnits, (column, bounds) =>
        {
            var cell = new Rectangle(e.Bounds.X + bounds.X + 2, e.Bounds.Y, bounds.Width - 3, e.Bounds.Height - 1);
            var color = selected ? Color.White
                : index == 5 ? state switch { "진료중" => Theme.Good, "검사중" or "결과대기" => Theme.Low, "진료완료" => Theme.Muted, _ => Color.Black }
                : fore;
            Draw.Text(e.Graphics, cells[index], index == 1 ? Theme.Bold : Theme.Font, cell, color, column.Align);
            index++;
        });
        using var line = new Pen(Theme.CellLine);
        e.Graphics.DrawLine(line, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
    }

    Control BuildChartColumn()
    {
        _formView.Control.Dock = DockStyle.Fill;
        // 제목과 기록 단추 줄을 한 줄에 둔다(서식이 보이는 높이를 늘린다). 컨트롤 순서는 단추 줄, 제목, 차트·서식이다:
        // 제목 라벨 바로 다음 형제가 차트·서식이어야 한다(프로브가 그렇게 찾는다).
        _chartColumn = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Margin = new Padding(2, 0, 2, 0),
            BackColor = Theme.Face,
        };
        _chartColumn.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 200));
        _chartColumn.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _chartColumn.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(26)));
        _chartColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _recordBar.Dock = DockStyle.Fill;
        _recordBar.Margin = Padding.Empty;
        _chartTitle.Margin = Padding.Empty;
        _chart.Control.Dock = DockStyle.Fill;
        _chart.Control.Margin = new Padding(0, 2, 0, 0);
        _chartColumn.Controls.Add(_recordBar, 1, 0);
        _chartColumn.Controls.Add(_chartTitle, 0, 0);
        _chartColumn.Controls.Add(_chart.Control, 0, 1);
        _chartColumn.SetColumnSpan(_chart.Control, 2);
        return _chartColumn;
    }

    /// <summary>
    /// 차트와 서식은 같은 칸에 바꿔 끼운다 — 감싸는 패널을 두면 그 패널이 앞 라벨 글자를 UIA 이름으로 얻어
    /// UIA 구조가 달라진다. 제목 라벨 바로 다음 형제가 차트·서식이어야 한다(프로브가 그렇게 찾는다).
    /// </summary>
    void SetFormMode(bool formMode)
    {
        var show = formMode ? _formView.Control : _chart.Control;
        var hide = formMode ? _chart.Control : _formView.Control;
        if (!_chartColumn.Controls.Contains(show))
        {
            _chartColumn.Controls.Remove(hide);
            show.Margin = new Padding(0, 2, 0, 0);
            _chartColumn.Controls.Add(show, 0, 1);
            _chartColumn.SetColumnSpan(show, 2);
        }

        _main.SuspendLayout();
        _midColumn.Visible = !formMode;
        _main.ColumnStyles[2].Width = formMode ? 0 : LogicalToDeviceUnits(MidWidth);
        _main.ColumnStyles[1] = formMode
            ? new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(FormMetrics.LayoutWidth) + SystemInformation.VerticalScrollBarWidth + LogicalToDeviceUnits(10))
            : new ColumnStyle(SizeType.Percent, 55);
        _main.ColumnStyles[3] = new ColumnStyle(SizeType.Percent, formMode ? 100 : 45);
        _main.ResumeLayout();
        FitRightColumn();
    }

    Control BuildMidColumn() => Stack(
        (SectionLabel("VitalSign"), 20),
        (_vitals.Control, GridHeight(Patient.VitalRowCount)),
        (SectionLabel("상병정보"), 20),
        (_diagnoses.Control, 80),
        (SectionLabel("메디칼메모"), 20),
        (_medicalMemo.Control, 70),
        (SectionLabel("환자메모"), 20),
        (_patientMemo.Control, 70),
        (_timeline, 0));

    Control BuildOrderColumn()
    {
        var orders = Stack(
            (SectionLabel("처방  [ Routine Order ]"), 20),
            (_orders.Control, GridHeight(Patient.OrderRowCount)),
            (new OrderBar(), 26),
            (_labs, -56),
            (_visits, -44));
        _rightExtra = Stack(
            (_meds, TablePanel.HeightFor(5)),
            (_plans, TablePanel.HeightFor(4)),
            (_worklist, 0));
        _right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, BackColor = Theme.Face };
        _right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _right.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0));
        _right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _right.Controls.Add(orders, 0, 0);
        _right.Controls.Add(_rightExtra, 1, 0);
        _right.SizeChanged += (_, _) => FitRightColumn();
        return _right;
    }

    /// <summary>오른쪽 칸이 넓으면 둘째 줄(복용약·예약·알림)을 편다.</summary>
    void FitRightColumn()
    {
        var wide = _right.Width >= LogicalToDeviceUnits(720);
        var width = wide ? _right.Width * 46 / 100 : 0;
        if (_rightExtra.Visible != wide || (int)_right.ColumnStyles[1].Width != width)
        {
            _rightExtra.Visible = wide;
            _right.ColumnStyles[1].Width = width;
        }
    }

    static int GridHeight(int rows) => GridMetrics.HeaderHeight + GridMetrics.RowHeight * rows + 8;

    static Button ActionButton(string name, string text, Action action)
    {
        var button = new Button
        {
            Name = name,
            Text = text,
            Size = new Size(62, 23),
            FlatStyle = FlatStyle.System,
            Margin = new Padding(3, 0, 0, 0),
        };
        button.Click += (_, _) => action();
        return button;
    }

    static Label SectionLabel(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft,
        BackColor = Theme.CaptionBottom,
        ForeColor = Theme.CaptionText,
        Font = Theme.Bold,
        BorderStyle = BorderStyle.FixedSingle,
        Padding = new Padding(4, 0, 0, 0),
        Margin = new Padding(0),
    };

    /// <summary>세로로 쌓는다. 높이가 양수면 그 높이, 0이면 남는 높이 전부, 음수면 남는 높이를 그 비율로 나눈다.</summary>
    static TableLayoutPanel Stack(params (Control Control, int Height)[] items)
    {
        var stack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = items.Length,
            Margin = new Padding(2, 0, 2, 0),
            BackColor = Theme.Face,
        };
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < items.Length; i++)
        {
            var (control, height) = items[i];
            stack.RowStyles.Add(height > 0 ? new RowStyle(SizeType.Absolute, height) : new RowStyle(SizeType.Percent, height == 0 ? 100 : -height));
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(0, 0, 0, control is Label || i == items.Length - 1 ? 0 : 3);
            stack.Controls.Add(control, 0, i);
        }

        return stack;
    }

    StatusStrip BuildStatus()
    {
        var status = new StatusStrip { BackColor = Theme.Face2, SizingGrip = false, ShowItemToolTips = true };
        status.Items.Add(_message);
        status.Items.Add(new ToolStripStatusLabel("서버: EMR-AP02 (교육·시연)") { BorderSides = ToolStripStatusLabelBorderSides.Left });
        status.Items.Add(new ToolStripStatusLabel($"사용자: {Roster.UserName} / {Roster.UserDepartment}") { BorderSides = ToolStripStatusLabelBorderSides.Left });
        status.Items.Add(_savedStatus);
        status.Items.Add(new ToolStripStatusLabel($"{_options.UiMode.ToString().ToLowerInvariant()} · {(_elevated ? "관리자" : "일반")}")
        {
            BorderSides = ToolStripStatusLabelBorderSides.Left,
            ToolTipText = $"데이터: {_options.DataDir}",
        });
        return status;
    }

    void WireFields()
    {
        _chart.Committed += value => CommitText(EmrFields.ChartText, value, p => p.ChartText = value);
        _formView.Committed += (key, value) =>
        {
            if (value.Length == 0)
            {
                _current.FormValues.Remove(key);
            }
            else
            {
                _current.FormValues[key] = value;
            }

            _log.FieldCommit(_current.Id, EmrFields.Form(key), value);
        };
        _medicalMemo.Committed += value => CommitText(EmrFields.MedicalMemo, value, p => p.MedicalMemo = value);
        _patientMemo.Committed += value => CommitText(EmrFields.PatientMemo, value, p => p.PatientMemo = value);
        _vitals.CellCommitted += (row, column, value) =>
            CommitCell(_current.Vitals[row], VitalColumns[column], EmrFields.Vital(row, VitalColumns[column].Property), value);
        _orders.CellCommitted += (row, column, value) =>
            CommitCell(_current.Orders[row], OrderColumns[column], EmrFields.Order(row, OrderColumns[column].Property), value);
    }

    void CommitText(string field, string value, Action<Patient> apply)
    {
        apply(_current);
        _log.FieldCommit(_current.Id, field, value);
    }

    void CommitCell(object row, GridColumn column, string field, string value)
    {
        var property = Property(row.GetType(), column.Property);
        if ((string?)property.GetValue(row) == value)
        {
            return;
        }

        property.SetValue(row, value);
        _log.FieldCommit(_current.Id, field, value);
    }

    IEnumerable<ITextField> TextFields => [_chart, _medicalMemo, _patientMemo];
    IEnumerable<IGridField> EditableGrids => [_vitals, _orders];

    void CommitAllPending()
    {
        foreach (var field in TextFields)
        {
            field.CommitPending();
        }

        foreach (var grid in EditableGrids)
        {
            grid.CommitPending();
        }

        if (_current.FormId is not null)
        {
            _formView.CommitPending();
        }
    }

    void SwitchPatient(string id)
    {
        if (_current.Id.Length > 0)
        {
            CommitAllPending();
        }

        ShowPatient(_store.Get(id));
    }

    void ResetPatient()
    {
        CommitAllPending();
        ShowPatient(EmrStore.SeedFor(_current.Id));
        if (string.IsNullOrEmpty(_savedStatus.Text))
        {
            _savedStatus.Text = "초기화됨 (저장 전)";
        }
    }

    void ShowPatient(Patient patient)
    {
        _current = patient;
        _savedStatus.Text = "";
        _message.Text = "준비";
        Text = $"[접속정보 : {Roster.UserName}] 처방관리 Ver. 2.0.0.122 : [ {patient.Name} {patient.Id} ]" + (_elevated ? " (관리자)" : "");
        var form = patient.FormId is { } formId ? FormCatalog.Get(formId) : null;
        _chartTitle.Text = form is not null
            ? $"서식 : {form.Title} - {patient.Name} ({patient.Id})"
            : $"차트 조회 : {patient.Name} ({patient.Id})";
        _chartColumn.ColumnStyles[0].Width = TextRenderer.MeasureText(_chartTitle.Text, _chartTitle.Font).Width + LogicalToDeviceUnits(14);
        ShowBackdrop(patient, form);

        SetFormMode(form is not null);
        if (form is not null)
        {
            var layout = _formView.Show(form, patient.FormValues, form.PatientFields(patient.Id, patient.Name, patient.Department));
            WriteLayout(form.Id, layout);
        }

        _chart.Load(patient.ChartText);
        _medicalMemo.Load(patient.MedicalMemo);
        _patientMemo.Load(patient.PatientMemo);
        _vitals.Load(Rows(patient.Vitals, VitalColumns));
        _orders.Load(Rows(patient.Orders, OrderColumns));
        _diagnoses.Load(Rows(patient.Diagnoses, DiagnosisColumns));
        _patientList.Invalidate();
    }

    /// <summary>환자 정보 띠와 둘레 패널(기록지 목록·검사결과·수진이력·복용약·예약·알림)을 이 환자의 합성 값으로 채운다.</summary>
    void ShowBackdrop(Patient patient, FormDefinition? form)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var profile = ProfileOf(patient);
        var backdrop = ClinicalBackdrop.For(profile, patient.Department, today);
        var seed = Stable.Hash(patient.Id);
        var arrived = _started.AddMinutes(-(6 + Stable.Pick(seed, 150, 26)));
        // 둘레는 언제나 오늘 내원을 그린다(수진이력·기록지 목록과 같다). 저장된 진료 일자는 며칠 전 시드한 날일 수 있다.
        var visitDate = today.ToString("yyyy-MM-dd");
        _banner.Show(profile, patient.Department, visitDate, backdrop, arrived);
        _tabs.SetActive(form is not null ? $"기록작성 - {form.Title}" : "차트 / 슬립");
        _recordBar.SetStatus($"작성자 {Roster.UserName}({Roster.UserDepartment})  ·  작성중  ·  최종 서명 없음");

        var current = form?.Title ?? "외래 경과기록";
        string[] others = backdrop.VisitKind switch
        {
            "응급" => ["응급실간호정보지", "응급실 초진기록", "간호기록", "처방·검사"],
            "입원" => ["입원 초진기록", "마취전 환자평가", "수술기록", "처방·검사"],
            _ => patient.Department == "산부인과" ? ["산전 진찰기록", "초음파 판독", "처방·검사"] : ["외래 경과기록", "처방·검사"],
        };
        var records = new List<TableRow>
        {
            new([$"▾ {backdrop.Visits[0].Date}  {patient.Department} ({backdrop.VisitKind})", ""], Theme.CaptionText, Bold: true),
            new([current, "작성중"], Theme.Good, Bold: true, Back: Theme.Hot, Indent: 14),
        };
        records.AddRange(others.Where(o => o != current).Take(2).Select(o => new TableRow([o, o == "처방·검사" ? "0건" : "완료"], Indent: 14)));
        records.AddRange(backdrop.Visits.Skip(1).Select(v => new TableRow([$"▸ {v.Date}  {v.Department} ({v.Kind})", v.Code], Theme.Muted)));
        _records.Load(records, $"{backdrop.Visits.Count}회 내원");

        _labs.Load(
            backdrop.Labs.Select(l => new TableRow([l.Name, l.Value, l.Flag, l.Reference, l.Unit],
                l.Flag == "H" ? Theme.High : l.Flag == "L" ? Theme.Low : null, Bold: l.Flag.Length > 0)).ToList(),
            $"채혈 {backdrop.LabTakenAt}  ·  금일 결과 없음");
        _visits.Load(
            backdrop.Visits.Select((v, i) => new TableRow([v.Date, v.Kind, v.Department, v.Doctor, v.Code.Length > 0 ? $"{v.Code} {v.Diagnosis}" : v.Diagnosis],
                i == 0 ? Theme.CaptionText : null, Bold: i == 0)).ToList(),
            $"총 {backdrop.Visits.Count}건");
        _meds.Load(backdrop.Meds.Select(m => new TableRow([m.Name, m.Dose, m.Usage, m.Days])).ToList(),
            backdrop.Meds.Count > 0 ? $"처방일 {backdrop.Meds[0].Since}" : "", "복용 중인 약 없음");

        var follow = today.AddDays(7 + Stable.Pick(seed, 170, 21));
        var plans = new List<TableRow>();
        if (backdrop.VisitKind != "응급")
        {
            plans.Add(new([follow.ToString("yyyy-MM-dd"), "외래", $"{patient.Department} {backdrop.Doctor} 재진"]));
        }

        if (profile.Age >= 55)
        {
            plans.Add(new([follow.AddDays(14 + Stable.Pick(seed, 171, 30)).ToString("yyyy-MM-dd"), "외래", "내과 혈압·지질 추적"]));
            plans.Add(new([follow.AddDays(13 + Stable.Pick(seed, 171, 30)).ToString("yyyy-MM-dd"), "검사", "공복 혈액검사(외래 채혈실)"]));
        }

        _plans.Load(plans, "", "예약·협진 없음");

        var measured = TimeOnly.TryParse(patient.Vitals.FirstOrDefault()?.Time, out var at) ? at : new TimeOnly(9, 30);
        _timeline.Load(
        [
            new([measured.AddMinutes(-9).ToString("HH:mm"), "접수 · 자격 확인", "원무과"]),
            new([measured.AddMinutes(-2).ToString("HH:mm"), "진료 전 문진 (통증 NRS, 복용약 확인)", "외래간호"]),
            new([measured.ToString("HH:mm"), "활력징후 측정", "외래간호"]),
            new([measured.AddMinutes(7).ToString("HH:mm"), "진료 시작", backdrop.Doctor], Theme.CaptionText, Bold: true),
            new([measured.AddMinutes(16).ToString("HH:mm"), "처방 입력 · 설명", backdrop.Doctor]),
            new([measured.AddMinutes(19).ToString("HH:mm"), "복약·생활 교육", "외래간호"]),
            new([measured.AddMinutes(24).ToString("HH:mm"), "다음 예약 안내", "외래간호"], Theme.Muted),
        ], visitDate);

        var now = DateTime.Now;
        _worklist.Load(
        [
            new(["미확인 검사결과 3건", now.AddMinutes(-4).ToString("HH:mm")], Theme.High, Bold: true),
            new(["협진 회신 도착: 신경과 (1건)", now.AddMinutes(-11).ToString("HH:mm")]),
            new([$"응급실 재실 14명 · KTAS 1~2 3명", now.AddMinutes(-15).ToString("HH:mm")]),
            new(["영상 판독 완료: Chest PA (2건)", now.AddMinutes(-27).ToString("HH:mm")]),
            new(["구두처방 서명 대기 1건", now.AddMinutes(-42).ToString("HH:mm")]),
            new(["119 수용 요청 응답 완료", now.AddMinutes(-58).ToString("HH:mm")], Theme.Muted),
            new([$"[공지] EMR 정기점검 {today.AddDays(4):MM/dd} 02:00~04:00", "공지"], Theme.Muted),
            new(["[공지] 독감 유행주의보 – 격리 지침 확인", "공지"], Theme.Muted),
        ], $"{Roster.UserName}");
    }

    void WriteLayout(string formId, FormLayoutResult layout)
    {
        try
        {
            FormLayoutFile.Write(_options.DataDir, formId, layout);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _savedStatus.Text = $"좌표 파일 기록 실패: {e.Message}";
        }
    }

    void Save()
    {
        CommitAllPending();
        try
        {
            _store.Save(_current);
            _log.Save(_current);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _savedStatus.Text = $"저장 실패: {e.Message}";
            return;
        }

        _savedStatus.Text = $"저장됨 {DateTime.Now:HH:mm:ss}";
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.S))
        {
            Save();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    static List<string[]> Rows<T>(IEnumerable<T> items, IReadOnlyList<GridColumn> columns) =>
        items.Select(item => columns.Select(c => (string)Property(typeof(T), c.Property).GetValue(item)!).ToArray()).ToList();

    static PropertyInfo Property(Type type, string name) =>
        type.GetProperty(name) ?? throw new InvalidOperationException($"{type.Name}.{name}");
}

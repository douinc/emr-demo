# EmrDemo — Windows EMR 시험 대상 앱

화면 에이전트(창 식별 → 캡처 → UIA/비전 → 입력 → 재캡처 검증)를 실제 벤더 프로그램 없이
시험하기 위한 **가짜 EMR 벤더 프로그램**이다. 화면은 저장소 루트 `index.html`의 처방관리
화면을 축약 재현한다. 설계: [`docs/specs/2026-09-29-windows-emr-target-design.md`](../docs/specs/2026-09-29-windows-emr-target-design.md)

환자·진료기록은 모두 이 앱용으로 새로 쓴 **합성 데이터**다(`src/EmrDemo.Core/Seed/records.json`, 명단은 `src/EmrDemo.Core/Roster.cs`).
환자 이름과 8자리 등록번호도 지어낸 값이다.

이 앱으로 확인되는 것은 에이전트 쪽 파이프라인이다. 실제 벤더 프로그램의 UIA 노출 여부나
보안 솔루션 간섭은 실제 프로그램이 깔린 PC에서 따로 확인해야 한다.

## 실행

Windows 10/11에서 실행한다. [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)(10.0.401 이상)를 설치한다.

```powershell
git clone https://github.com/douinc/emr-demo.git
cd emr-demo\windows

# 바로 실행 (`--` 뒤가 앱 인자)
dotnet run --project src/EmrDemo.App -- --ui=custom

# exe로 만들어 실행
dotnet publish src/EmrDemo.App -c Release -r win-x64 --self-contained false -o out/app
.\out\app\EmrDemo.exe --ui=custom --data-dir=C:\emr-test\run1
```

`out/app` 폴더는 다른 PC로 복사해 실행할 수 있다. 그 PC에는 SDK 대신
[.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)만 있으면 된다.
시험마다 `--data-dir`을 새 폴더로 주면 시드 상태에서 시작하고, 그 폴더의 `events.jsonl`만 보면 된다.

## 실행 모드

| 인자 | 재현 조건 |
|---|---|
| `--ui=standard` (기본) | 차트 기록=`TextBox`, 바이탈·처방=`DataGridView`. UIA AutomationId·ValuePattern·`WM_SETTEXT`가 통한다 |
| `--ui=custom` | 같은 세 영역을 직접 그린 컨트롤로 바꾼다. UIA에는 이름·값·패턴·자식 없는 Pane으로만 보이고(AutomationId는 실행마다 바뀌는 숫자뿐) `WM_GETTEXT`도 비어 있다 |
| `--data-dir=<경로>` | 저장소·로그 위치. 기본 `%LOCALAPPDATA%\EmrDemo` |

메모 두 칸과 상병 그리드는 두 모드 모두 표준 컨트롤이다(한 화면에 두 종류가 섞인 벤더 재현).
`Ctrl+S`는 `저장` 버튼과 같다.

표준 모드 AutomationId: `chartText` `medicalMemo` `patientMemo` `vitalGrid` `orderGrid`
`diagnosisGrid` `patientList` `saveButton` `refreshButton` `resetButton`

## 화면 구성과 환자 번호

화면은 실제 병원 EMR처럼 조밀하게 채운다: 메뉴(하위 항목 포함), 아이콘 도구 모음, 환자 정보 띠(인적 사항·내원 정보·주의정보),
열린 화면 탭, 환자 목록(조회 조건·구분 탭·열), 기록지 목록, 기록 작성 도구 줄, 검사결과·수진이력·복용약·예약·알림 패널.

- 이 둘레는 **직접 그린 장식**이다(`src/EmrDemo.App/Chrome.cs`). UIA에는 패널마다 이름 없는 Pane 하나로만 보이고 글자·표는 보이지 않는다.
  그래서 UIA 트리 크기와 자동화 계약은 전과 같다. 누를 수 있는 것처럼 보이는 메뉴 항목·도구 모음은 상태 표시줄에 안내만 띄운다.
- 환자 정보 띠에서 **`환자 번호` 라벨과 그 값만 진짜 `Label`(UIA Text)** 이다. 자동화가 "환자 번호 라벨 옆의 Text"로 지금 환자를 읽는다.
- 둘레의 값(생년월일·보험·주치의·검사결과·수진이력·복용약 등)은 등록번호에서 만드는 합성 값이다(`Roster.Profile`, `ClinicalBackdrop`).
  저장하지 않고, 같은 등록번호는 언제나 같은 값을 보인다. 날짜는 실행한 날 기준이다. 오늘 내원분의 검사·처방은 만들지 않는다.
- 환자 번호는 8자리 숫자(예: `00824917`), 이름은 지어낸 한글 이름이다. 창 제목은 `[접속정보 : 한지훈] 처방관리 Ver. 2.0.0.122 : [ <이름> <환자 번호> ]`,
  환자 목록 항목의 UIA 이름은 `<환자 번호>  <이름>  <진료과>`(번호 뒤 공백 두 칸)다.
- 전 버전의 번호(`DEMO-01`…)로 저장된 `store.json`은 읽을 때 같은 순번의 새 번호·이름으로 옮긴다(편집 내용 유지).
- 차트 환자 8명은 그날 상병·활력징후 한 줄·처방을 시드로 갖는다. 서식 환자는 처방이 비어 있다.

| 순번 | 환자 번호 | 기록 |
|---|---|---|
| 1~8 | `00731846` `01058273` `00214907` `01362584` `00492615` `00907432` `01275360` `00138529` | 차트 기록(안과·소화기내과·내과·이비인후과·정형외과 등) |
| 9~14 | `01187642` `01204375` `01319058` `01092467` `01246813` `01403926` | 산과 서식 |
| 15~18 | `00573291` `00618450` `00846127` `00359784` | 정형외과·마취 종이 서식 |
| 19~22 | `00427093` `00824917` `00265138` `00190652` | 응급의학과 서식(20번 `00824917` = 응급실 초진기록) |

### 창 없이 화면 그림 남기기

```powershell
dotnet src\EmrDemo.App\bin\Release\net10.0-windows\EmrDemo.dll --render=C:\tmp\emr.png --patient=00824917 --size=1920x1009
```

`--render=<png>`를 주면 창을 띄우지 않고 그 환자 화면을 그림 파일로 남기고 끝낸다(`--patient` 없으면 첫 환자, `--size`는 창 안쪽 크기,
기본 1540x960). 화면 배율과 상관없이 100% 크기로 그린다. 문서용 화면과 모양 확인에 쓴다. 오류는 창 대신 `<png>.error.txt`에 남긴다.

## 구조화 서식지

환자 목록의 9~14번은 산과 서식 기록이다(Labor record Ⅱ, 수술기록 C/sec, 산전초음파 1st·
2nd&3rd, Fetal echocardiography, Fetal Neurosonography). 15~18번은 정형외과·마취 종이 서식
기록이다(초진기록지, 마취전 환자평가, 마취기록지, 회복실 기록지). 19~22번은 응급의학과 서식 기록이다(응급실간호정보지,
응급실 초진기록, 퇴원요약지, 응급환자진료의뢰서). 환자 번호는 위 표를 본다. 고르면 차트 칸 자리에 서식이 뜨고 중간 열이 숨는다.
서식 정의는 루트의 `ob-forms*.js`·`paper-forms.js`·`surgery-forms-data.js`·`er-forms-data.js`에서 `node windows/tools/export-ob-forms.mjs`로 만든
`src/EmrDemo.Core/Seed/forms.json`이다. 구조만 가져오고 예시 값은 버려 **모든 서식이 빈 상태로 시작**한다.

종이 서식은 칸을 병합한 표(`table`)로 짠다. 라벨 칸·입력 칸 테두리, Mallampati 그림, 병원 로고(비식별화한
"예시병원" 자리표시), 마취기록지 활력징후 그래프 격자는 두 모드 모두 직접 그린 장식이다(그래프는 빈 격자만 보이고
입력은 받지 않는다). standard 모드에서 라벨 칸 글자와 머리글 환자 칸(등록번호·이름·성별/나이·진료과)은 `Label`이라
UIA Text로 읽힌다. 환자 칸은 입력이 아니어서 저장 값이 없고, 성별·나이는 서식 정의의 예시 값(`patient`)이다. 명단(`Roster`)의
성별·나이는 이 값과 같게 맞춰 둔다(환자 정보 띠와 서식 머리글이 같은 값을 보인다).

응급의학과 서식도 같은 표(`table`)로 짜고 몇 가지를 더 쓴다.

- 화면형 서식(`look: "screen"`, 응급실간호정보지·응급실 초진기록): 처방 화면처럼 라벨 칸이 연한 파란색이다.
- 필수 항목 라벨(칸 클래스 `req`): 빨간 글자.
- 탭 줄(`tabs`): 모양만 그린 장식이다. 첫 탭이 열린 탭이고 다른 탭은 열리지 않는다(내용도 없다). UIA에 보이지 않는다.
- 종이 서식 안의 행 추가 표(`grid` 블록): 산과 서식의 표와 같다(`DataGridView`, 키 `<서식id>.b<블록>`).
- 칸보다 넓은 드롭다운은 칸 폭으로 줄인다.

WPF판도 표 라벨 칸·큰 제목·머리글 환자 칸을 `TextBlock`(UIA Text)으로 놓고, 칸 바탕·테두리·탭 줄·로고·Mallampati 그림·그래프 격자를
장식으로 그린다(전에는 WPF판 종이 서식에 라벨 칸 글자와 환자 칸이 보이지 않았다).

| 스키마 | standard | custom | 저장 값 |
|---|---|---|---|
| text(읽기 전용 포함)·textarea | `TextBox` | 직접 그림 | 문자열 |
| date | `DateTimePicker`(체크 해제 = 빈 값, 날짜 글자를 감춤) | 한 줄 입력 `YYYY-MM-DD`(형식이 틀리면 되돌림) | `yyyy-MM-dd` 또는 없음 |
| select | `ComboBox`(첫 항목 빈 값) | 캔버스 안에 그린 목록 | 선택지 |
| radio | `RadioButton` | 직접 그림 | 선택지 |
| check | `CheckBox` | 직접 그림 | 선택지를 스키마 순서로 `|`로 이음 |
| grid | `DataGridView`(첫 열은 행 번호) | 직접 그린 셀 | 셀별 `<키>[행][열]` |

- 값은 저장 스냅샷의 `patient.formValues`(키 → 문자열)에 들어가고, `field_commit`의 field는 `form.<키>`다.
  체크·라디오·드롭다운은 바뀌는 즉시, 텍스트·날짜·셀은 기존 규칙대로 기록한다.
- 키는 `<서식id>.b<블록 번호>.<항목 번호>`(파생 입력은 `.other`·`.tail`·`.<선택지>.<번호>`, 작성일은
  `<서식id>.writtenOn`). 종이 서식 표 안 입력은 `<서식id>.b<블록>.r<행>c<칸 순번>.<항목>`이고, 칸 안 묶음(줄·세로·가로)은
  `.<번호>`를 더 붙인다(예: `preanes.b2.r12c0.0.1.0`). standard 모드 AutomationId는 키이고, 라디오·체크 선택지는 `<키>#<선택지 번호>`다.
- standard `DateTimePicker`는 UIA에서 ComboBox(Value·Toggle·ExpandCollapse)로 보인다. 빈 날짜(체크 해제)는
  화면에 날짜를 감추고 UIA Value가 공백 한 칸(`" "`)이다. 날짜를 넣으려면 Toggle로 체크한 뒤 값을 바꾼다.
- custom 모드는 서식 전체가 컨트롤 하나다. 클릭으로 요소를 고르고 `Tab`/`Shift+Tab`으로 이동, 체크·라디오는
  클릭 또는 `Space`(그룹 안은 화살표), 드롭다운은 클릭·`Space`로 열어 항목 클릭 또는 `↑↓`+`Enter`, `Esc`로
  닫는다. 휠로 세로, `Shift`+휠로 가로 스크롤(스크롤 막대는 표시만 하고 끌 수 없다).
- Tab 정지점은 두 모드가 다르다: standard는 라디오·체크 선택지마다, custom은 선택지 그룹마다 하나다.
  "Tab을 N번" 같은 절차는 모드마다 다른 칸에 닿는다.
- 두 모드는 같은 배치 좌표를 쓴다(Core `FormLayout`, 배치 폭 860px 고정). 서식을 띄울 때마다 데이터
  디렉터리에 **정답 좌표** `layout-<서식id>.json`(입력 요소별 키·종류·선택지·사각형, 서식 콘텐츠 좌표·스크롤 0
  기준)을 쓴다. 비전 에이전트 채점과 프로브 클릭에 쓰며, 에이전트 입력으로 주면 안 된다. 이 파일과
  `events.jsonl`은 정답이므로, 시험하는 에이전트가 데이터 디렉터리를 읽을 수 없게 둔다.

## 동작 규칙

- `저장`: 현재 환자를 `store.json`에 쓰고 `events.jsonl`에 `save` 스냅샷을 남긴다.
- 환자 전환·`새로고침`: 저장소에서 다시 읽는다. **저장하지 않은 편집은 버려진다.**
- `초기화`: 현재 환자를 처음 시드 값으로 화면에만 되돌린다(저장 전까지 저장소는 그대로).
- custom 모드 편집: 클릭한 위치에 커서, 문자 입력(IME 조합 완료 문자), `Backspace`·`Delete`,
  화살표·`Home`·`End`(`Shift`로 선택, `Home`·`End`는 표시 줄이 아니라 문단 단위), `Ctrl+A/C/X/V`.
  그리드는 셀을 고르면 내용 전체가 선택된 편집 상태가 되어 입력하면 교체되고, `Enter`·`Tab`·
  `↑↓`·다른 셀 클릭·포커스 이탈 때 확정, `Esc`로 취소한다. 첫·마지막 셀에서 `Tab`은 그리드를 벗어난다.
- 저장 실패(파일 잠김·권한)는 상태 표시줄에 `저장 실패: …`로 보이고, 저장소를 읽을 수 없으면 시작 시
  오류 창을 띄우고 종료한다(종료 코드 3).

## 정답 로그 (`events.jsonl`)

에이전트가 넣으려던 값과 비교해 정확도를 채점하고, 시각으로 레이턴시를 잰다.

```json
{"ts":"2026-09-29T03:12:45.123Z","uiMode":"custom","elevated":false,"type":"save","patientId":"00731846","patient":{...}}
{"ts":"2026-09-29T03:12:44.870Z","uiMode":"standard","elevated":false,"type":"field_commit","patientId":"00731846","field":"orders[0].name","value":"..."}
```

- `field`: `chartText` `medicalMemo` `patientMemo` `vitals[i].<date|time|sbp|dbp|pulse|temp>`
  `orders[i].<name|dose|frequency|days|route>`
- `field_commit`: 포커스를 잃을 때 값이 바뀌었으면 기록한다. `TextBox`가 포커스 없이 바뀌면
  (`WM_SETTEXT`·UIA SetValue) 즉시, 그리드는 셀 값이 확정될 때 기록한다. 저장 직전에도
  미기록 변경을 먼저 기록한다.

## 빌드

.NET SDK 10.0.401 이상(`global.json`). 코드는 macOS에서도 빌드·테스트할 수 있지만 실행은
Windows에서만 된다.

```powershell
cd windows
dotnet test --solution EmrDemo.slnx
dotnet publish src/EmrDemo.App -c Release -r win-x64 --self-contained false -o out/app
dotnet publish src/EmrDemo.App -c Release -r win-x64 --self-contained false -p:RequireAdmin=true -o out/app-admin
```

`out/app-admin/EmrDemo.exe`는 `requireAdministrator` manifest가 들어간 빌드다. 실행하면 UAC
확인 창이 뜨고 창 제목 끝에 `(관리자)`가 붙는다. 일반 권한 에이전트에서 이 창으로 보낸
`SendInput`·`WM_SETTEXT`·UIA 쓰기가 UIPI로 막히는지 확인하는 용도다. 관리자 계정으로
로그인했더라도 UAC가 켜져 있으면 일반 실행 프로세스는 일반 권한이다.

`tests/EmrDemo.Wpf.Tests`는 Windows에서만 돈다(net10.0-windows).

## WPF판 (EmrDemoWpf)

`src/EmrDemo.Wpf`는 같은 화면·데이터를 표준 WPF 컨트롤로 만든 판이다. BESTCare 2.0 같은 WPF EMR의
UIA 구조에서 에이전트를 시험하려는 용도다. 설계: [`docs/specs/2026-10-08-windows-wpf-target-design.md`](../docs/specs/2026-10-08-windows-wpf-target-design.md)

```powershell
cd windows
dotnet run --project src/EmrDemo.Wpf -- --data-dir=C:\emr-test\wpf1
dotnet publish src/EmrDemo.Wpf -c Release -r win-x64 --self-contained false -o out/app-wpf
dotnet publish src/EmrDemo.Wpf -c Release -r win-x64 --self-contained false -p:RequireAdmin=true -o out/app-wpf-admin
.\out\app-wpf\EmrDemoWpf.exe --data-dir=C:\emr-test\wpf1
```

- 실행 파일·프로세스 이름은 `EmrDemoWpf`다. 기본 데이터 디렉터리는 `%LOCALAPPDATA%\EmrDemoWpf`다.
- standard 모드만 있다. `--ui=custom`은 오류 창을 띄우고 종료 코드 2로 끝난다.
- 창 제목, 환자·서식, 저장·새로고침·초기화, `store.json`·`events.jsonl`·`layout-<서식id>.json`은 WinForms판과 같다.
  AutomationId도 같다(서식 키, `<키>#<선택지 번호>`, `patientList`·`chartText` 등).
- 날짜는 OS 언어와 상관없이 `yyyy-MM-dd`로 보이고 읽는다. 앱이 ko-KR 문화권을 복제해 짧은 날짜 형식만 바꿔 쓴다.
  .NET 10의 ICU ko-KR 기본값은 `yyyy. M. d.`다.
- 배치 좌표는 같은 규칙(`FormLayout`, 폭 860px)이지만 글자 폭을 WPF로 재므로 WinForms판과 몇 px 다를 수 있다.
  정답 좌표는 각 앱이 쓴 `layout-<서식id>.json`을 본다.

WinForms판과 UIA가 다른 점:

- 창 핸들(HWND)은 주 창과 팝업(메뉴·드롭다운·달력)에만 있다. 칸마다 창이 아니어서 `WM_SETTEXT`·`CB_*`
  메시지·창 스타일 읽기가 통하지 않는다. UIA 패턴만 쓸 수 있다.
- `Grid`·`Canvas`·`StackPanel`·`Border` 같은 배치 요소는 UIA 트리에 없다. 서식 칸의 UIA 부모는 서식 전체를 감싼
  `ScrollViewer`(Pane)다. 메뉴 막대는 `MenuBar`가 아니라 `Menu`다.
- 서식 컨트롤:

  | 스키마 | WPF 컨트롤 | 비고 |
  |---|---|---|
  | text·textarea | `TextBox` | ValuePattern. 포커스 없이 값이 바뀌면 바로, 아니면 포커스를 잃을 때 기록 |
  | date | `DatePicker` | 빈 값 = 날짜 없음. 안에 `DatePickerTextBox`(Edit)와 달력 단추가 있다. 친 글자는 포커스를 잃거나 Enter를 칠 때 날짜가 되고 그때 기록 |
  | select | `ComboBox`(편집 불가, 첫 항목 빈 값) | 선택이 바뀌는 즉시 기록 |
  | radio | `RadioButton`(GroupName = 키) | SelectionItem. 고르는 즉시 기록 |
  | check | `CheckBox` | Toggle. 바뀌는 즉시 기록 |
  | grid | `DataGrid`(첫 열은 읽기 전용 행 번호) | Grid·Table. 셀 값이 바뀌면(편집 확정·UIA 셀 SetValue) 기록 |

원격 UI 테스트 VM에서 본 것(2026-10-08, emr-form-pilot 실측):

- 다녀온 서식 페이지는 접어(`Collapsed`) 둔다. WPF는 접은 요소도 UIA 트리에 남긴다. 그래서 서식을 여러 개
  다녀오면 트리가 커진다. 6종을 다녀온 뒤 창 전체는 3,670개였다. 접은 페이지는 크기가 0이고 `IsOffscreen`이다.
  숨긴 부모 안의 요소는 숨기기 전 크기를 그대로 알린다. 숨은 서식을 화면의 서식으로 잘못 고르지 않는지 시험할 때 쓴다.
- 큰 하위 트리를 캐시 요청 한 번으로 받아도 잘리지 않았다. 창 전체 3,670개를 한 번에 받았다. WinForms판은 약 530개에서 잘린다.
- `ComboBox`(편집 불가)
  - 값 패턴이 없다. 고른 값은 선택 패턴으로 읽는다.
  - 닫힌 목록의 항목은 UIA 자식으로 나오지 않는다. 항목 컨테이너 패턴으로는 훑을 수 있다.
  - 한 번도 펼치지 않은 목록의 항목은 고르면 `ElementNotAvailable`로 실패한다. 항목을 실현하면 목록이 펼쳐진 채 남는다.
- `DatePicker`
  - UIA 종류는 `Custom`, 클래스는 `DatePicker`다.
  - UIA 값은 날짜와 시각(`2026-09-16 오전 12:00:00`)이고, 화면의 날짜는 안쪽 `PART_TextBox` 값이다.
  - UIA 값 쓰기로 날짜를 넣고 지울 수 있다. 읽지 못하는 날짜(`2026-13-45`)는 받지 않고 앞 값을 남긴다.
- 창이 뜨기까지 7초에서 20초 넘게 걸렸다. 처음 UIA로 읽을 때도 몇 초 더 걸린다.

## UIA 프로브

`probe/Probe-Uia.ps1`은 창의 UIA 트리 덤프(`uia-tree.txt`, 전체 순회 시간 포함)와 두 가지 캡처
(`capture-screen.png`=CopyFromScreen, `capture-printwindow.png`=PrintWindow)를 `-OutDir`(기본
`.\probe-out`)에 남긴다. **실제 EMR을 프로브하면 이 파일들에 환자 화면 내용이 그대로 들어간다.**
`windows/probe-out/`·`windows/out/`은 git에서 무시되지만, 가능하면 저장소 밖 경로를 `-OutDir`로 준다.

```powershell
# EmrDemo를 새 데이터 디렉터리로 띄워 모드별 계약까지 검사
powershell -File probe\Probe-Uia.ps1 -ExePath out\app\EmrDemo.exe -Mode standard
powershell -File probe\Probe-Uia.ps1 -ExePath out\app\EmrDemo.exe -Mode custom

# 이미 떠 있는 아무 프로그램(실제 EMR 포함)의 트리 덤프·캡처만
powershell -File probe\Probe-Uia.ps1 -ProcessName <프로세스 이름>
```

검사 내용 — standard: AutomationId 도달, `chartText` ValuePattern 읽기, UIA로 쓴 차트 텍스트와
처방 셀이 저장 스냅샷·`field_commit`에 한 번씩 들어가는지, 환자 전환 시 저장 안 한 편집이 버려지고
불러오기가 `field_commit`을 남기지 않는지, `초기화`가 화면만 되돌리는지, 서식(10번 환자 `01204375`)에서 UIA
ValuePattern·SelectionItem·Toggle·ExpandCollapse·GridPattern으로 넣은 값이 저장·기록되는지.
custom: 세 AutomationId가 없고 세 영역이 이름·패턴·자식 없는 Pane(AutomationId는 숫자뿐)인지, UIA 트리와 자식 창
`WM_GETTEXT` 어디에서도 차트 텍스트가 읽히지 않는지, 키보드로 입력한 차트 텍스트·처방 셀이
저장·기록되고 그 뒤에도 읽히지 않는지, 서식 캔버스가 opaque Pane이고 `layout-csec.json` 좌표로
클릭·입력한 텍스트·라디오·체크·드롭다운·표 셀 값이 저장·기록되며 UIA·`WM_GETTEXT`로 읽히지 않는지. EmrDemo 모드에서는 `<OutDir>\data-<시각>`을 새로 만들어 쓰고
아무것도 지우지 않는다. CI(`.github/workflows/windows-demo.yml`)가 Windows 러너에서 두 모드를
돌리고 결과를 `probe-results` 아티팩트로 올린다.

using System.Globalization;

namespace EmrDemo.Core;

public sealed record VisitRow(string Date, string Kind, string Department, string Doctor, string Code, string Diagnosis);

public sealed record LabRow(string Name, string Value, string Unit, string Reference, string Flag);

public sealed record MedRow(string Name, string Dose, string Usage, string Days, string Since);

public sealed record AlertChip(string Text, string Level);

/// <summary>
/// 환자 화면 둘레를 채우는 진료 배경(수진이력·지난 검사결과·복용약·주의 표시). 모두 등록번호에서 만든 합성 값이고
/// 저장하지 않는다. 오늘 내원분의 처방·검사는 넣지 않는다(시연에서 막 도착한 환자의 서식을 채우기 때문이다).
/// </summary>
public sealed record ClinicalBackdrop(
    string VisitKind,
    string Route,
    string Location,
    string Doctor,
    IReadOnlyList<VisitRow> Visits,
    string LabTakenAt,
    IReadOnlyList<LabRow> Labs,
    IReadOnlyList<MedRow> Meds,
    IReadOnlyList<AlertChip> Alerts)
{
    sealed record Dx(string Code, string Name);

    sealed record LabSpec(string Name, double Low, double High, string Unit, int Decimals, double LowF = double.NaN, double HighF = double.NaN);

    static readonly Dictionary<string, string[]> Doctors = new()
    {
        ["응급의학과"] = [Roster.UserName, "표정우", "길서연"],
        ["안과"] = ["오승현", "방지원"],
        ["소화기내과"] = ["변상욱", "모은영"],
        ["내과"] = ["류재형", "염혜진"],
        ["이비인후과"] = ["채은정"],
        ["정형외과"] = ["곽동원", "설민규"],
        ["산부인과"] = ["진소영", "홍미란"],
        ["마취통증의학과"] = ["엄기태", "도하윤"],
        ["가정의학과"] = ["여준석"],
        ["신경과"] = ["탁현아"],
    };

    static readonly Dictionary<string, Dx[]> Diagnoses = new()
    {
        ["응급의학과"] = [new("R42", "어지럼증 및 어지럼"), new("R10.4", "기타 및 상세불명의 복통"), new("S93.4", "발목의 염좌 및 긴장"), new("J06.9", "상세불명의 급성 상기도감염")],
        ["안과"] = [new("H01.0", "안검염"), new("H10.9", "상세불명의 결막염"), new("H52.1", "근시"), new("H25.9", "상세불명의 노년백내장")],
        ["소화기내과"] = [new("K30", "기능성 소화불량"), new("K21.9", "식도염을 동반하지 않은 위-식도역류병"), new("K29.7", "상세불명의 위염")],
        ["내과"] = [new("I10", "본태성(원발성) 고혈압"), new("E78.5", "상세불명의 고지질혈증"), new("E11.9", "합병증을 동반하지 않은 2형 당뇨병")],
        ["이비인후과"] = [new("H66.9", "상세불명의 중이염"), new("J30.4", "상세불명의 알레르기비염"), new("J02.9", "상세불명의 급성 인두염")],
        ["정형외과"] = [new("M17.9", "상세불명의 무릎관절증"), new("M54.5", "요통"), new("S33.5", "요추의 염좌 및 긴장"), new("M75.1", "회전근개증후군")],
        ["산부인과"] = [new("Z34.0", "정상 첫임신의 관리"), new("Z34.8", "기타 정상 임신의 관리"), new("Z36.3", "초음파를 이용한 기형의 출생전 선별검사")],
        ["마취통증의학과"] = [new("Z01.8", "기타 명시된 특수검사"), new("M54.5", "요통")],
        ["가정의학과"] = [new("Z00.0", "일반적 의학검사"), new("J00", "급성 비인두염[감기]")],
        ["신경과"] = [new("G43.9", "상세불명의 편두통"), new("R51", "두통")],
    };

    static readonly LabSpec[] Panel =
    [
        new("WBC", 4.0, 10.0, "10³/µL", 2),
        new("RBC", 4.2, 6.3, "10⁶/µL", 2, 4.0, 5.4),
        new("Hb", 13.0, 17.0, "g/dL", 1, 12.0, 16.0),
        new("Hct", 39, 52, "%", 1, 36, 48),
        new("PLT", 150, 450, "10³/µL", 0),
        new("Na", 135, 145, "mmol/L", 0),
        new("K", 3.5, 5.1, "mmol/L", 1),
        new("BUN", 8, 20, "mg/dL", 1),
        new("Creatinine", 0.60, 1.20, "mg/dL", 2, 0.50, 0.90),
        new("AST(GOT)", 0, 40, "U/L", 0),
        new("ALT(GPT)", 0, 40, "U/L", 0),
        new("Glucose", 70, 99, "mg/dL", 0),
        new("T.Chol", 120, 200, "mg/dL", 0),
        new("CRP", 0, 0.50, "mg/dL", 2),
        new("HbA1c", 4.0, 5.6, "%", 1),
    ];

    static readonly string[] Allergens = ["Penicillin", "조영제(Iodine)", "NSAIDs", "Sulfa"];

    public static ClinicalBackdrop For(PatientProfile profile, string department, DateOnly today)
    {
        var seed = Stable.Hash(profile.Id);
        var emergency = department == "응급의학과";
        var surgical = department is "마취통증의학과";
        var kind = emergency ? "응급" : surgical ? "입원" : "외래";
        var doctor = AttendingOf(department, seed);

        return new ClinicalBackdrop(
            kind,
            emergency ? "119 구급차" : surgical ? "외래 경유" : "직접 내원",
            emergency ? $"ER {(char)('A' + Stable.Pick(seed, 11, 3))}-{1 + Stable.Pick(seed, 12, 12):00}"
                : surgical ? $"{5 + Stable.Pick(seed, 11, 4)}병동 {501 + Stable.Pick(seed, 12, 18)}호"
                : $"{department} {1 + Stable.Pick(seed, 11, 3)}진료실",
            doctor,
            BuildVisits(profile, department, kind, doctor, today, seed),
            today.AddDays(-(21 + Stable.Pick(seed, 20, 150))).ToString("yyyy-MM-dd") + $" {7 + Stable.Pick(seed, 21, 9):00}:{Stable.Pick(seed, 22, 60):00}",
            BuildLabs(profile, seed),
            BuildMeds(profile, department, today, seed),
            BuildAlerts(profile, department, seed));
    }

    static string DoctorOf(string department, uint seed) =>
        Doctors.TryGetValue(department, out var names) ? names[Stable.Pick(seed, 10, names.Length)] : Roster.UserName;

    /// <summary>오늘 진료의 주치의. 로그인한 사용자의 과(응급의학과) 환자는 그 사용자가 본다.</summary>
    static string AttendingOf(string department, uint seed) =>
        department == Roster.UserDepartment ? Roster.UserName : DoctorOf(department, seed);

    static List<VisitRow> BuildVisits(PatientProfile profile, string department, string kind, string doctor, DateOnly today, uint seed)
    {
        var visits = new List<VisitRow>
        {
            new(today.ToString("yyyy-MM-dd"), kind, department, doctor, "", kind == "응급" ? "(진료 중)" : "(금일 진료)"),
        };
        // 응급실 환자의 지난 내원은 대개 외래다. 다른 과 환자는 같은 과를 다시 찾는 일이 많다.
        var own = department == "응급의학과" ? "가정의학과" : department;
        var related = profile.Age >= 55
            ? new[] { own, "내과", "정형외과", "안과", "내과", "응급의학과" }
            : profile.Sex == "F"
                ? new[] { own, "산부인과", "가정의학과", "이비인후과", "내과" }
                : new[] { own, "가정의학과", "정형외과", "이비인후과", "소화기내과" };
        var date = today;
        var count = 4 + Stable.Pick(seed, 30, 4);
        for (var i = 0; i < count; i++)
        {
            date = date.AddDays(-(19 + Stable.Pick(seed, 31 + i, 170)));
            var dept = related[Stable.Pick(seed, 41 + i, related.Length)];
            if (!Diagnoses.TryGetValue(dept, out var pool))
            {
                dept = "가정의학과";
                pool = Diagnoses[dept];
            }

            var dx = pool[Stable.Pick(seed, 51 + i, pool.Length)];
            var past = dept == "응급의학과" ? "응급" : "외래";
            visits.Add(new VisitRow(date.ToString("yyyy-MM-dd"), past, dept, DoctorOf(dept, seed + (uint)i), dx.Code, dx.Name));
        }

        return visits;
    }

    static List<LabRow> BuildLabs(PatientProfile profile, uint seed)
    {
        var rows = new List<LabRow>();
        for (var i = 0; i < Panel.Length; i++)
        {
            var spec = Panel[i];
            var female = profile.Sex == "F" && !double.IsNaN(spec.LowF);
            var low = female ? spec.LowF : spec.Low;
            var high = female ? spec.HighF : spec.High;
            var span = high - low;
            var value = low + span * (0.18 + 0.64 * Stable.Unit(seed, 60 + i));
            var roll = Stable.Pick(seed, 80 + i, 100);
            // 열에 한두 항목은 참고치를 조금 벗어난다. 나이가 많으면 혈당·콜레스테롤이 높은 쪽으로 잘 벗어난다.
            var highProne = spec.Name is "Glucose" or "T.Chol" or "HbA1c" && profile.Age >= 55;
            if (roll < (highProne ? 55 : 9))
            {
                value = high + span * (0.04 + 0.22 * Stable.Unit(seed, 100 + i));
            }
            else if (roll >= 94 && low > 0 && spec.Name is not ("AST(GOT)" or "ALT(GPT)" or "CRP"))
            {
                value = low - span * (0.03 + 0.10 * Stable.Unit(seed, 100 + i));
            }

            var rounded = Math.Round(value, spec.Decimals);
            var flag = rounded > high ? "H" : rounded < low ? "L" : "";
            var format = "F" + spec.Decimals;
            rows.Add(new LabRow(
                spec.Name,
                rounded.ToString(format, CultureInfo.InvariantCulture),
                spec.Unit,
                $"{low.ToString(format, CultureInfo.InvariantCulture)}~{high.ToString(format, CultureInfo.InvariantCulture)}",
                flag));
        }

        return rows;
    }

    static List<MedRow> BuildMeds(PatientProfile profile, string department, DateOnly today, uint seed)
    {
        var since = today.AddDays(-(28 + Stable.Pick(seed, 120, 60))).ToString("yyyy-MM-dd");
        var meds = new List<MedRow>();
        if (department == "산부인과")
        {
            meds.Add(new("엽산정 0.4mg", "1T", "1일 1회 아침 식후", "30", since));
            meds.Add(new("황산제일철서방정 256mg", "1T", "1일 1회 공복", "30", since));
            return meds;
        }

        if (profile.Age >= 55)
        {
            meds.Add(new("암로디핀베실산염정 5mg", "1T", "1일 1회 아침 식후", "90", since));
            if (Stable.Pick(seed, 121, 3) > 0)
            {
                meds.Add(new("아토르바스타틴정 10mg", "1T", "1일 1회 저녁 식후", "90", since));
            }

            if (Stable.Pick(seed, 122, 3) == 0)
            {
                meds.Add(new("메트포르민서방정 500mg", "1T", "1일 2회 식후", "90", since));
            }
        }

        switch (department)
        {
            case "안과":
                meds.Add(new("히알루론산나트륨 점안액 0.1%", "1gtt", "1일 4회 점안", "30", since));
                break;
            case "정형외과" or "마취통증의학과":
                meds.Add(new("세레콕시브캡슐 200mg", "1C", "1일 1회 식후", "14", since));
                break;
            case "소화기내과":
                meds.Add(new("에소메프라졸정 20mg", "1T", "1일 1회 식전", "28", since));
                break;
            case "이비인후과":
                meds.Add(new("레보세티리진정 5mg", "1T", "1일 1회 취침 전", "14", since));
                break;
        }

        return meds;
    }

    static List<AlertChip> BuildAlerts(PatientProfile profile, string department, uint seed)
    {
        var alerts = new List<AlertChip>();
        var allergy = Stable.Pick(seed, 130, 4) == 0;
        alerts.Add(allergy
            ? new AlertChip("알레르기 " + Allergens[Stable.Pick(seed, 131, Allergens.Length)], "danger")
            : new AlertChip("알레르기 없음", "none"));
        if (profile.Age >= 65)
        {
            alerts.Add(new AlertChip("낙상 고위험", "warn"));
        }

        if (profile.Age >= 55)
        {
            alerts.Add(new AlertChip("고혈압", "info"));
        }

        if (department == "산부인과")
        {
            alerts.Add(new AlertChip("임신부", "info"));
        }

        if (Stable.Pick(seed, 133, 9) == 0)
        {
            alerts.Add(new AlertChip("접촉주의(MRSA 과거력)", "warn"));
        }

        if (profile.Insurance.StartsWith("의료급여", StringComparison.Ordinal))
        {
            alerts.Add(new AlertChip(profile.Insurance, "info"));
        }

        return alerts;
    }
}

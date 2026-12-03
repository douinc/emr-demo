namespace EmrDemo.Core;

/// <summary>환자 목록 한 줄의 인적 사항. 모두 지어낸 값이다.</summary>
public sealed record RosterEntry(string Id, string Name, string Sex, int Age);

/// <summary>
/// 화면에 보이는 인적 사항(합성). 저장소(<c>store.json</c>)에는 등록번호·이름·진료과만 들어가고 나머지는 표시할 때
/// 등록번호에서 다시 만든다. 그래서 같은 등록번호는 언제나 같은 값을 보인다.
/// </summary>
public sealed record PatientProfile(
    string Id,
    string Name,
    string Sex,
    int Age,
    string BirthDate,
    string BloodType,
    string Insurance,
    string Phone,
    string Address,
    int HeightCm,
    int WeightKg,
    string Guardian)
{
    public string SexAge => $"{Sex} / {Age}";
}

/// <summary>
/// 시드 환자의 등록번호·이름·성별·나이(합성). 순서가 곧 환자 순번이다: 앞 8명은 차트 기록, 그 뒤는 서식 순서(FormCatalog)다.
/// 서식이 머리글에 성별·나이를 정해 둔 환자는 여기 값이 그것과 같아야 한다(RosterTests가 확인한다).
/// </summary>
public static class Roster
{
    /// <summary>로그인한 사용자(합성).</summary>
    public const string UserName = "한지훈";

    public const string UserDepartment = "응급의학과";

    static readonly RosterEntry[] Entries =
    [
        // 차트 기록 8명
        new("00731846", "문지현", "F", 46),
        new("01058273", "박성민", "M", 38),
        new("00214907", "이정호", "M", 67),
        new("01362584", "최유진", "F", 29),
        new("00492615", "장기철", "M", 58),
        new("00907432", "윤재석", "M", 44),
        new("01275360", "서민지", "F", 33),
        new("00138529", "한옥자", "F", 74),
        // 산과 서식 6종
        new("01187642", "김나연", "F", 31),
        new("01204375", "오수빈", "F", 34),
        new("01319058", "정하은", "F", 29),
        new("01092467", "신예린", "F", 36),
        new("01246813", "배지우", "F", 32),
        new("01403926", "임소연", "F", 27),
        // 정형외과·마취 종이 서식 4종
        new("00573291", "강태식", "M", 54),
        new("00618450", "조용철", "M", 54),
        new("00846127", "권오성", "M", 54),
        new("00359784", "황병준", "M", 54),
        // 응급의학과 서식 4종
        new("00427093", "송미경", "F", 63),
        new("00824917", "고경희", "F", 63),
        new("00265138", "양미자", "F", 63),
        new("00190652", "현종식", "M", 72),
        // 같은 자료의 나머지 화면
        new("00683415", "김명숙", "F", 63),
        new("00304876", "이경자", "F", 63),
        new("00751209", "박영숙", "F", 63),
        new("00529463", "최미숙", "F", 63),
        new("00467820", "정은희", "F", 63),
        new("00238547", "강순덕", "F", 63),
        new("00875316", "조혜숙", "F", 63),
        new("00612094", "윤금옥", "F", 63),
        new("00396172", "장현숙", "F", 63),
        new("00940683", "임영자", "F", 63),
        new("00157438", "오창식", "M", 68),
        new("00783025", "부영임", "F", 63),
        new("00508291", "변순희", "F", 63),
        // 여유분
        new("01127539", "홍준영", "M", 41),
        new("00964218", "노은주", "F", 52),
        new("01340675", "유다인", "F", 24),
        new("00281946", "전상길", "M", 79),
        new("01076352", "남지호", "M", 35),
    ];

    static readonly string[] BloodTypes = ["A+", "O+", "B+", "AB+", "A+", "O+", "B+", "A+", "O-", "A+"];
    static readonly string[] Insurances = ["건강보험", "건강보험", "건강보험", "건강보험", "의료급여 1종", "건강보험", "의료급여 2종", "건강보험"];
    static readonly string[] Guardians = ["배우자", "자녀", "자녀", "배우자", "부모", "형제", "배우자", "없음"];
    static readonly string[] Addresses =
    [
        "제주시 노형동", "제주시 연동", "제주시 이도2동", "제주시 아라동", "제주시 삼양동", "제주시 외도동", "제주시 화북동",
        "제주시 일도2동", "제주시 애월읍", "제주시 조천읍", "제주시 한림읍", "서귀포시 동홍동", "서귀포시 대정읍", "제주시 오라동",
    ];

    public static int Count => Entries.Length;

    /// <summary>순번(0부터)의 환자. 준비한 수를 넘으면 순번으로 번호와 이름을 만든다.</summary>
    public static RosterEntry At(int index) =>
        index < Entries.Length
            ? Entries[index]
            : new RosterEntry($"{1500000 + index * 7919 % 400000:00000000}", $"환자{index + 1}", index % 2 == 0 ? "F" : "M", 30 + index % 40);

    /// <summary>이전 버전의 환자 번호(<c>DEMO-NN</c>)가 가리키던 환자의 지금 번호. 그런 번호가 아니면 null.</summary>
    public static string? FromLegacyId(string id) =>
        id.StartsWith("DEMO-", StringComparison.Ordinal) && int.TryParse(id.AsSpan(5), out var number) && number >= 1
            ? At(number - 1).Id
            : null;

    /// <summary>
    /// 등록번호의 인적 사항. 성별·나이는 주어진 값(서식 머리글의 값)이 있으면 그것을 쓰고, 없으면 명단의 값을 쓴다.
    /// </summary>
    public static PatientProfile Profile(string id, string name, DateOnly today, string? sex = null, string? age = null)
    {
        var entry = Entries.FirstOrDefault(e => e.Id == id);
        var useSex = !string.IsNullOrEmpty(sex) ? sex : entry?.Sex ?? "F";
        var useAge = int.TryParse(age, out var parsed) ? parsed : entry?.Age ?? 40;
        var seed = Stable.Hash(id);
        var birth = new DateOnly(today.Year - useAge, 1, 1).AddDays(Stable.Pick(seed, 1, 330));
        if (birth.AddYears(useAge) > today)
        {
            birth = birth.AddYears(-1);
        }

        var male = useSex == "M";
        var height = (male ? 166 : 153) + Stable.Pick(seed, 2, 13);
        var weight = (male ? 62 : 50) + Stable.Pick(seed, 3, 19);
        return new PatientProfile(
            id,
            name,
            useSex,
            useAge,
            birth.ToString("yyyy-MM-dd"),
            BloodTypes[Stable.Pick(seed, 4, BloodTypes.Length)],
            Insurances[Stable.Pick(seed, 5, Insurances.Length)],
            $"010-****-{1000 + Stable.Pick(seed, 6, 9000):0000}",
            Addresses[Stable.Pick(seed, 7, Addresses.Length)],
            height,
            weight,
            useAge < 19 ? "부모" : Guardians[Stable.Pick(seed, 8, Guardians.Length)]);
    }
}

/// <summary>실행·기계가 달라도 같은 값을 내는 해시(문자열 GetHashCode는 실행마다 다르다).</summary>
public static class Stable
{
    public static uint Hash(string text)
    {
        var hash = 2166136261u;
        foreach (var c in text)
        {
            hash = (hash ^ c) * 16777619u;
        }

        return hash;
    }

    /// <summary>seed와 salt로 0 이상 count 미만의 수를 고른다.</summary>
    public static int Pick(uint seed, int salt, int count)
    {
        var mixed = (seed ^ ((uint)salt * 0x9E3779B9u)) * 2654435761u;
        mixed ^= mixed >> 15;
        mixed *= 2246822519u;
        mixed ^= mixed >> 13;
        return (int)(mixed % (uint)count);
    }

    /// <summary>0 이상 1 미만.</summary>
    public static double Unit(uint seed, int salt) => Pick(seed, salt, 10000) / 10000.0;
}

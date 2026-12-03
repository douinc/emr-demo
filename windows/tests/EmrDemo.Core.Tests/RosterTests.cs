using System.Text.RegularExpressions;
using EmrDemo.Core;
using EmrDemo.Core.Forms;

namespace EmrDemo.Core.Tests;

public sealed class RosterTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "emrdemo-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }

    [Fact]
    public void SeededPatients_HaveUniqueEightDigitNumbersAndNames()
    {
        var patients = new EmrStore(_dir).LoadAll();

        Assert.All(patients, p => Assert.Matches(new Regex(@"^\d{8}$"), p.Id));
        Assert.Equal(patients.Count, patients.Select(p => p.Id).Distinct().Count());
        Assert.Equal(patients.Count, patients.Select(p => p.Name).Distinct().Count());
        Assert.All(patients, p => Assert.DoesNotContain("예시", p.Name));
    }

    /// <summary>환자 정보 띠와 서식 머리글이 같은 성별·나이를 보여야 하고, 이름도 그 성별의 이름이어야 한다.</summary>
    [Fact]
    public void FormPatients_MatchTheSexAndAgeTheFormShows()
    {
        var patients = new EmrStore(_dir).LoadAll();

        foreach (var (patient, index) in patients.Select((p, i) => (p, i)))
        {
            if (patient.FormId is null || FormCatalog.Get(patient.FormId).Patient is not { } shown)
            {
                continue;
            }

            var entry = Roster.At(index);
            Assert.Equal(shown["sex"], entry.Sex);
            Assert.Equal(shown["age"], entry.Age.ToString());
        }
    }

    [Fact]
    public void Profile_IsStableForTheSameNumber()
    {
        var today = new DateOnly(2026, 12, 4);

        var first = Roster.Profile("00824917", "고경희", today, "F", "63");
        var second = Roster.Profile("00824917", "고경희", today, "F", "63");

        Assert.Equal(first, second);
        Assert.Equal("F / 63", first.SexAge);
        Assert.Equal(63, AgeOn(DateOnly.Parse(first.BirthDate), today));
        Assert.Matches(@"^010-\*{4}-\d{4}$", first.Phone);
    }

    [Fact]
    public void Backdrop_IsStableAndStartsWithTodaysVisit()
    {
        var today = new DateOnly(2026, 12, 4);
        var profile = Roster.Profile("00824917", "고경희", today, "F", "63");

        var first = ClinicalBackdrop.For(profile, "응급의학과", today);
        var second = ClinicalBackdrop.For(profile, "응급의학과", today);

        Assert.Equal(first.Visits, second.Visits);
        Assert.Equal(first.Labs, second.Labs);
        Assert.Equal("응급", first.VisitKind);
        Assert.Equal(Roster.UserName, first.Doctor);
        Assert.Equal("2026-12-04", first.Visits[0].Date);
        Assert.All(first.Visits.Skip(1), v => Assert.True(DateOnly.Parse(v.Date) < today));
        Assert.All(first.Labs, l => Assert.Contains(l.Flag, new[] { "", "H", "L" }));
    }

    [Fact]
    public void Load_StoreWithLegacyNumbers_MovesThemToTheNewNumbersAndKeepsEdits()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "store.json"),
            """[{"id":"DEMO-02","name":"예시 환자 02","department":"소화기내과","chartText":"보존"}]""");

        var patients = new EmrStore(_dir).LoadAll();

        Assert.Equal(8 + FormCatalog.All.Count, patients.Count);
        Assert.Equal(Roster.At(1).Id, patients[0].Id);
        Assert.Equal(Roster.At(1).Name, patients[0].Name);
        Assert.Equal("보존", patients[0].ChartText);
        Assert.DoesNotContain(patients, p => p.Id.StartsWith("DEMO-", StringComparison.Ordinal));
    }

    static int AgeOn(DateOnly birth, DateOnly day)
    {
        var age = day.Year - birth.Year;
        return birth.AddYears(age) > day ? age - 1 : age;
    }
}

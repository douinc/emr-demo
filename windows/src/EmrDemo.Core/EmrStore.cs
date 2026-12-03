using System.Reflection;
using System.Text.Json;

namespace EmrDemo.Core;

public sealed class EmrStore(string dataDir)
{
    static readonly Lazy<IReadOnlyList<Patient>> Seed = new(BuildSeed);

    public string DataDir { get; } = dataDir;
    string StorePath => Path.Combine(DataDir, "store.json");

    public List<Patient> LoadAll()
    {
        if (!File.Exists(StorePath))
        {
            var seeded = Seed.Value.Select(EmrJson.Clone).ToList();
            Write(seeded);
            return seeded;
        }

        var patients = JsonSerializer.Deserialize<List<Patient>>(File.ReadAllText(StorePath), EmrJson.Options)
            ?? throw new InvalidDataException($"{StorePath}가 비어 있습니다");
        patients.ForEach(p => p.Normalize());
        MigrateLegacyIds(patients);
        var unknown = patients.FirstOrDefault(p => p.FormId is not null && Forms.FormCatalog.All.All(f => f.Id != p.FormId));
        if (unknown is not null)
        {
            throw new InvalidDataException($"{StorePath}: {unknown.Id}의 서식 '{unknown.FormId}'을 알 수 없습니다");
        }

        // 서식 기록이 생기기 전 버전이 만든 저장소에는 새 시드 기록이 없다.
        var known = patients.Select(p => p.Id).ToHashSet();
        patients.AddRange(Seed.Value.Where(p => !known.Contains(p.Id)).Select(EmrJson.Clone));
        return patients;
    }

    public Patient Get(string id) =>
        LoadAll().FirstOrDefault(p => p.Id == id) ?? throw new KeyNotFoundException(id);

    public void Save(Patient patient)
    {
        var patients = LoadAll();
        var index = patients.FindIndex(p => p.Id == patient.Id);
        if (index < 0)
        {
            throw new KeyNotFoundException(patient.Id);
        }

        patients[index] = EmrJson.Clone(patient);
        Write(patients);
    }

    public static Patient SeedFor(string id) =>
        EmrJson.Clone(Seed.Value.FirstOrDefault(p => p.Id == id) ?? throw new KeyNotFoundException(id));

    void Write(List<Patient> patients)
    {
        Directory.CreateDirectory(DataDir);
        var temp = StorePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(patients, EmrJson.Indented));
        File.Move(temp, StorePath, overwrite: true);
    }

    /// <summary>
    /// 환자 번호가 <c>DEMO-NN</c>이던 버전이 만든 저장소를 지금 번호와 이름으로 옮긴다. 편집한 내용은 그대로 둔다.
    /// </summary>
    static void MigrateLegacyIds(List<Patient> patients)
    {
        foreach (var patient in patients)
        {
            if (Roster.FromLegacyId(patient.Id) is not { } id || Seed.Value.FirstOrDefault(p => p.Id == id) is not { } seed)
            {
                continue;
            }

            patient.Id = id;
            patient.Name = seed.Name;
        }
    }

    sealed record SeedRecord(
        string Department,
        string Summary,
        string Content,
        string[]? Diagnosis = null,
        string[]? Vitals = null,
        string[][]? Orders = null);

    static IReadOnlyList<Patient> BuildSeed()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("EmrDemo.Core.Seed.records.json")
            ?? throw new InvalidOperationException("시드 리소스가 없습니다");
        var records = JsonSerializer.Deserialize<List<SeedRecord>>(stream, EmrJson.Options)!;
        var today = DateTime.Today;
        var visitDate = today.ToString("yyyy-MM-dd");

        var charts = records.Select((record, i) =>
        {
            var entry = Roster.At(i);
            var patient = new Patient
            {
                Id = entry.Id,
                Name = entry.Name,
                Department = record.Department,
                VisitDate = visitDate,
                ChartText = record.Content,
                Diagnoses =
                [
                    record.Diagnosis is [var code, var name]
                        ? new Diagnosis { Date = today.ToString("yyyy/MM/dd"), Code = code, Name = name }
                        : new Diagnosis { Date = today.ToString("yyyy/MM/dd"), Code = "00", Name = "상병미정" },
                ],
            };
            if (record.Vitals is [var time, var sbp, var dbp, var pulse, var temp])
            {
                patient.Vitals.Add(new VitalSign { Date = visitDate, Time = time, Sbp = sbp, Dbp = dbp, Pulse = pulse, Temp = temp });
            }

            foreach (var order in record.Orders ?? [])
            {
                if (order is [var orderName, var dose, var frequency, var days, var route])
                {
                    patient.Orders.Add(new Order { Name = orderName, Dose = dose, Frequency = frequency, Days = days, Route = route });
                }
            }

            patient.Normalize();
            return patient;
        });
        var forms = Forms.FormCatalog.All.Select((form, i) =>
        {
            var entry = Roster.At(records.Count + i);
            var patient = new Patient
            {
                Id = entry.Id,
                Name = entry.Name,
                Department = form.Department,
                VisitDate = visitDate,
                FormId = form.Id,
            };
            patient.Normalize();
            return patient;
        });
        return charts.Concat(forms).ToList();
    }
}

using System.Security.Principal;
using EmrDemo.Core;

namespace EmrDemo.App;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Any(a => a.StartsWith("--render=", StringComparison.Ordinal)))
        {
            return Render(args);
        }

        ApplicationConfiguration.Initialize();

        AppOptions options;
        try
        {
            var defaultDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EmrDemo");
            options = AppOptions.Parse(args, defaultDir);
        }
        catch (ArgumentException e)
        {
            MessageBox.Show(e.Message + "\n\n사용법: EmrDemo.exe [--ui=standard|custom] [--data-dir=<경로>] [--patient=<환자 번호>]",
                "EmrDemo", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 2;
        }

        MainForm form;
        try
        {
            form = new MainForm(options, IsElevated());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException
                                      or System.Text.Json.JsonException)
        {
            MessageBox.Show($"저장소를 열 수 없습니다 ({options.DataDir}).\n\n{e.Message}",
                "EmrDemo", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 3;
        }
        catch (ArgumentException e)
        {
            MessageBox.Show(e.Message, "EmrDemo", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 2;
        }

        Application.Run(form);
        return 0;
    }

    /// <summary>
    /// <c>--render=&lt;png&gt; [--patient=&lt;환자번호&gt;] [--size=&lt;폭&gt;x&lt;높이&gt;]</c>: 창을 띄우지 않고 화면을 그림 파일로 남기고 끝낸다.
    /// 배율과 상관없이 100% 크기로 그린다. 오류는 창 대신 표준 오류와 <c>&lt;png&gt;.error.txt</c>에 남긴다.
    /// </summary>
    static int Render(string[] args)
    {
        var path = "";
        try
        {
            Application.SetHighDpiMode(HighDpiMode.DpiUnaware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string? patient = null;
            Size? size = null;
            var rest = new List<string>();
            foreach (var arg in args)
            {
                if (arg.StartsWith("--render=", StringComparison.Ordinal))
                {
                    path = Path.GetFullPath(arg["--render=".Length..]);
                }
                else if (arg.StartsWith("--patient=", StringComparison.Ordinal))
                {
                    patient = arg["--patient=".Length..];
                }
                else if (arg.StartsWith("--size=", StringComparison.Ordinal) && arg["--size=".Length..].Split('x') is [var w, var h])
                {
                    size = new Size(int.Parse(w), int.Parse(h));
                }
                else
                {
                    rest.Add(arg);
                }
            }

            var scratch = Path.Combine(Path.GetTempPath(), "EmrDemo-render-" + Guid.NewGuid().ToString("N"));
            var options = AppOptions.Parse(rest, scratch);
            try
            {
                using var form = new MainForm(options, elevated: false);
                form.RenderTo(path, size, patient);
            }
            finally
            {
                if (options.DataDir == scratch && Directory.Exists(scratch))
                {
                    Directory.Delete(scratch, recursive: true);
                }
            }

            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
            if (path.Length > 0)
            {
                File.WriteAllText(path + ".error.txt", e.ToString());
            }

            return 4;
        }
    }

    static bool IsElevated()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }
}

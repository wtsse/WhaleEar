using System.Drawing.Imaging;
using WhaleEar.Core;

namespace WhaleEar;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        if (args.Length > 0 && args[0] == "--shot")
        {
            // WhaleEar --shot <out.png> [theme] [idle|listening|menu] [none|song] [bg] [lang]
            string outPath = args.Length > 1 ? args[1] : Path.Combine(AppContext.BaseDirectory, "shot.png");
            string? theme = args.Length > 2 ? args[2] : null;
            string mode = args.Length > 3 ? args[3] : "idle";
            string matchMode = args.Length > 4 ? args[4] : "none";
            string? bg = args.Length > 5 ? args[5] : null;
            string? lang = args.Length > 6 ? args[6] : null;

            using var form = new MainForm();
            SongMatch? match = null;
            if (matchMode == "song")
                match = new SongMatch("Blank Space", "Taylor Swift", null, "https://www.shazam.com/track/157666207/blank-space", "157666207");
            form.ApplyPreview(theme, mode == "listening", match, bg, lang, mode == "menu");
            form.Show();
            Application.DoEvents();
            Thread.Sleep(500);
            Application.DoEvents();
            using var bmp = new Bitmap(form.ClientSize.Width, form.ClientSize.Height);
            form.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
            bmp.Save(outPath, ImageFormat.Png);
            form.Close();
            return;
        }

        if (args.Length > 0 && args[0] == "--live")
        {
            // WhaleEar --live <out.txt> [seconds]：自动点「开始听」，把结果写到文件后自动关窗（自检用）
            string outPath = args.Length > 1 ? args[1] : Path.Combine(AppContext.BaseDirectory, "live.txt");
            int secs = args.Length > 2 ? int.Parse(args[2]) : 25;
            var form = new MainForm();
            var timer = new System.Windows.Forms.Timer { Interval = secs * 1000 };
            timer.Tick += (_, _) =>
            {
                var st = form.TestState;
                File.WriteAllText(outPath, $"status={st.status}\ntitle={st.title}\nartist={st.artist}\ncover={st.cover}\nlistening={st.listening}\n");
                timer.Stop();
                form.Close();
            };
            form.Shown += (_, _) => { form.StartListeningForTest(); timer.Start(); };
            Application.Run(form);
            timer.Dispose();
            return;
        }

        Application.Run(new MainForm());
    }
}

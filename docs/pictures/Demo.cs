// Opens the real app with a made up battery level, so its picture can be taken.
// Used by take.ps1. It is not part of the app people download.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace Squeak
{
    static class Demo
    {
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

        static void Set(Panel p, string field, object value) { typeof(Panel).GetField(field, Hidden).SetValue(p, value); }
        static void Call(Panel p, string method, params object[] args) { typeof(Panel).GetMethod(method, Hidden).Invoke(p, args); }

        static void Show(Panel panel, MouseState state, int percent)
        {
            Set(panel, "checkAgain", false);
            List<Reading> all = new List<Reading>();
            all.Add(new Reading(state, percent, "DeathAdder V3 Pro", DateTime.Now));
            Call(panel, "Apply", all);
            Set(panel, "checking", true);   // stops it looking for a real mouse
        }

        // Runs the battery down, plugs it in and fills it up, taking a picture
        // at each step. The file name says how long the step lasts in the GIF.
        static void Tour(Panel panel, string folder)
        {
            Directory.CreateDirectory(folder);
            List<int[]> steps = new List<int[]>();   // plugged in, percent, milliseconds
            foreach (int p in new int[] { 82, 77, 72, 67, 62, 57, 52, 47, 42, 38, 34, 31, 27, 23, 20, 17, 14, 11, 9 })
                steps.Add(new int[] { 0, p, p == 82 ? 1600 : p == 31 ? 1200 : p == 9 ? 1800 : 120 });
            for (int p = 9; p < 100; p += 5) steps.Add(new int[] { 1, p, p == 9 ? 1200 : 120 });
            steps.Add(new int[] { 1, 100, 2400 });

            int at = -1;
            Timer next = new Timer();
            next.Interval = 400;   // time for the taskbar to catch up
            next.Tick += delegate
            {
                if (at >= 0)
                {
                    Rectangle screen = Screen.PrimaryScreen.Bounds;
                    using (Bitmap shot = new Bitmap(300, 220))
                    using (Graphics g = Graphics.FromImage(shot))
                    {
                        g.CopyFromScreen(screen.Right - 300, screen.Bottom - 220, 0, 0, shot.Size);
                        shot.Save(Path.Combine(folder, at.ToString("00") + "_" + steps[at][2] + ".png"), ImageFormat.Png);
                    }
                }
                if (++at == steps.Count) { next.Stop(); Environment.Exit(0); }
                int[] s = steps[at];
                Show(panel, s[0] == 0 ? MouseState.OnBattery : s[1] == 100 ? MouseState.Full : MouseState.Charging, s[1]);
            };
            next.Start();
        }

        [STAThread]
        static void Main(string[] args)
        {
            bool tour = args[0] == "Tour";
            MouseState state = tour ? MouseState.OnBattery : (MouseState)Enum.Parse(typeof(MouseState), args[0]);
            int percent = tour ? 82 : int.Parse(args[1]);
            Native.SetProcessDPIAware();
            Application.EnableVisualStyles();

            // A plain background, so nothing else on the desktop shows.
            Form back = new Form();
            back.FormBorderStyle = FormBorderStyle.None;
            back.ShowInTaskbar = false;
            back.StartPosition = FormStartPosition.Manual;
            back.Bounds = Screen.PrimaryScreen.WorkingArea;
            back.BackColor = Settings.DarkApps ? Color.FromArgb(0x14, 0x2A, 0x3C) : Color.FromArgb(0xB9, 0xD6, 0xEA);
            back.Show();

            Settings.SetTimeLeftOf("DeathAdder V3 Pro", "0001-01-01T00:00:00|0001-01-01T00:00:00|0|0|9|0|0|0|1.1");   // uses 9% a day, 1.1% an hour
            Settings.WarnAt = 0;            // no messages over the picture
            Settings.TellWhenFull = false;
            Panel panel = new Panel(true);
            Timer once = new Timer();
            once.Interval = 1500;
            once.Tick += delegate
            {
                once.Stop();
                Show(panel, state, percent);
                Call(panel, "ShowPanel");
                if (tour) Tour(panel, args[1]);
            };
            once.Start();
            Application.Run(panel);
        }
    }
}

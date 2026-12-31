// Opens the real app with a made up battery level, so its picture can be taken.
// Used by take.ps1. It is not part of the app people download.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace Squeak
{
    static class Demo
    {
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

        static void Set(Panel p, string field, object value) { typeof(Panel).GetField(field, Hidden).SetValue(p, value); }
        static void Call(Panel p, string method, params object[] args) { typeof(Panel).GetMethod(method, Hidden).Invoke(p, args); }

        [STAThread]
        static void Main(string[] args)
        {
            MouseState state = (MouseState)Enum.Parse(typeof(MouseState), args[0]);
            int percent = int.Parse(args[1]);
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

            Settings.SetTimeLeftOf("DeathAdder V3 Pro", "0001-01-01T00:00:00|0001-01-01T00:00:00|0|0|9");   // uses 9% a day
            Panel panel = new Panel(true);
            Timer once = new Timer();
            once.Interval = 1500;
            once.Tick += delegate
            {
                once.Stop();
                Set(panel, "checkAgain", false);
                List<Reading> all = new List<Reading>();
                all.Add(new Reading(state, percent, "DeathAdder V3 Pro", DateTime.Now));
                Call(panel, "Apply", all);
                Set(panel, "checking", true);   // stops it looking for a real mouse
                Call(panel, "ShowPanel");
            };
            once.Start();
            Application.Run(panel);
        }
    }
}

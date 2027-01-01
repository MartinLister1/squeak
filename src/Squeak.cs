// Squeak: shows your wireless mouse battery on the Windows taskbar.
// MIT licence. Not affiliated with or endorsed by Razer.
//
// Written in C# 5 on purpose, so build.cmd can compile it with the compiler
// that already ships inside Windows. Nothing else needs installing.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

[assembly: AssemblyTitle("Squeak")]
[assembly: AssemblyProduct("Squeak")]
[assembly: AssemblyDescription("Mouse battery on your taskbar")]
[assembly: AssemblyCopyright("Copyright 2026 Martin Lister. MIT licence.")]
[assembly: AssemblyVersion("1.4.0.0")]
[assembly: AssemblyFileVersion("1.4.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.7.2")]

namespace Squeak
{
    // ---------------------------------------------------------------- reading

    enum MouseState { Unknown, OnBattery, Charging, Full, Asleep, NotFound }

    sealed class Reading
    {
        public MouseState State;
        public int Percent;      // 0 to 100, or -1 when not known
        public string Name;
        public DateTime When;
        public bool TakesBatteries;

        public Reading(MouseState state, int percent, string name, DateTime when)
        {
            State = state; Percent = percent; Name = name; When = when;
        }
    }

    // One supported mouse, as Windows sees it over the cable or the receiver.
    sealed class Model
    {
        public readonly int ProductId;
        public readonly string Name;
        public readonly bool Wired;
        public readonly byte Transaction;   // a number each family of mice expects
        public readonly bool TakesBatteries;

        public Model(int productId, string name, bool wired, byte transaction = 0x1F, bool takesBatteries = false)
        {
            ProductId = productId; Name = name; Wired = wired; Transaction = transaction; TakesBatteries = takesBatteries;
        }
    }

    static class Models
    {
        public const int VendorId = 0x1532;

        // Checked against the OpenRazer driver in December 2026, apart from the
        // Basilisk V4 Pro and Naga V3 Pro, which come from razer-battery-report.
        // Only the DeathAdder V3 Pro has been tried with the real mouse so far.
        // Values: USB id, name, on its cable, transaction number, takes AA batteries.
        // Two old mice use one id for both ways of connecting. They are marked as
        // not on the cable, so that they get asked whether they are charging.
        public static readonly Model[] All =
        {
            new Model(0x0062, "Atheris", false, 0x1F, true),
            new Model(0x00D3, "Basilisk Mobile", true),
            new Model(0x00D4, "Basilisk Mobile", false),
            new Model(0x0086, "Basilisk Ultimate", true),
            new Model(0x0088, "Basilisk Ultimate", false),
            new Model(0x00AA, "Basilisk V3 Pro", true),
            new Model(0x00AB, "Basilisk V3 Pro", false),
            new Model(0x00CC, "Basilisk V3 Pro 35K", true),
            new Model(0x00CD, "Basilisk V3 Pro 35K", false),
            new Model(0x00D6, "Basilisk V3 Pro 35K Phantom Green", true),
            new Model(0x00D7, "Basilisk V3 Pro 35K Phantom Green", false),
            new Model(0x00B9, "Basilisk V3 X HyperSpeed", false, 0x1F, true),
            new Model(0x00E2, "Basilisk V4 Pro", true),
            new Model(0x00E3, "Basilisk V4 Pro", false),
            new Model(0x0083, "Basilisk X HyperSpeed", false, 0xFF, true),
            new Model(0x00DA, "Cobra HyperSpeed", true),
            new Model(0x00DB, "Cobra HyperSpeed", false),
            new Model(0x00AF, "Cobra Pro", true),
            new Model(0x00B0, "Cobra Pro", false),
            new Model(0x007C, "DeathAdder V2 Pro", true, 0x3F),
            new Model(0x007D, "DeathAdder V2 Pro", false, 0x3F),
            new Model(0x009C, "DeathAdder V2 X HyperSpeed", false, 0x1F, true),
            new Model(0x00C4, "DeathAdder V3 HyperSpeed", true),
            new Model(0x00C5, "DeathAdder V3 HyperSpeed", false),
            new Model(0x00B6, "DeathAdder V3 Pro", true),
            new Model(0x00C2, "DeathAdder V3 Pro", true),
            new Model(0x00B7, "DeathAdder V3 Pro", false),
            new Model(0x00C3, "DeathAdder V3 Pro", false),
            new Model(0x00BE, "DeathAdder V4 Pro", true),
            new Model(0x00BF, "DeathAdder V4 Pro", false),
            new Model(0x00B3, "HyperPolling mouse", false),
            new Model(0x0059, "Lancehead", true, 0x3F),
            new Model(0x005A, "Lancehead", false, 0x3F),
            new Model(0x0070, "Lancehead Wireless", true),
            new Model(0x006F, "Lancehead Wireless", false),
            new Model(0x0024, "Mamba 2012", true, 0xFF),
            new Model(0x0025, "Mamba 2012", false, 0xFF),
            new Model(0x0044, "Mamba Chroma", true, 0xFF),
            new Model(0x0045, "Mamba Chroma", false, 0xFF),
            new Model(0x0073, "Mamba Wireless", true, 0x3F),
            new Model(0x0072, "Mamba Wireless", false, 0x3F),
            new Model(0x001F, "Naga Epic", false, 0xFF),
            new Model(0x003E, "Naga Epic Chroma", true, 0xFF),
            new Model(0x003F, "Naga Epic Chroma", false, 0xFF),
            new Model(0x008F, "Naga Pro", true),
            new Model(0x0090, "Naga Pro", false),
            new Model(0x00B4, "Naga V2 HyperSpeed", false, 0x1F, true),
            new Model(0x00A7, "Naga V2 Pro", true),
            new Model(0x00A8, "Naga V2 Pro", false),
            new Model(0x00E7, "Naga V3 Pro", true),
            new Model(0x00E8, "Naga V3 Pro", false),
            new Model(0x0094, "Orochi V2", false, 0x1F, true),
            new Model(0x0032, "Ouroboros", false, 0xFF),
            new Model(0x0080, "Pro Click", true),
            new Model(0x0077, "Pro Click", false),
            new Model(0x009A, "Pro Click Mini", false, 0x1F, true),
            new Model(0x00D0, "Pro Click V2", true),
            new Model(0x00D1, "Pro Click V2", false),
            new Model(0x00C7, "Pro Click V2 Vertical", true),
            new Model(0x00C8, "Pro Click V2 Vertical", false),
            new Model(0x009E, "Viper Mini SE", true),
            new Model(0x009F, "Viper Mini SE", false),
            new Model(0x007A, "Viper Ultimate", true, 0xFF),
            new Model(0x007B, "Viper Ultimate", false, 0xFF),
            new Model(0x00A5, "Viper V2 Pro", true),
            new Model(0x00A6, "Viper V2 Pro", false),
            new Model(0x00B8, "Viper V3 HyperSpeed", false, 0x1F, true),
            new Model(0x00C0, "Viper V3 Pro", true),
            new Model(0x00C1, "Viper V3 Pro", false),
            new Model(0x00DE, "Viper V3 Pro SE", true),
            new Model(0x00DF, "Viper V3 Pro SE", false),
            new Model(0x00E5, "Viper V4 Pro", true),
            new Model(0x00E6, "Viper V4 Pro", false),
        };

        public static Model Find(int productId)
        {
            foreach (Model m in All) if (m.ProductId == productId) return m;
            return null;
        }
    }

    // A connected device that messages can be sent to. The tests use a fake one.
    interface IMousePort : IDisposable
    {
        Model Model { get; }
        bool Send(byte[] buffer);
        bool Receive(byte[] buffer);
    }

    // The message format. Every message is 90 bytes, plus a leading zero that
    // Windows wants. Offsets below include that leading zero.
    static class Protocol
    {
        public const int BufferLength = 91;
        const int Status = 1, Transaction = 2, Size = 6, Class = 7, Id = 8, Args = 9, Crc = 89;
        const byte PowerClass = 0x07, GetLevel = 0x80, GetCharging = 0x84;
        const byte NotReady = 0x00, Busy = 0x01, Ok = 0x02;

        public static byte[] BuildRequest(byte transaction, byte commandClass, byte commandId)
        {
            byte[] b = new byte[BufferLength];
            b[Transaction] = transaction;
            b[Size] = 0x02;
            b[Class] = commandClass;
            b[Id] = commandId;
            b[Crc] = Checksum(b);
            return b;
        }

        public static byte Checksum(byte[] b)
        {
            byte crc = 0;
            for (int i = 3; i < Crc; i++) crc ^= b[i];
            return crc;
        }

        // Returns the value, or -1 if the mouse did not answer.
        static int Ask(IMousePort port, byte commandId, int waitMs)
        {
            for (int attempt = 0; attempt < 3; attempt++)
            {
                if (!port.Send(BuildRequest(port.Model.Transaction, PowerClass, commandId))) return -1;
                // Most mice answer within 60 ms. The slowest takes 400.
                for (int poll = 0; poll < 12; poll++)
                {
                    if (waitMs > 0) Thread.Sleep(waitMs);
                    byte[] reply = new byte[BufferLength];
                    if (!port.Receive(reply)) break;
                    // Synapse talks to the mouse the same way, so make sure this
                    // is the answer to our question and not to one of its own.
                    bool ours = reply[Class] == PowerClass && reply[Id] == commandId;
                    if (!ours || reply[Status] == NotReady || reply[Status] == Busy) continue;
                    if (reply[Status] == Ok) return reply[Args + 1];
                    break;   // the mouse is asleep, or does not know the question
                }
            }
            return -1;
        }

        const string AnyDongle = "HyperPolling mouse";

        // Reads every mouse that is connected, one result for each.
        public static List<Reading> ReadAll(IList<IMousePort> ports, DateTime now, int waitMs)
        {
            // The same mouse can be there twice, on its cable and its receiver.
            List<string> names = new List<string>();
            foreach (IMousePort p in ports) if (!names.Contains(p.Model.Name)) names.Add(p.Model.Name);

            List<Reading> found = new List<Reading>();
            bool answered = false;
            foreach (string name in names)
            {
                Reading r = ReadOne(ports, name, now, waitMs);
                answered |= r.Percent >= 0;
                found.Add(r);
            }

            // A mouse on the HyperPolling dongle can also be there under its own
            // name, on its cable or its old receiver. Only one of them answers.
            if (answered && names.Contains(AnyDongle)) found.RemoveAll(delegate(Reading r) { return r.State == MouseState.Asleep; });
            if (found.Count == 0) found.Add(new Reading(MouseState.NotFound, -1, null, now));
            return found;
        }

        static Reading ReadOne(IList<IMousePort> ports, string name, DateTime now, int waitMs)
        {
            // The cable goes first. While it is plugged in, the receiver is
            // still there but the mouse no longer answers through it.
            foreach (bool wired in new bool[] { true, false })
                foreach (IMousePort p in ports)
                {
                    if (p.Model.Name != name || p.Model.Wired != wired) continue;
                    int raw = Ask(p, GetLevel, waitMs);
                    if (raw <= 0) continue;   // a sleeping mouse can answer with zero
                    int percent = Math.Max(1, (int)Math.Round(raw * 100.0 / 255.0));
                    bool plugged = p.Model.Wired || (!p.Model.TakesBatteries && Ask(p, GetCharging, waitMs) == 1);
                    MouseState state = !plugged ? MouseState.OnBattery
                        : percent >= 100 ? MouseState.Full : MouseState.Charging;
                    return new Reading(state, percent, name, now) { TakesBatteries = p.Model.TakesBatteries };
                }
            return new Reading(MouseState.Asleep, -1, name, now);
        }

        // The icon has room for one mouse, so it shows the one with least left.
        // A sleeping mouse only gets it when they are all asleep.
        public static Reading Lowest(IList<Reading> all)
        {
            Reading best = all[0];
            foreach (Reading r in all)
            {
                bool awake = r.State != MouseState.Asleep, bestAwake = best.State != MouseState.Asleep;
                if (r.Percent < 0 || (bestAwake && !awake && best.Percent >= 0)) continue;
                if (best.Percent < 0 || (awake && !bestAwake) || r.Percent < best.Percent) best = r;
            }
            return best;
        }
    }

    // The Windows side: finds the mouse and passes messages to it.
    sealed class HidPort : IMousePort
    {
        readonly SafeFileHandle handle;
        readonly Model model;

        HidPort(SafeFileHandle handle, Model model) { this.handle = handle; this.model = model; }

        public Model Model { get { return model; } }
        public bool Send(byte[] b) { return Native.HidD_SetFeature(handle, b, b.Length); }
        public bool Receive(byte[] b) { return Native.HidD_GetFeature(handle, b, b.Length); }
        public void Dispose() { handle.Dispose(); }

        public static List<IMousePort> OpenAll(StringBuilder log)
        {
            List<IMousePort> found = new List<IMousePort>();
            Guid hid;
            Native.HidD_GetHidGuid(out hid);
            IntPtr set = Native.SetupDiGetClassDevs(ref hid, IntPtr.Zero, IntPtr.Zero, 0x12);
            if (set == new IntPtr(-1)) return found;
            try
            {
                Native.InterfaceData data = new Native.InterfaceData();
                data.Size = Marshal.SizeOf(typeof(Native.InterfaceData));
                for (int i = 0; Native.SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref hid, i, ref data); i++)
                {
                    string path = GetPath(set, ref data);
                    if (path == null || path.IndexOf("vid_1532", StringComparison.OrdinalIgnoreCase) < 0) continue;

                    // Asking for no read or write access is what lets this work
                    // while Windows itself is using the mouse.
                    SafeFileHandle h = Native.CreateFile(path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                    if (h.IsInvalid) { h.Dispose(); continue; }

                    Native.Attributes a = new Native.Attributes();
                    a.Size = Marshal.SizeOf(typeof(Native.Attributes));
                    bool gotIds = Native.HidD_GetAttributes(h, ref a);
                    int length = gotIds ? FeatureLength(h) : 0;
                    if (log != null)
                        log.AppendLine(string.Format("Device {0:X4}:{1:X4}, message length {2}", a.VendorId, a.ProductId, length));

                    Model m = gotIds && a.VendorId == Models.VendorId ? Models.Find(a.ProductId) : null;
                    if (m != null && length == Protocol.BufferLength) found.Add(new HidPort(h, m));
                    else h.Dispose();
                }
            }
            finally { Native.SetupDiDestroyDeviceInfoList(set); }
            return found;
        }

        static string GetPath(IntPtr set, ref Native.InterfaceData data)
        {
            int needed;
            Native.SetupDiGetDeviceInterfaceDetail(set, ref data, IntPtr.Zero, 0, out needed, IntPtr.Zero);
            if (needed <= 0) return null;
            IntPtr buffer = Marshal.AllocHGlobal(needed);
            try
            {
                Marshal.WriteInt32(buffer, IntPtr.Size == 8 ? 8 : 6);
                if (!Native.SetupDiGetDeviceInterfaceDetail(set, ref data, buffer, needed, out needed, IntPtr.Zero)) return null;
                return Marshal.PtrToStringUni(new IntPtr(buffer.ToInt64() + 4));
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }

        static int FeatureLength(SafeFileHandle h)
        {
            IntPtr parsed;
            if (!Native.HidD_GetPreparsedData(h, out parsed)) return 0;
            try
            {
                Native.Caps caps;
                return Native.HidP_GetCaps(parsed, out caps) == 0x00110000 ? caps.FeatureLength : 0;
            }
            finally { Native.HidD_FreePreparsedData(parsed); }
        }
    }

    // ---------------------------------------------------------------- drawing

    // Everything the panel shows.
    sealed class View
    {
        public Reading Main;
        public DateTime LastSeen;
        public string TimeLeft;          // null when not known
        public readonly List<Reading> Others = new List<Reading>();
    }

    static class Look
    {
        public const int NormalLowAt = 20, MiddleAt = 40;

        // Red starts where the warning is set. With no warning it starts at 20%.
        public static int LowAt = NormalLowAt;

        static readonly Color Green = Color.FromArgb(0x16, 0x8A, 0x3E);
        static readonly Color Amber = Color.FromArgb(0xFF, 0xB9, 0x00);
        static readonly Color Red = Color.FromArgb(0xD1, 0x34, 0x38);
        static readonly Color Blue = Color.FromArgb(0x00, 0x78, 0xD4);
        static readonly Color Yellow = Color.FromArgb(0xFF, 0xE7, 0x8A);   // the lightning bolt, kept soft
        static readonly Color Gold = Color.FromArgb(0xD9, 0xA0, 0x1E);     // the same on a light background
        static readonly Color Grey = Color.FromArgb(0x6B, 0x6B, 0x6B);

        public static Color Fill(MouseState state, int percent)
        {
            if (percent < 0) return Grey;
            if (state == MouseState.Charging) return Blue;
            if (state == MouseState.Full) return Green;
            if (percent <= LowAt) return Red;
            if (percent <= MiddleAt) return Amber;
            return Green;
        }

        public static Color Ink(Color fill) { return fill == Amber ? Color.FromArgb(0x1B, 0x1B, 0x1B) : Color.White; }

        public static string Describe(MouseState state, int percent, DateTime lastSeen, bool takesBatteries)
        {
            switch (state)
            {
                case MouseState.Charging: return "Charging";
                case MouseState.Full: return "Full, you can unplug it";
                case MouseState.Asleep:
                    return percent < 0 ? "Asleep. Give it a wiggle" : "Asleep. Last checked " + lastSeen.ToString("HH:mm");
                case MouseState.NotFound: return "Can't find your mouse";
                case MouseState.Unknown: return "Checking";
                default:
                    if (percent <= LowAt) return takesBatteries ? "Low, change the battery" : "Low, plug it in";
                    if (percent <= MiddleAt) return "Getting low";
                    return "Good";
            }
        }

        public static GraphicsPath Rounded(RectangleF r, float radius)
        {
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            GraphicsPath p = new GraphicsPath();
            if (d < 0.1f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // A mouse seen from above, in three parts: two buttons and a body that is
        // a little wider, so there is room for the number.
        sealed class MouseParts : IDisposable
        {
            public readonly GraphicsPath LeftButton = new GraphicsPath();
            public readonly GraphicsPath RightButton = new GraphicsPath();
            public readonly GraphicsPath Body = new GraphicsPath();

            // seam is where the buttons end at the sides, dip is how far that
            // line curves down in the middle, and gap is the space below it.
            public MouseParts(RectangleF r, float seam, float dip, float gap, float slit)
            {
                float w = r.Width, h = r.Height, middle = r.X + w / 2, inset = w * 0.054f;
                AddButton(LeftButton, middle - slit / 2, r.X + inset, r.Y, seam, dip, h);
                AddButton(RightButton, middle + slit / 2, r.Right - inset, r.Y, seam, dip, h);

                float top = r.Y + seam + gap, bend = top + dip * 4 / 3;
                float left = r.X + inset, right = r.Right - inset;
                float widest = r.Y + h * 0.71f, bottom = r.Bottom;
                Body.AddBezier(left, top, left + w * 0.28f, bend, right - w * 0.28f, bend, right, top);
                Body.AddBezier(right, top, right, top + h * 0.10f, r.Right, widest - h * 0.13f, r.Right, widest);
                Body.AddBezier(r.Right, widest, r.Right, bottom - h * 0.10f, middle + w * 0.33f, bottom, middle, bottom);
                Body.AddBezier(middle, bottom, middle - w * 0.33f, bottom, r.X, bottom - h * 0.10f, r.X, widest);
                Body.AddBezier(r.X, widest, r.X, widest - h * 0.13f, left, top + h * 0.10f, left, top);
                Body.CloseFigure();
            }

            static void AddButton(GraphicsPath p, float inner, float outer, float y, float seam, float dip, float h)
            {
                float across = outer - inner;
                p.AddBezier(inner, y, inner + across * 0.62f, y, outer, y + Math.Min(h * 0.13f, seam * 0.4f), outer, y + seam);
                p.AddBezier(outer, y + seam, outer - across * 0.3f, y + seam + dip * 0.7f, inner + across * 0.3f, y + seam + dip, inner, y + seam + dip);
                p.CloseFigure();
            }

            public void Fill(Graphics g, Color body, Color buttons)
            {
                using (SolidBrush b = new SolidBrush(body)) g.FillPath(b, Body);
                using (SolidBrush b = new SolidBrush(buttons)) { g.FillPath(b, LeftButton); g.FillPath(b, RightButton); }
            }

            public void Dispose() { LeftButton.Dispose(); RightButton.Dispose(); Body.Dispose(); }
        }

        static void DrawWheel(Graphics g, float middle, float top, float w, float h, Color c)
        {
            using (GraphicsPath p = Rounded(new RectangleF(middle - w / 2, top, w, h), w / 2))
            using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
        }

        // What you see when you hover. Windows allows 63 characters.
        public static string Tooltip(View view, string what)
        {
            if (view.Main.Percent < 0) return what;
            string text = (view.Others.Count > 0 ? view.Main.Name : "Mouse battery") + " " + view.Main.Percent + "%\n" + what;
            foreach (Reading other in view.Others)
            {
                string line = other.Percent < 0 ? "" : "\n" + other.Name + " " + other.Percent + "%";
                if (text.Length + line.Length <= 63) text += line;
            }
            return text.Length <= 63 ? text : text.Substring(0, 63);
        }

        public static bool PluggedIn(MouseState state) { return state == MouseState.Charging || state == MouseState.Full; }

        // A lightning bolt that fills the given box. The corners sit on fifths
        // and quarters, so in a box of 4 by 5 they land on whole pixels.
        static void DrawBolt(Graphics g, RectangleF r, Color c)
        {
            float[] x = { 2, 4, 3, 4, 1, 0, 1, 0 }, y = { 0, 0, 2, 2, 5, 5, 3, 3 };
            PointF[] points = new PointF[x.Length];
            for (int i = 0; i < x.Length; i++) points[i] = new PointF(r.X + r.Width * x[i] / 4, r.Y + r.Height * y[i] / 5);
            using (SolidBrush b = new SolidBrush(c)) g.FillPolygon(b, points);
        }

        static Color Lighter(Color c, float t = 0.28f)
        {
            return Color.FromArgb(c.R + (int)((255 - c.R) * t), c.G + (int)((255 - c.G) * t), c.B + (int)((255 - c.B) * t));
        }

        // Taskbar icons can be 16 pixels wide, so every edge sits on a whole
        // pixel and the number uses the sizes that Windows fonts are tuned for.
        // The curve and the wheel only appear once there is room for them.
        public static void DrawMouse(Graphics g, int size, MouseState state, int percent, string font)
        {
            Color fill = Fill(state, percent);
            bool roomy = size >= 32;
            int buttons = (int)Math.Round(size * 0.3125);
            int slit = 2 * Math.Max(1, (int)Math.Round(size / 32.0));

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            // On the cable, a bolt takes the place of the gap between the buttons.
            // The buttons lose most of their lighter shade, so it can stay small and pale.
            bool bolt = PluggedIn(state) && percent >= 0;
            using (MouseParts parts = new MouseParts(new RectangleF(0, 0, size, size), buttons - (roomy ? size / 32 : 0),
                roomy ? size * 0.03f : 0, roomy ? size / 32 : 0, bolt ? 0 : slit))
                parts.Fill(g, fill, Lighter(fill, bolt ? 0.08f : 0.28f));
            if (bolt)
            {
                int boltW = 2 * (int)Math.Round(size / 8.0), boltH = buttons;
                DrawBolt(g, new RectangleF((size - boltW) / 2, 0, boltW, boltH), Yellow);
            }

            string text = percent < 0 ? "?" : percent.ToString(CultureInfo.InvariantCulture);
            // Three digits only fit in a narrower font. It is part of Windows 10
            // and 11, and Windows picks another by itself if it is missing.
            if (text.Length > 2) font = "Bahnschrift";
            const float capital = 0.7f;     // height of a digit, as a share of the font size
            g.PixelOffsetMode = PixelOffsetMode.Default;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            for (int px = size; px >= 6; px--)
            {
                using (Font f = new Font(font, px, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    float width = g.MeasureString(text, f, PointF.Empty, StringFormat.GenericTypographic).Width;
                    if (px > 6 && (width > size - 1.5f || px * capital > size * 0.56f)) continue;
                    float ascent = f.FontFamily.GetCellAscent(FontStyle.Bold) * px / (float)f.FontFamily.GetEmHeight(FontStyle.Bold);
                    float baseline = (float)Math.Floor((size + buttons + px * capital) / 2);
                    using (SolidBrush ink = new SolidBrush(Ink(fill)))
                        g.DrawString(text, f, ink, (float)Math.Round((size - width) / 2), baseline - ascent, StringFormat.GenericTypographic);
                    return;
                }
            }
        }

        public static Bitmap TrayBitmap(int size, MouseState state, int percent, string font)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
                DrawMouse(g, size, state, percent, font);
            return bmp;
        }

        const int PanelTop = 128, PanelLine = 21;

        // The usual height, and a line more for each extra thing to say.
        public static int PanelHeight(View view)
        {
            int height = PanelTop;
            if (view.TimeLeft != null) height += PanelLine;
            if (view.Others.Count > 0) height += view.Others.Count * PanelLine + 4;
            return height;
        }

        public static void DrawPanel(Graphics g, Size size, float scale, bool dark, View view, string font)
        {
            Reading shown = view.Main;
            DateTime lastSeen = view.LastSeen;
            Color back = dark ? Color.FromArgb(0x2B, 0x2B, 0x2B) : Color.FromArgb(0xF9, 0xF9, 0xF9);
            Color ink = dark ? Color.White : Color.FromArgb(0x1B, 0x1B, 0x1B);
            Color soft = dark ? Color.FromArgb(0xC8, 0xC8, 0xC8) : Color.FromArgb(0x5A, 0x5A, 0x5A);
            Color track = dark ? Color.FromArgb(0x48, 0x48, 0x48) : Color.FromArgb(0xDC, 0xDC, 0xDC);
            g.Clear(back);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            float pad = 18 * scale;
            string big = shown.Percent < 0 ? "?" : shown.Percent + "%";
            using (Font nameFont = new Font(font, 13 * scale, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font bigFont = new Font(font, 38 * scale, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font stateFont = new Font(font, 14 * scale, FontStyle.Regular, GraphicsUnit.Pixel))
            using (SolidBrush inkBrush = new SolidBrush(ink))
            using (SolidBrush softBrush = new SolidBrush(soft))
            {
                StringFormat f = StringFormat.GenericTypographic;
                g.DrawString(shown.Name ?? "Mouse", nameFont, softBrush, pad, 16 * scale, f);
                g.DrawString(big, bigFont, inkBrush, pad, 34 * scale, f);
                string words = Describe(shown.State, shown.Percent, lastSeen, shown.TakesBatteries);
                g.DrawString(words, stateFont, inkBrush, pad, 92 * scale, f);
                if (PluggedIn(shown.State))
                {
                    float after = pad + g.MeasureString(words, stateFont, PointF.Empty, f).Width + 6 * scale;
                    DrawBolt(g, new RectangleF(after, 95.5f * scale, 8 * scale, 12 * scale), dark ? Yellow : Gold);
                }

                // The same mouse, filling up from the bottom like a battery.
                float h = PanelTop * scale - pad * 2, w = (float)Math.Round(h * 0.71f);
                RectangleF r = new RectangleF(size.Width - pad - w, pad, w, h);
                using (MouseParts parts = new MouseParts(r, h * 0.37f, h * 0.05f, h * 0.03f, 2.5f * scale))
                {
                    parts.Fill(g, track, Lighter(track, dark ? 0.12f : 0.35f));
                    if (shown.Percent > 0)
                    {
                        Color fill = Fill(shown.State, shown.Percent);
                        float level = (float)Math.Round(h * shown.Percent / 100f);
                        Region before = g.Clip;
                        g.SetClip(new RectangleF(r.X - 1, r.Bottom - level, w + 2, level + 1));
                        parts.Fill(g, fill, Lighter(fill));
                        g.Clip = before;
                    }
                }
                float middle = r.X + w / 2;
                DrawWheel(g, middle, r.Y + h * 0.13f, 9 * scale, h * 0.17f, back);
                DrawWheel(g, middle, r.Y + h * 0.13f + 2 * scale, 5 * scale, h * 0.17f - 4 * scale, soft);

                float y = 112 * scale;
                if (view.TimeLeft != null)
                {
                    g.DrawString(view.TimeLeft, nameFont, softBrush, pad, y, f);
                    y += PanelLine * scale;
                }
                y += 6 * scale;
                foreach (Reading other in view.Others)
                {
                    using (SolidBrush dot = new SolidBrush(Fill(other.State, other.Percent)))
                        g.FillEllipse(dot, pad, y + 5 * scale, 8 * scale, 8 * scale);
                    g.DrawString(other.Name + "  " + (other.Percent < 0 ? "asleep" : other.Percent + "%"), nameFont, inkBrush, pad + 15 * scale, y, f);
                    y += PanelLine * scale;
                }
            }
        }
    }

    // ---------------------------------------------------------------- the app

    // The right click menu, in the same light or dark colours as the panel.
    sealed class MenuColours : ProfessionalColorTable
    {
        readonly Color back, hover, line;

        public MenuColours(bool dark)
        {
            back = dark ? Color.FromArgb(0x2B, 0x2B, 0x2B) : Color.FromArgb(0xF9, 0xF9, 0xF9);
            hover = dark ? Color.FromArgb(0x3D, 0x3D, 0x3D) : Color.FromArgb(0xE9, 0xE9, 0xE9);
            line = dark ? Color.FromArgb(0x48, 0x48, 0x48) : Color.FromArgb(0xDC, 0xDC, 0xDC);
        }

        public override Color ToolStripDropDownBackground { get { return back; } }
        public override Color ImageMarginGradientBegin { get { return back; } }
        public override Color ImageMarginGradientMiddle { get { return back; } }
        public override Color ImageMarginGradientEnd { get { return back; } }
        public override Color MenuItemSelected { get { return hover; } }
        public override Color MenuItemBorder { get { return hover; } }
        public override Color MenuBorder { get { return line; } }
        public override Color SeparatorDark { get { return line; } }
        public override Color SeparatorLight { get { return back; } }
    }

    sealed class MenuLook : ToolStripProfessionalRenderer
    {
        readonly Color ink;

        public MenuLook(bool dark) : base(new MenuColours(dark))
        {
            ink = dark ? Color.White : Color.FromArgb(0x1B, 0x1B, 0x1B);
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { e.TextColor = ink; base.OnRenderItemText(e); }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { e.ArrowColor = ink; base.OnRenderArrow(e); }

        // A plain tick, drawn to match the text.
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Rectangle r = e.ImageRectangle;
            float x = r.X + r.Width / 2f, y = r.Y + r.Height / 2f, u = r.Height / 16f;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(ink, 1.6f * u))
                e.Graphics.DrawLines(pen, new PointF[] { new PointF(x - 4 * u, y), new PointF(x - u, y + 3 * u), new PointF(x + 5 * u, y - 4 * u) });
        }
    }

    // Decides when to warn, so each low spell gives one warning and not dozens.
    sealed class LowWarning
    {
        bool warned;

        public bool ShouldWarn(Reading r)
        {
            if (r.State == MouseState.Charging || r.State == MouseState.Full) { warned = false; return false; }
            if (r.State != MouseState.OnBattery) return false;
            if (r.Percent > Look.LowAt + 5) warned = false;
            if (r.Percent > Look.LowAt || warned) return false;
            warned = true;
            return true;
        }
    }

    // Learns how fast a mouse uses its battery and works out what is left.
    // Days count everything, so nights and days off are part of it. Hours
    // count only the time the mouse is awake.
    sealed class TimeLeft
    {
        const int EnoughDrop = 5;        // percent
        const double EnoughDays = 0.5, EnoughHours = 3;

        DateTime started = DateTime.MinValue, changed;
        int from, last;
        double before;                   // percent a day, from earlier charges

        int used;                        // percent used while Squeak was running
        double awake, awakeThen;         // hours awake, now and when the percent last changed
        double beforeHour;               // percent an hour, from earlier charges
        DateTime lastAwake = DateTime.MinValue;
        bool wasClosed;                  // no idea how long it was awake before this

        public void Add(Reading r)
        {
            if (Look.PluggedIn(r.State)) { Finish(); return; }
            if (r.State != MouseState.OnBattery) { lastAwake = DateTime.MinValue; return; }

            bool running = started != DateTime.MinValue;
            if (running && (r.Percent > last + 3 || r.When < changed)) { Finish(); running = false; }   // charged while Squeak was closed
            if (!running) { started = changed = r.When; from = last = r.Percent; }

            // Squeak looks every 30 seconds. A longer gap means the PC was off.
            TimeSpan gap = r.When - lastAwake;
            if (lastAwake != DateTime.MinValue && gap > TimeSpan.Zero && gap < TimeSpan.FromMinutes(2)) awake += gap.TotalHours;
            lastAwake = r.When;

            if (r.Percent != last)
            {
                if (!wasClosed) used += last - r.Percent;
                awakeThen = awake;
                changed = r.When;
                last = r.Percent;
            }
            wasClosed = false;
        }

        void Finish()
        {
            before = PerDay();
            beforeHour = PerHour();
            started = lastAwake = DateTime.MinValue;
            used = 0;
            awake = awakeThen = 0;
        }

        double PerDay()
        {
            if (started == DateTime.MinValue) return before;
            return Rate(from - last, (changed - started).TotalDays, EnoughDays, before);
        }

        double PerHour() { return Rate(used, awakeThen, EnoughHours, beforeHour); }

        // Averaged with earlier charges, so one odd day does not swing it.
        static double Rate(int drop, double time, double enough, double earlier)
        {
            if (drop < EnoughDrop || time < enough) return earlier;
            return earlier > 0 ? (earlier + drop / time) / 2 : drop / time;
        }

        // Null until there is enough to go on.
        public string Describe(int percent)
        {
            if (percent < 0) return null;
            string days = Days(percent), hours = Hours(percent);
            if (hours == null) return days;
            return days == null ? "About " + hours + " left" : days + ", " + hours;
        }

        string Days(int percent)
        {
            double rate = PerDay();
            if (rate <= 0) return null;
            double days = percent / rate;
            if (days < 1) return "Less than a day left";
            if (days > 31) return "Over a month left";
            int whole = (int)Math.Round(days);
            return whole == 1 ? "About a day left" : "About " + whole + " days left";
        }

        string Hours(int percent)
        {
            double rate = PerHour();
            if (rate <= 0) return null;
            double hours = percent / rate;
            int whole = hours > 20 ? (int)Math.Round(hours / 5) * 5 : Math.Max(1, (int)Math.Round(hours));
            return whole == 1 ? "1 hour of use" : whole + " hours of use";
        }

        public string Save()
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            return string.Join("|", started.ToString("o", c), changed.ToString("o", c), from.ToString(c), last.ToString(c), before.ToString("R", c),
                used.ToString(c), awake.ToString("F1", c), awakeThen.ToString("F2", c), beforeHour.ToString("R", c));
        }

        public static TimeLeft Load(string saved)
        {
            TimeLeft t = new TimeLeft();
            string[] p = (saved ?? "").Split('|');
            DateTime started, changed;
            int from, last, used;
            double before, awake, awakeThen, beforeHour;
            if (p.Length < 5 || !Read(p[0], out started) || !Read(p[1], out changed) || !Read(p[2], out from)
                || !Read(p[3], out last) || !Read(p[4], out before)) return t;
            t.started = started; t.changed = changed; t.from = from; t.last = last; t.before = before;
            t.wasClosed = true;

            // Versions before 1.4.0 did not count hours.
            if (p.Length == 9 && Read(p[5], out used) && Read(p[6], out awake) && Read(p[7], out awakeThen) && Read(p[8], out beforeHour))
            {
                t.used = used; t.awake = awake; t.awakeThen = awakeThen; t.beforeHour = beforeHour;
            }
            return t;
        }

        static bool Read(string s, out DateTime v) { return DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out v); }
        static bool Read(string s, out int v) { return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v); }
        static bool Read(string s, out double v) { return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v); }
    }

    // One message when a charge finishes. Nothing if it was already full.
    sealed class FullMessage
    {
        bool wasCharging;

        public bool ShouldTell(Reading r)
        {
            if (r.State == MouseState.Charging) { wasCharging = true; return false; }
            if (r.State == MouseState.OnBattery) wasCharging = false;
            if (r.State != MouseState.Full || !wasCharging) return false;
            wasCharging = false;
            return true;
        }
    }

    // Looks for a newer version on GitHub. Only used if Check for updates is on,
    // and it is the only part of Squeak that goes online. It asks for one
    // address and sends nothing about the person, the PC or the mouse.
    static class Updates
    {
        public const string Page = "https://github.com/MartinLister1/squeak/releases/latest";

        // GitHub answers with the address of the newest release, which has the
        // version in it. Nothing is downloaded.
        public static Version Newest()
        {
            HttpWebRequest ask = (HttpWebRequest)WebRequest.Create(Page);
            ask.Method = "HEAD";
            ask.AllowAutoRedirect = false;
            ask.UserAgent = "Squeak";
            ask.Timeout = 15000;
            using (WebResponse answer = ask.GetResponse()) return FromAddress(answer.Headers["Location"]);
        }

        public static Version FromAddress(string address)
        {
            Match m = Regex.Match(address ?? "", @"/releases/tag/v([0-9]{1,4}\.[0-9]{1,4}\.[0-9]{1,4})$");
            return m.Success ? new Version(m.Groups[1].Value) : null;
        }

        public static bool IsNewer(string found, string mine)
        {
            Version v;
            return Version.TryParse(found, out v) && v > new Version(mine);
        }

        // Once a day. A date in the future means the clock was wrong.
        public static bool Due(DateTime last, DateTime now) { return last > now || now - last >= TimeSpan.FromDays(1); }
    }

    static class Settings
    {
        const string Key = @"HKEY_CURRENT_USER\Software\Squeak";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static int LastPercent
        {
            get { object v = Registry.GetValue(Key, "LastPercent", -1); return v is int ? (int)v : -1; }
            set { Registry.SetValue(Key, "LastPercent", value, RegistryValueKind.DWord); }
        }

        public static DateTime LastSeen
        {
            get
            {
                DateTime t;
                return DateTime.TryParse(Registry.GetValue(Key, "LastSeen", "") as string, CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out t) ? t : DateTime.Now;
            }
            set { Registry.SetValue(Key, "LastSeen", value.ToString("o", CultureInfo.InvariantCulture)); }
        }

        // The last known level of each mouse, for while it sleeps.
        public static int LastPercentOf(string name)
        {
            object v = Registry.GetValue(Key + @"\Mice", name ?? "", -1);
            return v is int ? (int)v : -1;
        }

        public static void SetLastPercentOf(string name, int percent)
        {
            if (LastPercentOf(name) != percent) Registry.SetValue(Key + @"\Mice", name, percent, RegistryValueKind.DWord);
        }

        public static string TimeLeftOf(string name)
        {
            return Registry.GetValue(Key + @"\TimeLeft", name, "") as string;
        }

        public static void SetTimeLeftOf(string name, string saved) { Registry.SetValue(Key + @"\TimeLeft", name, saved); }

        public static readonly int[] WarnLevels = { 10, 15, 20, 30, 0 };

        // The level that gives a warning, or 0 for never.
        public static int WarnAt
        {
            get
            {
                object v = Registry.GetValue(Key, "WarnAt", Look.NormalLowAt);
                return v is int && Array.IndexOf(WarnLevels, (int)v) >= 0 ? (int)v : Look.NormalLowAt;
            }
            set { Registry.SetValue(Key, "WarnAt", value, RegistryValueKind.DWord); }
        }

        public static bool TellWhenFull
        {
            get { object v = Registry.GetValue(Key, "TellWhenFull", 1); return !(v is int) || (int)v != 0; }
            set { Registry.SetValue(Key, "TellWhenFull", value ? 1 : 0, RegistryValueKind.DWord); }
        }

        public static bool CheckForUpdates
        {
            get { object v = Registry.GetValue(Key, "CheckForUpdates", 0); return v is int && (int)v == 1; }
            set { Registry.SetValue(Key, "CheckForUpdates", value ? 1 : 0, RegistryValueKind.DWord); }
        }

        public static DateTime LastUpdateCheck
        {
            get
            {
                DateTime t;
                return DateTime.TryParse(Registry.GetValue(Key, "LastUpdateCheck", "") as string, CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out t) ? t : DateTime.MinValue;
            }
            set { Registry.SetValue(Key, "LastUpdateCheck", value.ToString("o", CultureInfo.InvariantCulture)); }
        }

        // The newest version there has been a message about.
        public static string ToldAbout
        {
            get { return Registry.GetValue(Key, "ToldAbout", "") as string ?? ""; }
            set { Registry.SetValue(Key, "ToldAbout", value); }
        }

        public static bool StartAtLogin
        {
            get { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("Squeak") != null; }
            set
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value) k.SetValue("Squeak", "\"" + Application.ExecutablePath + "\" --quiet");
                    else k.DeleteValue("Squeak", false);
                }
            }
        }

        public static bool DarkApps
        {
            get
            {
                object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
                return v is int && (int)v == 0;
            }
        }
    }

    sealed class Panel : Form
    {
        const string UiFont = "Segoe UI";
        const int CheckEveryMs = 30000;

        readonly bool quiet;
        readonly NotifyIcon tray = new NotifyIcon();
        readonly System.Windows.Forms.Timer regular = new System.Windows.Forms.Timer();
        readonly System.Windows.Forms.Timer soon = new System.Windows.Forms.Timer();
        readonly Queue<int> followUps = new Queue<int>();
        readonly Dictionary<string, LowWarning> lowWarnings = new Dictionary<string, LowWarning>();
        readonly Dictionary<string, TimeLeft> timeLeft = new Dictionary<string, TimeLeft>();
        readonly Dictionary<string, FullMessage> fullMessages = new Dictionary<string, FullMessage>();
        readonly float scale;

        View view = new View();
        readonly Dictionary<string, DateTime> seen = new Dictionary<string, DateTime>();
        DateTime hiddenAt = DateTime.MinValue;
        Rectangle area;
        bool messageIsUpdate, lookingForUpdate;
        DateTime nextUpdateTry = DateTime.MinValue;
        Icon currentIcon;
        bool checking, checkAgain, allowShow;

        public Panel(bool quiet)
        {
            this.quiet = quiet;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;

            Text = "Squeak";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            ClientSize = new Size((int)(270 * scale), (int)(128 * scale));

            // Show the last known number straight away. The real one replaces
            // it a moment later.
            UseWarnLevel();
            view.LastSeen = Settings.LastSeen;
            view.Main = new Reading(MouseState.Unknown, Settings.LastPercent, null, view.LastSeen);

            tray.ContextMenuStrip = BuildMenu();
            tray.MouseUp += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) TogglePanel(); };
            tray.BalloonTipClicked += delegate { if (messageIsUpdate) OpenReleases(); else ShowPanel(); };
            UpdateTray();
            tray.Visible = true;

            regular.Interval = CheckEveryMs;
            regular.Tick += delegate
            {
                Check();
                if (Settings.CheckForUpdates && DateTime.Now >= nextUpdateTry && Updates.Due(Settings.LastUpdateCheck, DateTime.Now)) LookForUpdate(false);
            };
            regular.Start();
            soon.Tick += delegate { soon.Stop(); Check(); NextFollowUp(); };

            SystemEvents.PowerModeChanged += OnPowerChange;
            if (Settings.StartAtLogin) Settings.StartAtLogin = true;   // keeps the path right if the exe has moved
        }

        // Keeps the panel hidden at startup but still creates its window, which
        // is what Windows tells about the cable being plugged in.
        protected override void SetVisibleCore(bool value)
        {
            if (!allowShow)
            {
                allowShow = true;
                if (!IsHandleCreated) CreateHandle();
                base.SetVisibleCore(false);
                Check();
                if (!quiet) BeginInvoke(new MethodInvoker(ShowPanel));
                return;
            }
            base.SetVisibleCore(value);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p = base.CreateParams;
                p.ExStyle |= 0x80;          // keep out of Alt+Tab
                p.ClassStyle |= 0x20000;    // small shadow
                return p;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { int round = 2; Native.DwmSetWindowAttribute(Handle, 33, ref round, 4); } catch (Exception) { }
        }

        ContextMenuStrip BuildMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = SystemFonts.MessageBoxFont;
            ToolStripMenuItem warn = new ToolStripMenuItem("Warn me at");
            foreach (int level in Settings.WarnLevels)
            {
                int chosen = level;
                ToolStripItem item = warn.DropDownItems.Add(level == 0 ? "Never" : level + "%");
                item.Tag = level;
                item.Click += delegate { Settings.WarnAt = chosen; UseWarnLevel(); UpdateTray(); Invalidate(); };
            }
            ToolStripMenuItem full = new ToolStripMenuItem("Tell me when it's full");
            ToolStripMenuItem login = new ToolStripMenuItem("Start at login");
            ToolStripMenuItem updates = new ToolStripMenuItem("Check for updates");
            menu.Items.Add("Check now", null, delegate { Check(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(warn);
            menu.Items.Add(full);
            menu.Items.Add(login);
            menu.Items.Add(updates);
            menu.Items.Add(new ToolStripSeparator());
            ToolStripItem version = menu.Items.Add("", null, delegate { OpenReleases(); });
            menu.Items.Add("Copy details for a bug report", null, delegate { CopyDetails(); });
            menu.Items.Add("Exit", null, delegate { tray.Visible = false; Application.Exit(); });
            foreach (ToolStripItem item in menu.Items)
                if (item is ToolStripMenuItem) item.Padding = new Padding(0, 3, 0, 3);
            full.Click += delegate { Settings.TellWhenFull = !Settings.TellWhenFull; };
            login.Click += delegate { Settings.StartAtLogin = !Settings.StartAtLogin; };
            updates.Click += delegate
            {
                Settings.CheckForUpdates = !Settings.CheckForUpdates;
                if (Settings.CheckForUpdates) LookForUpdate(true);
            };
            menu.Opening += delegate
            {
                menu.Renderer = new MenuLook(Settings.DarkApps);
                full.Checked = Settings.TellWhenFull;
                login.Checked = Settings.StartAtLogin;
                updates.Checked = Settings.CheckForUpdates;
                version.Text = Updates.IsNewer(Settings.ToldAbout, Program.Version)
                    ? "Get version " + Settings.ToldAbout + ", you have " + Program.Version
                    : "Version " + Program.Version + ", see releases";
            };
            warn.DropDownOpening += delegate
            {
                foreach (ToolStripMenuItem item in warn.DropDownItems) item.Checked = (int)item.Tag == Settings.WarnAt;
            };
            return menu;
        }

        static void UseWarnLevel() { Look.LowAt = Settings.WarnAt == 0 ? Look.NormalLowAt : Settings.WarnAt; }

        // ---- checking the mouse

        void Check()
        {
            if (checking) { checkAgain = true; return; }
            checking = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<Reading> all;
                try { all = ReadMice(null); }
                catch (Exception) { all = new List<Reading>(); all.Add(new Reading(MouseState.NotFound, -1, null, DateTime.Now)); }
                try { BeginInvoke(new MethodInvoker(delegate { Apply(all); })); }
                catch (InvalidOperationException) { }   // closing down
            });
        }

        static List<Reading> ReadMice(StringBuilder log)
        {
            List<IMousePort> ports = HidPort.OpenAll(log);
            try { return Protocol.ReadAll(ports, DateTime.Now, 40); }
            finally { foreach (IMousePort p in ports) p.Dispose(); }
        }

        void Apply(List<Reading> all)
        {
            checking = false;
            for (int i = 0; i < all.Count; i++)
            {
                Reading r = all[i];
                if (r.Percent >= 0) { Settings.SetLastPercentOf(r.Name, r.Percent); seen[r.Name] = r.When; }
                else if (r.State == MouseState.Asleep)
                {
                    // Asleep, so it is barely using power. Keep the last number.
                    int last = Settings.LastPercentOf(r.Name);
                    if (last < 0 && all.Count == 1) last = Settings.LastPercent;   // saved by an older version
                    all[i] = new Reading(r.State, last, r.Name, r.When) { TakesBatteries = r.TakesBatteries };
                }
            }

            View next = new View();
            next.Main = Protocol.Lowest(all);
            if (next.Main.Name == null || !seen.TryGetValue(next.Main.Name, out next.LastSeen)) next.LastSeen = view.LastSeen;
            foreach (Reading r in all) if (r != next.Main) next.Others.Add(r);
            if (next.Main.State != MouseState.Asleep && next.Main.Percent >= 0)
            {
                next.LastSeen = next.Main.When;
                if (next.Main.Percent != Settings.LastPercent) Settings.LastPercent = next.Main.Percent;
                Settings.LastSeen = next.LastSeen;
            }
            foreach (Reading r in all) Learn(r);
            if (next.Main.Name != null && !Look.PluggedIn(next.Main.State)) next.TimeLeft = Learn(next.Main).Describe(next.Main.Percent);
            view = next;
            UpdateTray();
            if (Visible) PlacePanel();
            Invalidate();

            foreach (Reading r in all) if (r.Name != null) Tell(r, all.Count > 1);
            if (checkAgain) { checkAgain = false; Check(); }
        }

        TimeLeft Learn(Reading r)
        {
            if (r.Name == null) return new TimeLeft();
            TimeLeft t;
            if (!timeLeft.TryGetValue(r.Name, out t)) timeLeft[r.Name] = t = TimeLeft.Load(Settings.TimeLeftOf(r.Name));
            string was = t.Save();
            t.Add(r);
            if (t.Save() != was) Settings.SetTimeLeftOf(r.Name, t.Save());
            return t;
        }

        void Say(int ms, string title, string text, ToolTipIcon icon, bool update = false)
        {
            messageIsUpdate = update;
            tray.ShowBalloonTip(ms, title, text, icon);
        }

        // Low and full messages. With two mice, they say which one.
        void Tell(Reading r, bool several)
        {
            if (!lowWarnings.ContainsKey(r.Name)) { lowWarnings[r.Name] = new LowWarning(); fullMessages[r.Name] = new FullMessage(); }
            string mouse = several ? r.Name : "Mouse";

            if (lowWarnings[r.Name].ShouldWarn(r) && Settings.WarnAt > 0)
                Say(10000, mouse + " battery at " + r.Percent + "%", r.TakesBatteries ? "Change it when you get a chance." : "Plug it in when you get a chance.", ToolTipIcon.Warning);

            if (fullMessages[r.Name].ShouldTell(r) && Settings.TellWhenFull)
                Say(5000, mouse + " fully charged", "You can unplug it.", ToolTipIcon.Info);
        }

        // Windows says when anything is plugged in or out. The mouse can take a
        // second or two to settle, so look now and a few more times after.
        void CheckNowAndSoon()
        {
            followUps.Clear();
            foreach (int ms in new int[] { 150, 500, 1200, 2500 }) followUps.Enqueue(ms);
            soon.Stop();
            NextFollowUp();
        }

        void NextFollowUp()
        {
            if (followUps.Count == 0) return;
            soon.Interval = followUps.Dequeue();
            soon.Start();
        }

        void OnPowerChange(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode != PowerModes.Resume) return;
            try { BeginInvoke(new MethodInvoker(CheckNowAndSoon)); } catch (InvalidOperationException) { }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0219) CheckNowAndSoon();                       // WM_DEVICECHANGE
            else if (m.Msg == Program.ShowMessage && m.Msg != 0) ShowPanel();   // opened a second time
            base.WndProc(ref m);
        }

        // ---- updates

        // asked is true when it was just turned on, so there is always an answer.
        void LookForUpdate(bool asked)
        {
            if (lookingForUpdate) return;
            lookingForUpdate = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                Version newest = null;
                try { newest = Updates.Newest(); }
                catch (Exception) { }   // offline, or GitHub is down
                try { BeginInvoke(new MethodInvoker(delegate { TellUpdate(newest, asked); })); }
                catch (InvalidOperationException) { }   // closing down
            });
        }

        void TellUpdate(Version newest, bool asked)
        {
            lookingForUpdate = false;
            if (!Settings.CheckForUpdates) return;   // turned off again while it looked
            if (newest == null)
            {
                nextUpdateTry = DateTime.Now.AddHours(1);
                if (asked) Say(5000, "Could not reach GitHub", "Squeak will try again in an hour.", ToolTipIcon.Info);
                return;
            }
            Settings.LastUpdateCheck = DateTime.Now;
            string found = newest.ToString();
            if (!Updates.IsNewer(found, Program.Version))
            {
                if (asked) Say(5000, "You have the newest version", "Squeak will look again once a day.", ToolTipIcon.Info);
            }
            else if (asked || Settings.ToldAbout != found)
            {
                Settings.ToldAbout = found;
                Say(10000, "Squeak " + found + " is out", "Click here to see what is new and download it.", ToolTipIcon.Info, true);
            }
        }

        // Opens the page in the browser.
        static void OpenReleases()
        {
            try { Process.Start(Updates.Page); }
            catch (System.ComponentModel.Win32Exception) { }   // no browser set up
        }

        void CopyDetails()
        {
            StringBuilder s = new StringBuilder();
            s.AppendLine("Squeak " + Program.Version);
            s.AppendLine(Environment.OSVersion + ", " + (IntPtr.Size * 8) + " bit");
            try
            {
                foreach (Reading r in ReadMice(s)) s.AppendLine("Result: " + (r.Name ?? "none") + ", " + r.State + ", " + r.Percent);
            }
            catch (Exception ex) { s.AppendLine(ex.ToString()); }
            try
            {
                Clipboard.SetText(s.ToString());
                Say(4000, "Copied", "Paste it into your bug report.", ToolTipIcon.Info);
            }
            catch (ExternalException) { }
        }

        // ---- showing it

        void UpdateTray()
        {
            Icon icon;
            using (Bitmap bmp = Look.TrayBitmap(SystemInformation.SmallIconSize.Width, view.Main.State, view.Main.Percent, UiFont))
            {
                IntPtr h = bmp.GetHicon();
                using (Icon temp = Icon.FromHandle(h)) icon = (Icon)temp.Clone();
                Native.DestroyIcon(h);
            }
            tray.Icon = icon;
            if (currentIcon != null) currentIcon.Dispose();
            currentIcon = icon;

            string what = Look.Describe(view.Main.State, view.Main.Percent, view.LastSeen, view.Main.TakesBatteries);
            tray.Text = Look.Tooltip(view, what);
        }

        void TogglePanel()
        {
            // Clicking the icon first closes an open panel, because the panel
            // loses focus. Without this check the click would reopen it.
            if (Visible || (DateTime.UtcNow - hiddenAt).TotalMilliseconds < 250) { Hide(); return; }
            ShowPanel();
        }

        // Keeps the bottom right corner still when the height changes.
        void PlacePanel()
        {
            int gap = (int)(12 * scale);
            ClientSize = new Size(ClientSize.Width, (int)(Look.PanelHeight(view) * scale));
            Location = new Point(area.Right - Width - gap, area.Bottom - Height - gap);
        }

        void ShowPanel()
        {
            Check();
            // On the screen in use, which may not be the main one.
            area = Screen.FromPoint(Cursor.Position).WorkingArea;
            PlacePanel();
            Show();
            Native.SetForegroundWindow(Handle);
            Invalidate();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (Visible) { hiddenAt = DateTime.UtcNow; Hide(); }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) Hide();
            base.OnKeyDown(e);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); return; }
            tray.Visible = false;
            base.OnFormClosing(e);
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            Look.DrawPanel(e.Graphics, ClientSize, scale, Settings.DarkApps, view, UiFont);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                SystemEvents.PowerModeChanged -= OnPowerChange;
                tray.Dispose(); regular.Dispose(); soon.Dispose();
                if (currentIcon != null) currentIcon.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    static class Program
    {
        public static int ShowMessage;

        public static string Version { get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(3); } }

        [STAThread]
        static void Main(string[] args)
        {
            bool first;
            using (Mutex one = new Mutex(true, "Squeak.OnlyOne", out first))
            {
                ShowMessage = Native.RegisterWindowMessage("Squeak.Show");
                if (!first)
                {
                    // Already running, so ask that copy to show itself.
                    Native.AllowSetForegroundWindow(-1);
                    Native.PostMessage(new IntPtr(0xFFFF), ShowMessage, IntPtr.Zero, IntPtr.Zero);
                    return;
                }
                Native.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                try { Application.Run(new Panel(Array.IndexOf(args, "--quiet") >= 0)); }
                catch (Exception ex)
                {
                    // Never fail in silence. Ctrl+C copies the text of this box.
                    MessageBox.Show(ex.ToString(), "Squeak could not start", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                GC.KeepAlive(one);
            }
        }
    }

    // ---------------------------------------------------------------- Windows

    static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct InterfaceData { public int Size; public Guid Class; public int Flags; public IntPtr Reserved; }

        [StructLayout(LayoutKind.Sequential)]
        public struct Attributes { public int Size; public ushort VendorId, ProductId, Version; }

        [StructLayout(LayoutKind.Sequential)]
        public struct Caps
        {
            public ushort Usage, UsagePage, InputLength, OutputLength, FeatureLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 27)] public ushort[] Rest;
        }

        [DllImport("hid.dll")] public static extern void HidD_GetHidGuid(out Guid guid);
        [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] public static extern bool HidD_GetAttributes(SafeFileHandle h, ref Attributes a);
        [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] public static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr data);
        [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] public static extern bool HidD_FreePreparsedData(IntPtr data);
        [DllImport("hid.dll")] public static extern int HidP_GetCaps(IntPtr data, out Caps caps);
        [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] public static extern bool HidD_SetFeature(SafeFileHandle h, [In] byte[] b, int length);
        [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] public static extern bool HidD_GetFeature(SafeFileHandle h, [In, Out] byte[] b, int length);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr enumerator, IntPtr parent, int flags);
        [DllImport("setupapi.dll")]
        public static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr info, ref Guid g, int index, ref InterfaceData data);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
        public static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref InterfaceData data, IntPtr detail, int size, out int needed, IntPtr info);
        [DllImport("setupapi.dll")] public static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint mode, uint flags, IntPtr template);

        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int processId);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int RegisterWindowMessage(string name);
        [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, int message, IntPtr w, IntPtr l);
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int attribute, ref int value, int size);
    }
}

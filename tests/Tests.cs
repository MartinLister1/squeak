// Checks the parts that do not need a real mouse. Run with tests\run.cmd.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace Squeak
{
    sealed class FakePort : IMousePort
    {
        readonly Model model;
        readonly Queue<byte[]> replies = new Queue<byte[]>();
        public int Sent;
        public byte Transaction;
        public int Level, Charging;
        public bool Silent, SendFails;

        public FakePort(int productId, int level, int charging) { model = Models.Find(productId); Level = level; Charging = charging; }
        public Model Model { get { return model; } }

        public void QueueReply(byte status, byte cls, byte id, byte value)
        {
            byte[] b = new byte[91]; b[1] = status; b[7] = cls; b[8] = id; b[10] = value; replies.Enqueue(b);
        }

        byte lastId;
        public bool Send(byte[] b) { Sent++; Transaction = b[2]; lastId = b[8]; return !SendFails; }

        public bool Receive(byte[] b)
        {
            if (replies.Count > 0) { replies.Dequeue().CopyTo(b, 0); return true; }
            b[7] = 0x07; b[8] = lastId;
            // A real mouse stays quiet when it gets the wrong transaction number.
            if (Silent || Transaction != model.Transaction) { b[1] = 0x04; return true; }
            b[1] = 0x02; b[10] = (byte)(lastId == 0x80 ? Level : Charging);
            return true;
        }

        public void Dispose() { }
    }

    static class Tests
    {
        static int failed, passed;

        static void Is(string name, object expected, object actual)
        {
            if (Equals(expected, actual)) { passed++; return; }
            failed++;
            Console.WriteLine("FAILED " + name + ": expected " + expected + ", got " + actual);
        }

        static List<Reading> ReadAll(params IMousePort[] ports) { return Protocol.ReadAll(new List<IMousePort>(ports), DateTime.Now, 0); }
        // Awake for some hours, looked at every 30 seconds, losing 1% an hour.
        static void Use(TimeLeft t, int percent, DateTime start, int hours)
        {
            for (int i = 0; i <= hours * 120; i++) t.Add(On(percent - i / 120, start.AddSeconds(30 * i)));
        }
        static Reading On(int percent, DateTime when) { return new Reading(MouseState.OnBattery, percent, "Mouse", when); }
        static Reading Read(params IMousePort[] ports) { return Protocol.Lowest(ReadAll(ports)); }
        static Reading At(MouseState s, int p) { return new Reading(s, p, null, DateTime.Now); }

        static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "online")
            {
                Version newest = Updates.Newest();
                Console.WriteLine("Newest release: " + newest);
                return newest == null ? 1 : 0;
            }

            byte[] q = Protocol.BuildRequest(0x1F, 0x07, 0x80);
            Is("request length", 91, q.Length);
            Is("request transaction", (byte)0x1F, q[2]);
            Is("request checksum", (byte)(0x02 ^ 0x07 ^ 0x80), q[89]);

            Reading r = Read(new FakePort(0xB7, 79, 0));
            Is("31 percent", 31, r.Percent);
            Is("on battery", MouseState.OnBattery, r.State);
            Is("name", "DeathAdder V3 Pro", r.Name);
            Is("charging flag", MouseState.Charging, Read(new FakePort(0xB7, 100, 1)).State);
            Is("cable means charging", MouseState.Charging, Read(new FakePort(0xB6, 100, 0)).State);
            Is("cable and full", MouseState.Full, Read(new FakePort(0xB6, 255, 1)).State);
            Is("full percent", 100, Read(new FakePort(0xB6, 255, 1)).Percent);

            FakePort sleepy = new FakePort(0xB7, 0, 0); sleepy.Silent = true;
            Is("no answer is asleep", MouseState.Asleep, Read(sleepy).State);
            Is("zero is asleep", MouseState.Asleep, Read(new FakePort(0xB7, 0, 0)).State);
            Is("nothing connected", MouseState.NotFound, Read().State);
            Is("cable wins over silent receiver", MouseState.Charging, Read(sleepy, new FakePort(0xB6, 90, 1)).State);
            FakePort broken = new FakePort(0xB6, 90, 1); broken.SendFails = true;
            Is("falls back to receiver", MouseState.OnBattery, Read(broken, new FakePort(0xB7, 90, 0)).State);

            FakePort busy = new FakePort(0xB7, 79, 0); busy.QueueReply(0x01, 0x07, 0x80, 0);
            Is("waits while busy", 31, Read(busy).Percent);
            FakePort mixed = new FakePort(0xB7, 79, 0); mixed.QueueReply(0x02, 0x00, 0x82, 200);
            Is("ignores answers meant for Synapse", 31, Read(mixed).Percent);

            FakePort older = new FakePort(0x7D, 79, 0);
            Is("older mouse", "DeathAdder V2 Pro", Read(older).Name);
            Is("older mouse gets its own number", (byte)0x3F, older.Transaction);
            HashSet<int> ids = new HashSet<int>();
            foreach (Model m in Models.All) Is("no repeated id " + m.ProductId.ToString("X4"), true, ids.Add(m.ProductId));

            // Every mouse on the list, on battery, charging and low.
            foreach (Model m in Models.All)
            {
                string id = m.Name + " " + m.ProductId.ToString("X4");
                Reading battery = Read(new FakePort(m.ProductId, 79, 0));
                Is(id + " level", 31, battery.Percent);
                Is(id + " state", m.Wired ? MouseState.Charging : MouseState.OnBattery, battery.State);
                Is(id + " charging", m.TakesBatteries ? MouseState.OnBattery : MouseState.Charging, Read(new FakePort(m.ProductId, 79, 1)).State);
                Is(id + " never both", false, m.Wired && m.TakesBatteries);
            }
            Is("low wording for AA", "Low, change the battery", Look.Describe(MouseState.OnBattery, 9, DateTime.Now, true));
            Is("low wording for cable", "Low, plug it in", Look.Describe(MouseState.OnBattery, 9, DateTime.Now, false));
            FakePort slow = new FakePort(0x62, 79, 0);
            for (int i = 0; i < 9; i++) slow.QueueReply(0x00, 0x07, 0x80, 0);
            Is("waits for a slow mouse", 31, Read(slow).Percent);

            Is("low is red", Look.Fill(MouseState.OnBattery, 5), Look.Fill(MouseState.OnBattery, 20));
            Is("21 is not red", false, Look.Fill(MouseState.OnBattery, 21) == Look.Fill(MouseState.OnBattery, 20));
            Is("41 is green", Look.Fill(MouseState.Full, 100), Look.Fill(MouseState.OnBattery, 41));
            Is("low but charging is blue", Look.Fill(MouseState.Charging, 90), Look.Fill(MouseState.Charging, 5));

            LowWarning w = new LowWarning();
            Is("no warning at 21", false, w.ShouldWarn(At(MouseState.OnBattery, 21)));
            Is("warns at 20", true, w.ShouldWarn(At(MouseState.OnBattery, 20)));
            Is("warns once", false, w.ShouldWarn(At(MouseState.OnBattery, 19)));
            Is("not on a wobble", false, w.ShouldWarn(At(MouseState.OnBattery, 21)) || w.ShouldWarn(At(MouseState.OnBattery, 20)));
            Is("not while charging", false, w.ShouldWarn(At(MouseState.Charging, 19)));
            Is("warns again after a charge", true, w.ShouldWarn(At(MouseState.OnBattery, 20)));

            Is("bolt while charging", true, Look.PluggedIn(MouseState.Charging));
            Is("bolt when full on the cable", true, Look.PluggedIn(MouseState.Full));
            Is("no bolt at 100 off the cable", false, Look.PluggedIn(Read(new FakePort(0xB7, 255, 0)).State));

            // Someone who picks 30% gets the red colour and the warning at 30%.
            Look.LowAt = 30;
            LowWarning early = new LowWarning();
            Is("31 is not low at 30", false, early.ShouldWarn(At(MouseState.OnBattery, 31)));
            Is("30 is low at 30", true, early.ShouldWarn(At(MouseState.OnBattery, 30)));
            Is("red follows the level", Look.Fill(MouseState.OnBattery, 5), Look.Fill(MouseState.OnBattery, 30));
            Is("wording follows the level", "Low, plug it in", Look.Describe(MouseState.OnBattery, 30, DateTime.Now, false));
            Look.LowAt = Look.NormalLowAt;

            // More than one mouse.
            List<Reading> two = ReadAll(new FakePort(0xB7, 200, 0), new FakePort(0x90, 79, 0));
            Is("sees two mice", 2, two.Count);
            Is("icon shows the lowest", "Naga Pro", Protocol.Lowest(two).Name);
            Is("cable and receiver are one mouse", 1, ReadAll(new FakePort(0xB6, 90, 1), sleepy).Count);
            FakePort sleepyNaga = new FakePort(0x90, 0, 0); sleepyNaga.Silent = true;
            List<Reading> half = ReadAll(new FakePort(0xB7, 200, 0), sleepyNaga);
            Is("a sleeping second mouse stays listed", 2, half.Count);
            Is("a sleeping one does not take the icon", 78, Protocol.Lowest(half).Percent);
            List<Reading> kept = new List<Reading>();
            kept.Add(new Reading(MouseState.Asleep, 9, "Naga Pro", DateTime.Now)); kept.Add(At(MouseState.OnBattery, 60));
            Is("nor with a number kept from before", 60, Protocol.Lowest(kept).Percent);
            kept.Reverse();
            Is("in either order", 60, Protocol.Lowest(kept).Percent);
            FakePort quietDongle = new FakePort(0xB3, 0, 0); quietDongle.Silent = true;
            Is("dongle and cable are one mouse", 1, ReadAll(quietDongle, new FakePort(0xB6, 90, 1)).Count);
            Is("dongle and old receiver are one mouse", 1, ReadAll(sleepy, new FakePort(0xB3, 90, 0)).Count);
            View both = new View(); both.Main = two[1]; both.Others.Add(two[0]);
            Is("tooltip names both", "Naga Pro 31%\nGetting low\nDeathAdder V3 Pro 78%", Look.Tooltip(both, "Getting low"));
            both.Main.Name = "Basilisk V3 Pro 35K Phantom Green";
            Is("tooltip fits", true, Look.Tooltip(both, "Full, you can unplug it").Length <= 63);
            Is("panel grows", true, Look.PanelHeight(both) > Look.PanelHeight(new View()));

            // Time left.
            DateTime day = new DateTime(2026, 12, 1, 9, 0, 0);
            TimeLeft left = new TimeLeft();
            left.Add(On(100, day));
            Is("says nothing at first", null, left.Describe(100));
            left.Add(On(97, day.AddDays(1)));
            Is("nor after a small drop", null, left.Describe(97));
            left.Add(On(80, day.AddDays(2)));
            Is("ten percent a day", "About 8 days left", left.Describe(80));
            left.Add(new Reading(MouseState.Asleep, 80, "Mouse", day.AddDays(3)));
            Is("sleep changes nothing", "About 8 days left", left.Describe(80));
            left = TimeLeft.Load(left.Save());
            Is("survives a restart", "About 8 days left", left.Describe(80));
            left.Add(new Reading(MouseState.Charging, 85, "Mouse", day.AddDays(4)));
            left.Add(On(100, day.AddDays(5)));
            Is("still knows after a charge", "About 10 days left", left.Describe(100));
            left.Add(On(80, day.AddDays(6)));
            Is("averages with the last charge", "About 5 days left", left.Describe(80));
            Is("one day", "About a day left", left.Describe(17));
            Is("less than a day", "Less than a day left", left.Describe(5));
            left.Add(On(100, day.AddDays(7)));
            Is("a charge it missed", "About 7 days left", left.Describe(100));
            left.Add(On(90, day.AddDays(1)));
            Is("clock moved back", "About 6 days left", left.Describe(90));
            Is("ignores a broken save", null, TimeLeft.Load("a|b|c").Describe(50));
            TimeLeft longLife = new TimeLeft();
            longLife.Add(On(100, day)); longLife.Add(On(90, day.AddDays(20)));
            Is("long life", "Over a month left", longLife.Describe(90));
            TimeLeft burst = new TimeLeft();
            burst.Add(On(100, day)); burst.Add(On(90, day.AddHours(3)));
            Is("a few hours is too short", null, burst.Describe(90));

            // Hours of use. One percent an hour, ten hours awake a day.
            TimeLeft use = new TimeLeft();
            Use(use, 100, day, 4);
            Is("no hours after a small drop", null, use.Describe(96));
            Use(use, 96, day.AddHours(4), 6);
            use.Add(new Reading(MouseState.Asleep, 90, "Mouse", day.AddHours(10)));
            Use(use, 90, day.AddDays(1), 10);
            Is("days and hours", true, use.Describe(80).EndsWith(" days left, 80 hours of use"));
            string closed = use.Save();
            use = TimeLeft.Load(closed);
            Is("hours survive a restart", TimeLeft.Load(closed).Describe(80), use.Describe(80));
            use.Add(On(70, day.AddDays(2)));
            Is("use it did not see does not count", true, use.Describe(80).EndsWith("80 hours of use"));
            use.Add(new Reading(MouseState.Charging, 75, "Mouse", day.AddDays(3)));
            Is("hours kept after a charge", true, use.Describe(50).EndsWith("50 hours of use"));
            Is("few hours", true, use.Describe(7).EndsWith(" 7 hours of use"));
            Is("one hour", true, use.Describe(1).EndsWith(" 1 hour of use"));
            TimeLeft quick = new TimeLeft();
            Use(quick, 100, day, 8);
            Is("hours can come first", "About 90 hours of use left", quick.Describe(92));
            Is("reads what 1.3.0 saved", "About 8 days left", TimeLeft.Load("2026-12-01T09:00:00.0000000|2026-12-03T09:00:00.0000000|100|80|0").Describe(80));

            FullMessage done = new FullMessage();
            Is("quiet if already full", false, done.ShouldTell(At(MouseState.Full, 100)));
            Is("quiet while charging", false, done.ShouldTell(At(MouseState.Charging, 99)));
            Is("tells when it fills up", true, done.ShouldTell(At(MouseState.Full, 100)));
            Is("tells once", false, done.ShouldTell(At(MouseState.Full, 100)));
            done.ShouldTell(At(MouseState.Charging, 80)); done.ShouldTell(At(MouseState.OnBattery, 80));
            Is("quiet if unplugged early", false, done.ShouldTell(At(MouseState.Full, 100)));

            // Updates.
            const string Tag = "https://github.com/MartinLister1/squeak/releases/tag/";
            Is("reads the version", new Version(1, 10, 2), Updates.FromAddress(Tag + "v1.10.2"));
            Is("no release", null, Updates.FromAddress("https://github.com/MartinLister1/squeak/releases"));
            Is("no answer", null, Updates.FromAddress(null));
            Is("odd tag", null, Updates.FromAddress(Tag + "v2-test"));
            Is("newer", true, Updates.IsNewer("1.10.0", "1.9.0"));
            Is("same", false, Updates.IsNewer("1.3.0", "1.3.0"));
            Is("older", false, Updates.IsNewer("1.2.0", "1.3.0"));
            Is("nothing found yet", false, Updates.IsNewer("", "1.3.0"));
            Is("never checked", true, Updates.Due(DateTime.MinValue, day));
            Is("checked an hour ago", false, Updates.Due(day.AddHours(-1), day));
            Is("checked yesterday", true, Updates.Due(day.AddDays(-1), day));
            Is("clock was wrong", true, Updates.Due(day.AddDays(3), day));

            if (args.Length > 0) DrawAll(args[0], args.Length > 1 ? args[1] : "Segoe UI");
            Console.WriteLine(passed + " passed, " + failed + " failed");
            return failed == 0 ? 0 : 1;
        }

        static void DrawAll(string dir, string font)
        {
            Directory.CreateDirectory(dir);
            MouseState[] s = { MouseState.OnBattery, MouseState.OnBattery, MouseState.OnBattery, MouseState.Charging, MouseState.Full, MouseState.OnBattery, MouseState.NotFound };
            int[] p = { 82, 31, 9, 47, 100, 14, -1 };
            foreach (int size in new int[] { 16, 20, 24, 32, 256 })
                for (int i = 0; i < s.Length; i++)
                    using (Bitmap b = Look.TrayBitmap(size, s[i], p[i], font))
                        b.Save(Path.Combine(dir, "icon_" + size + "_" + i + ".png"), ImageFormat.Png);
            for (int i = 0; i < s.Length; i++)
                foreach (bool dark in new bool[] { true, false })
                {
                    View v = new View();
                    v.Main = new Reading(s[i], p[i], p[i] < 0 ? null : "DeathAdder V3 Pro", DateTime.Now);
                    v.LastSeen = DateTime.Now;
                    if (s[i] == MouseState.OnBattery) v.TimeLeft = "About " + (p[i] / 9 + 1) + " days left, " + p[i] + " hours of use";
                    if (i == 5) { v.Others.Add(new Reading(MouseState.OnBattery, 64, "Naga Pro", DateTime.Now)); v.Others.Add(new Reading(MouseState.Charging, 80, "Viper V2 Pro", DateTime.Now)); }
                    using (Bitmap b = new Bitmap(540, 2 * Look.PanelHeight(v)))
                    using (Graphics g = Graphics.FromImage(b))
                    {
                        Look.DrawPanel(g, b.Size, 2f, dark, v, font);
                        b.Save(Path.Combine(dir, "panel_" + (dark ? "dark" : "light") + "_" + i + ".png"), ImageFormat.Png);
                    }
                }
        }
    }
}

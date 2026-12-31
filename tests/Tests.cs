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

        static Reading Read(params IMousePort[] ports) { return Protocol.Read(new List<IMousePort>(ports), DateTime.Now, 0); }
        static Reading At(MouseState s, int p) { return new Reading(s, p, null, DateTime.Now); }

        static int Main(string[] args)
        {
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

            FullMessage done = new FullMessage();
            Is("quiet if already full", false, done.ShouldTell(At(MouseState.Full, 100)));
            Is("quiet while charging", false, done.ShouldTell(At(MouseState.Charging, 99)));
            Is("tells when it fills up", true, done.ShouldTell(At(MouseState.Full, 100)));
            Is("tells once", false, done.ShouldTell(At(MouseState.Full, 100)));
            done.ShouldTell(At(MouseState.Charging, 80)); done.ShouldTell(At(MouseState.OnBattery, 80));
            Is("quiet if unplugged early", false, done.ShouldTell(At(MouseState.Full, 100)));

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
                    using (Bitmap b = new Bitmap(540, 256))
                    using (Graphics g = Graphics.FromImage(b))
                    {
                        Look.DrawPanel(g, b.Size, 2f, dark, new Reading(s[i], p[i], p[i] < 0 ? null : "DeathAdder V3 Pro", DateTime.Now), DateTime.Now, font);
                        b.Save(Path.Combine(dir, "panel_" + (dark ? "dark" : "light") + "_" + i + ".png"), ImageFormat.Png);
                    }
        }
    }
}

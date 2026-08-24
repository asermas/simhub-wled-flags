// SimHub WLED Flags & RPM
// Streams race flags and an RPM bar from SimHub to a WLED device over LAN
// using the DRGB realtime UDP protocol. No USB connection required.
//
// Target: .NET Framework 4.x, C# 5 compatible (built with csc, no Visual Studio needed).
// Build: build.ps1   Config: %APPDATA%\SimHubWledFlags.cfg

using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using GameReaderCommon;
using SimHub.Plugins;

namespace SimHubWledFlags
{
    [PluginDescription("Streams yellow/blue/checkered flags and an RPM bar to a WLED strip over LAN (DRGB UDP)")]
    [PluginAuthor("asermas")]
    [PluginName("WLED Flags & RPM")]
    public class WledFlagsPlugin : IPlugin, IDataPlugin
    {
        public PluginManager PluginManager { get; set; }

        private const int DrgbProtocol = 2;        // WLED realtime UDP: DRGB
        private const int HoldSeconds = 2;         // WLED returns to its normal mode this long after the last packet
        private const int MaxLedsPerPacket = 490;  // DRGB single-packet limit
        private const int MinFrameIntervalMs = 25; // ~40 Hz cap

        private UdpClient udp;
        private IPEndPoint endpoint;
        private byte[] frame;
        private readonly Stopwatch clock = new Stopwatch();
        private long lastSendMs;
        private bool ready;

        // Defaults, overridden by the config file
        private string wledHost = "wled.local";
        private int wledPort = 21324;
        private int ledCount = 60;
        private bool reverse;
        private bool testMode;
        private double redlinePct = 95.0;
        private double brightness = 1.0; // 0.0 - 1.0

        public void Init(PluginManager pluginManager)
        {
            LoadConfig();

            if (ledCount < 1) ledCount = 60;
            if (ledCount > MaxLedsPerPacket) ledCount = MaxLedsPerPacket;
            if (brightness < 0.0) brightness = 0.0;
            if (brightness > 1.0) brightness = 1.0;

            frame = new byte[2 + ledCount * 3];
            frame[0] = DrgbProtocol;
            frame[1] = HoldSeconds;

            endpoint = Resolve(wledHost, wledPort);
            if (endpoint == null)
            {
                SimHub.Logging.Current.Warn("WledFlags: cannot resolve host, plugin stays idle. Check %APPDATA%\\SimHubWledFlags.cfg");
                return;
            }

            udp = new UdpClient();
            clock.Start();
            lastSendMs = 0;
            ready = true;
        }

        public void End(PluginManager pluginManager)
        {
            ready = false;
            if (udp != null)
            {
                try { udp.Close(); } catch (Exception) { }
                udp = null;
            }
            clock.Stop();
        }

        public void DataUpdate(PluginManager pluginManager, ref GameData data)
        {
            if (!ready) return;

            long now = clock.ElapsedMilliseconds;
            if (now - lastSendMs < MinFrameIntervalMs) return;

            if (testMode)
            {
                lastSendMs = now;
                RenderTest(now);
                Send();
                return;
            }

            if (data == null || !data.GameRunning || data.NewData == null) return;
            lastSendMs = now;

            if (data.GamePaused)
            {
                Fill(0, 0, 0);
                Send();
                return;
            }

            StatusDataBase d = data.NewData;

            double rpmPct = 0;
            try { rpmPct = d.CarSettings_CurrentDisplayedRPMPercent; } catch (Exception) { }
            if (rpmPct <= 0 && d.MaxRpm > 0) rpmPct = 100.0 * d.Rpms / d.MaxRpm;
            if (rpmPct < 0) rpmPct = 0;
            if (rpmPct > 100) rpmPct = 100;

            bool yellow = ToBool(d.Flag_Yellow);
            bool blue = ToBool(d.Flag_Blue);
            bool checkered = ToBool(d.Flag_Checkered);

            if (yellow) Blink(now, 400, 255, 170, 0);     // yellow flag, ~1.25 Hz
            else if (blue) Blink(now, 300, 0, 70, 255);   // blue flag
            else if (checkered) Checker(now);             // checkered, scrolling pattern
            else RenderRpm(rpmPct, now);

            Send();
        }

        // ---- Effects ----

        private void RenderRpm(double pct, long now)
        {
            if (pct >= redlinePct)
            {
                // Redline: whole strip red, ~8 Hz flash
                if ((now / 60) % 2 == 0) Fill(255, 0, 0);
                else Fill(30, 0, 0);
                return;
            }

            int lit = (int)Math.Round(pct / 100.0 * ledCount);
            for (int i = 0; i < ledCount; i++)
            {
                if (i < lit)
                {
                    double f = (ledCount > 1) ? (double)i / (ledCount - 1) : 0.0;
                    if (f < 0.60) SetLed(i, 0, 255, 0);         // green
                    else if (f < 0.85) SetLed(i, 255, 120, 0);  // orange
                    else SetLed(i, 255, 0, 0);                  // red
                }
                else
                {
                    SetLed(i, 0, 0, 0);
                }
            }
        }

        private void Blink(long now, int halfPeriodMs, byte r, byte g, byte b)
        {
            if ((now / halfPeriodMs) % 2 == 0) Fill(r, g, b);
            else Fill(0, 0, 0);
        }

        private void Checker(long now)
        {
            int shift = (int)((now / 150) % 8);
            for (int i = 0; i < ledCount; i++)
            {
                if (((i + shift) / 4) % 2 == 0) SetLed(i, 255, 255, 255);
                else SetLed(i, 0, 0, 0);
            }
        }

        private void RenderTest(long now)
        {
            // 0-4 s: RPM sweep 0 -> 100 %, 4-6 s: yellow flag. Verifies the link without a game running.
            long t = now % 6000;
            if (t < 4000) RenderRpm(t / 4000.0 * 100.0, now);
            else Blink(now, 400, 255, 170, 0);
        }

        // ---- Helpers ----

        private void SetLed(int i, byte r, byte g, byte b)
        {
            int idx = reverse ? (ledCount - 1 - i) : i;
            int o = 2 + idx * 3;
            frame[o] = Scale(r);
            frame[o + 1] = Scale(g);
            frame[o + 2] = Scale(b);
        }

        private byte Scale(byte v)
        {
            if (brightness >= 1.0) return v;
            return (byte)Math.Round(v * brightness);
        }

        private void Fill(byte r, byte g, byte b)
        {
            for (int i = 0; i < ledCount; i++) SetLed(i, r, g, b);
        }

        private void Send()
        {
            try { udp.Send(frame, frame.Length, endpoint); }
            catch (Exception) { }
        }

        private static IPEndPoint Resolve(string host, int port)
        {
            IPAddress ip;
            if (IPAddress.TryParse(host, out ip)) return new IPEndPoint(ip, port);
            try
            {
                IPAddress[] addrs = Dns.GetHostAddresses(host);
                for (int i = 0; i < addrs.Length; i++)
                {
                    if (addrs[i].AddressFamily == AddressFamily.InterNetwork)
                        return new IPEndPoint(addrs[i], port);
                }
            }
            catch (Exception) { }
            return null;
        }

        private static bool ToBool(int v) { return v != 0; }
        private static bool ToBool(bool v) { return v; }
        private static bool ToBool(double v) { return v != 0; }

        // ---- Config file: %APPDATA%\SimHubWledFlags.cfg ----

        private void LoadConfig()
        {
            try
            {
                string path = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "SimHubWledFlags.cfg");

                if (!File.Exists(path))
                {
                    File.WriteAllText(path,
                        "# SimHub WLED Flags & RPM settings\r\n" +
                        "# host: WLED hostname or IPv4 address (mDNS name works if your network supports it)\r\n" +
                        "host=wled.local\r\n" +
                        "port=21324\r\n" +
                        "leds=60\r\n" +
                        "# reverse=true flips the direction of the RPM bar\r\n" +
                        "reverse=false\r\n" +
                        "# testmode=true plays a demo animation without a running game\r\n" +
                        "testmode=false\r\n" +
                        "redline=95\r\n" +
                        "# brightness: 0.0 - 1.0\r\n" +
                        "brightness=1.0\r\n");
                    return;
                }

                string[] lines = File.ReadAllLines(path);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string val = line.Substring(eq + 1).Trim();

                    if (key == "host" || key == "ip") wledHost = val;
                    else if (key == "port") int.TryParse(val, out wledPort);
                    else if (key == "leds") int.TryParse(val, out ledCount);
                    else if (key == "reverse") reverse = (val.ToLowerInvariant() == "true");
                    else if (key == "testmode") testMode = (val.ToLowerInvariant() == "true");
                    else if (key == "redline") double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out redlinePct);
                    else if (key == "brightness") double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out brightness);
                }
            }
            catch (Exception) { }
        }
    }
}

using System;
using System.Reflection;
using System.Text;
using Mirror;
using UnityEngine;

namespace SbgShields
{
    /// <summary>
    /// Read-only: logs the game's network timing (Mirror's send rate, the snapshot
    /// interpolation buffer, the measured ping) once per connection, 20 seconds in, so
    /// there are real numbers before anything is tuned. Changes nothing.
    /// </summary>
    internal static class NetTiming
    {
        private static double _connectedAt = -1;
        private static bool _logged;

        internal static void Tick()
        {
            if (!NetworkClient.isConnected) { _connectedAt = -1; _logged = false; return; }
            double now = Time.timeAsDouble;
            if (_connectedAt < 0) _connectedAt = now;
            if (_logged || now - _connectedAt < 20.0) return;
            _logged = true;

            var sb = new StringBuilder("Net timing: ");
            sb.Append(NetworkServer.active ? "host" : "client");
            try { var nm = NetworkManager.singleton; if (nm != null) sb.Append($", sendRate {nm.sendRate}/s"); } catch { }
            try { sb.Append($", ping {NetworkTime.rtt * 1000.0:0} ms (jitter {Math.Sqrt(Math.Max(0.0, NetworkTime.rttVariance)) * 1000.0:0})"); } catch { }
            sb.Append(", snapshot buffer: ").Append(Fields(typeof(NetworkClient), "snapshotSettings"));
            sb.Append(", bufferTime ").Append(Member(typeof(NetworkClient), "bufferTime"));
            try
            {
                if (SingletonNetworkBehaviour<BPredictionManager>.HasInstance)
                    sb.Append($", prediction validation every {SingletonNetworkBehaviour<BPredictionManager>.Instance.updateRate * 1000f:0} ms");
            }
            catch { }
            sb.Append($", hit delay {HitDelaySeconds * 1000f:0} ms");
            Plugin.Log.LogInfo(sb.ToString());
        }

        /// <summary>
        /// How long after this machine SEES a ball, rocket or bomb touch the local player
        /// the host's verdict on that hit arrives. Since the game's networking update those
        /// items are predicted: a client draws them where the host will have them half a
        /// round trip from now, but the host decides the hit and tells us half a round trip
        /// after it happens. So on a client, what you see touch you lands a full round trip
        /// later (plus jitter). On the host it is immediate. Capped so a lag spike cannot
        /// hold a parry open for ever.
        /// </summary>
        internal static float HitDelaySeconds
        {
            get
            {
                try
                {
                    if (NetworkServer.active || !NetworkClient.isConnected) return 0f;
                    double jitter = Math.Sqrt(Math.Max(0.0, NetworkTime.rttVariance));
                    return Mathf.Clamp((float)(NetworkTime.rtt + 2.0 * jitter), 0f, 0.4f);
                }
                catch { return 0f; }
            }
        }

        private static string Member(Type t, string name)
        {
            try
            {
                const BindingFlags f = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
                var p = t.GetProperty(name, f);
                if (p != null) return Format(p.GetValue(null));
                var fi = t.GetField(name, f);
                if (fi != null) return Format(fi.GetValue(null));
            }
            catch { }
            return "?";
        }

        private static string Fields(Type t, string name)
        {
            try
            {
                var fi = t.GetField(name, BindingFlags.Public | BindingFlags.Static);
                var v = fi?.GetValue(null);
                if (v == null) return "?";
                var sb = new StringBuilder("{");
                foreach (var f in v.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
                    sb.Append(sb.Length > 1 ? ", " : "").Append(f.Name).Append(' ').Append(Format(f.GetValue(v)));
                return sb.Append('}').ToString();
            }
            catch { return "?"; }
        }

        private static string Format(object o) =>
            o is double d ? d.ToString("0.###") : o is float fl ? fl.ToString("0.###") : o?.ToString() ?? "null";
    }
}

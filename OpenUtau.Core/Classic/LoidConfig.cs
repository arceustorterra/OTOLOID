using System;
using System.IO;
using System.Linq;
using OpenUtau.Api;
using Serilog;

namespace OpenUtau.Classic {
    /// <summary>
    /// loid.txt, the OTOLOID settings file in a voicebank folder. One "key: value" per line.
    /// </summary>
    public class LoidConfig {
        public const string kFileName = "loid.txt";

        /// <summary>The phonemizer the voicebank is locked to, or null if it is not locked.</summary>
        public string? Lang;

        /// <summary>The "licensekey:" value, or null if the voicebank needs no key.</summary>
        public string? LicenseKeyHash;

        public static LoidConfig Load(string voicebankDir) {
            var config = new LoidConfig();
            var path = Path.Combine(voicebankDir, kFileName);
            if (!File.Exists(path)) {
                return config;
            }
            try {
                foreach (var line in File.ReadAllLines(path)) {
                    var parts = line.Split(':', 2);
                    if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[1])) {
                        continue;
                    }
                    var name = parts[0].Trim();
                    if (name.Equals("lang", StringComparison.OrdinalIgnoreCase)) {
                        config.Lang = parts[1].Trim();
                    } else if (name.Equals("licensekey", StringComparison.OrdinalIgnoreCase)) {
                        config.LicenseKeyHash = parts[1].Trim();
                    }
                }
            } catch (Exception e) {
                Log.Error(e, $"Failed to read {path}");
            }
            return config;
        }

        /// <summary>
        /// Finds the phonemizer a "lang:" value names. Accepts the full id, the display name
        /// or the tag (such as "EN ARPA"), ignoring case. Returns null if none is installed.
        /// </summary>
        public static PhonemizerFactory? FindPhonemizer(string? lang) {
            if (string.IsNullOrWhiteSpace(lang)) {
                return null;
            }
            var exact = PhonemizerFactory.Get(lang);
            if (exact != null) {
                return exact;
            }
            var all = PhonemizerFactory.GetAll();
            return all.FirstOrDefault(f => string.Equals(f.Id, lang, StringComparison.OrdinalIgnoreCase))
                ?? all.FirstOrDefault(f => string.Equals(f.name, lang, StringComparison.OrdinalIgnoreCase))
                ?? all.FirstOrDefault(f => string.Equals(f.tag, lang, StringComparison.OrdinalIgnoreCase));
        }
    }
}

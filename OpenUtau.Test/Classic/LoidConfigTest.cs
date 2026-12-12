using System;
using System.IO;
using OpenUtau.Api;
using OpenUtau.Core;
using OpenUtau.Core.Ustx;
using Xunit;

namespace OpenUtau.Classic {
    public class LoidConfigTest : IDisposable {
        readonly string dir = Directory.CreateTempSubdirectory("loid").FullName;

        public void Dispose() => Directory.Delete(dir, true);

        class LockedSinger : USinger {
            readonly string lang;
            public LockedSinger(string lang) {
                this.lang = lang;
                found = true;
                loaded = true;
            }
            public override string LockedLanguage => lang;
        }

        [Theory]
        [InlineData("lang: EN ARPA\nlicensekey: abc", "EN ARPA")]
        [InlineData("LANG:  EN ARPA  ", "EN ARPA")]
        [InlineData("lang:", null)]
        [InlineData("licensekey: abc", null)]
        public void ReadsLang(string text, string expected) {
            File.WriteAllText(Path.Combine(dir, LoidConfig.kFileName), text);
            Assert.Equal(expected, LoidConfig.Load(dir).Lang);
        }

        // Made by Misc/otoloid-license-tool.html for the key "OTO-TEST-1234".
        const string kHash = "pbkdf2:200000:56STWtDFL6XaNre/1vxlBw==:yqqD2pi4bdIqjktYpLVr+G18oX8QuSSwMWljbsgqMLM=";

        class KeyedSinger : USinger {
            readonly string hash;
            public KeyedSinger(string hash) {
                this.hash = hash;
                found = true;
                loaded = true;
            }
            public override string Id => "loid-test-singer";
            public override string LicenseKeyHash => hash;
        }

        [Fact]
        public void ReadsLicenseKeyWithItsColons() {
            File.WriteAllText(Path.Combine(dir, LoidConfig.kFileName), "licensekey: " + kHash);
            Assert.Equal(kHash, LoidConfig.Load(dir).LicenseKeyHash);
        }

        [Fact]
        public void OnlyTheRightKeyMatches() {
            Assert.True(LicenseKey.Matches(" OTO-TEST-1234 ", kHash));
            Assert.False(LicenseKey.Matches("OTO-TEST-1235", kHash));
            Assert.False(LicenseKey.Matches("", kHash));
            Assert.False(LicenseKey.IsValidHash("OTO-TEST-1234"));
        }

        [Fact]
        public void SingerUnlocksWithItsKey() {
            var singer = new KeyedSinger(kHash);
            try {
                Assert.True(singer.IsLicenseLocked);
                Assert.False(singer.TryUnlock("wrong"));
                Assert.True(singer.IsLicenseLocked);
                Assert.True(singer.TryUnlock("OTO-TEST-1234"));
                Assert.False(singer.IsLicenseLocked);
            } finally {
                Core.Util.Preferences.Default.SingerLicenseKeys.Remove(singer.Id);
            }
        }

        [Fact]
        public void NoFileMeansNoLock() {
            Assert.Null(LoidConfig.Load(dir).Lang);
        }

        [Fact]
        public void FindsPhonemizerById() {
            var factory = PhonemizerFactory.Get(typeof(DefaultPhonemizer));
            Assert.Equal(factory, LoidConfig.FindPhonemizer(factory.Id));
            Assert.Null(LoidConfig.FindPhonemizer("no such phonemizer"));
        }

        [Fact]
        public void LockedTrackReturnsToItsPhonemizer() {
            var locked = PhonemizerFactory.Get(typeof(OpenUtau.Plugin.Builtin.JapaneseVCVPhonemizer));
            var track = new UTrack("t") { Singer = new LockedSinger(locked.Id) };
            Assert.NotEqual(locked.Id, track.Phonemizer.Id);
            track.EnforceLockedPhonemizer();
            Assert.Equal(locked.Id, track.Phonemizer.Id);
        }
    }
}

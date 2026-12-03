using System;
using System.Linq;
using System.Text.RegularExpressions;
using NightmareTeddy.Core;
using UnityEditor;
using UnityEngine;

namespace NightmareTeddy.Editor
{
    /// <summary>
    /// 08.Audio의 클립을 이름으로 찾아 04.Data/Resources/SoundBank.asset을 채운다.
    /// 이미 있는 항목의 볼륨·간격·피치·도입부 길이는 유지하고 클립만 다시 연결한다.
    /// BGM은 압축 메모리 로드로 임포트한다 (구간 반복에서 위치를 옮기므로).
    /// </summary>
    public static class SoundBankBuilder
    {
        private const string AssetPath = "Assets/_Project/04.Data/Resources/SoundBank.asset";
        private const string SfxDir = "Assets/_Project/08.Audio/SFX/";
        private const string BgmDir = "Assets/_Project/08.Audio/BGM/";

        [MenuItem("Nightmare Teddy/Audio/Build Sound Bank")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/04.Data/Resources"))
                AssetDatabase.CreateFolder("Assets/_Project/04.Data", "Resources");
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(AssetPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<SoundBank>();
                AssetDatabase.CreateAsset(bank, AssetPath);
            }

            bank.sfx = Enum.GetValues(typeof(Sfx)).Cast<Sfx>().Select(id =>
            {
                var entry = bank.Find(id) ?? new SoundBank.SfxEntry { id = id };
                bool usesWav = id is Sfx.BazookaFire or Sfx.Explosion or Sfx.ShotgunFire or Sfx.ShotgunHit
                    or Sfx.TutorialPop or Sfx.BossPhase or Sfx.BossPhaseCharge or Sfx.BossPhaseAftershock;
                string extension = usesWav ? ".wav" : ".mp3";
                entry.clip = Load(SfxDir + "sfx_" + Snake(id.ToString()) + extension, false) ?? entry.clip;
                return entry;
            }).ToArray();

            bank.bgm = Enum.GetValues(typeof(Bgm)).Cast<Bgm>().Where(id => id != Bgm.None).Select(id =>
            {
                var entry = bank.Find(id) ?? new SoundBank.BgmEntry { id = id };
                // Area1은 tools/elevenlabs/plan_bgm_area1.json의 첫 구간(오르골 도입부, 24초)이 도입부다.
                if (id == Bgm.Area1 && entry.introEnd <= 0f) entry.introEnd = 24f;
                entry.clip = Load(BgmDir + "bgm_" + Snake(id.ToString()) + ".mp3", true) ?? entry.clip;
                return entry;
            }).ToArray();

            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            int missing = bank.sfx.Count(e => e.clip == null) + bank.bgm.Count(e => e.clip == null);
            Debug.Log($"[SoundBankBuilder] SFX {bank.sfx.Length}, BGM {bank.bgm.Length}, 클립 없음 {missing}");
        }

        private static AudioClip Load(string path, bool streaming)
        {
            if (AssetImporter.GetAtPath(path) is AudioImporter importer)
            {
                var settings = importer.defaultSampleSettings;
                // BGM은 도입부·본편 구간 반복에서 재생 위치를 옮기므로 스트리밍 대신 압축 상태로 메모리에 둔다.
                var load = streaming ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                if (settings.loadType != load || importer.forceToMono == streaming)
                {
                    settings.loadType = load;
                    settings.compressionFormat = AudioCompressionFormat.Vorbis;
                    importer.defaultSampleSettings = settings;
                    importer.forceToMono = !streaming;
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        private static string Snake(string name) => Regex.Replace(name, "(?<!^)([A-Z])", "_$1").ToLowerInvariant();
    }
}

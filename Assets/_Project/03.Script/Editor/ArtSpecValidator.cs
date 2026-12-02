using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace NightmareTeddy.Editor
{
    /// <summary>
    /// 아트 리소스(혜빈 업로드 포함)를 규격과 비교한다: 파일 이름, 폴더, 프레임 높이, 프레임 폭 배수, 프레임 수,
    /// 임포트 설정(PPU 32, Point, 압축 없음, 밉맵 끔), 슬라이스 수, 슬라이서 표와의 일치.
    /// 규격 원본은 docs/art-placeholders.md (노션 개발 기획서 문서 14). 결과는 콘솔과 Logs/art-spec-report.txt.
    /// </summary>
    public static class ArtSpecValidator
    {
        private const string ArtRoot = "Assets/_Project/05.Art";
        private const string IncomingRoot = ArtRoot + "/_Incoming";
        private const string ReportPath = "Logs/art-spec-report.txt";

        private enum Level { OK, Warn, Error }

        /// <summary>규격 한 줄. frames 0 = 개수 자유(파편 변형 등). strictSize false = UI처럼 크기가 권장값인 것(다르면 경고만).</summary>
        private readonly struct Spec
        {
            public readonly string Folder;
            public readonly int FrameW, FrameH, Frames;
            public readonly bool StrictSize;
            public Spec(string folder, int w, int h, int frames, bool strict = true)
            {
                Folder = folder; FrameW = w; FrameH = h; Frames = frames; StrictSize = strict;
            }
        }

        // 규격이 아닌 줄 알고 넣어 둔 파일 (검사 제외).
        private static readonly HashSet<string> Ignored = new HashSet<string> { "dev_placeholder_teddy" };

        private static Dictionary<string, Spec> specs;

        private static Dictionary<string, Spec> Specs => specs ??= BuildSpecs();

        private static Dictionary<string, Spec> BuildSpecs()
        {
            var s = new Dictionary<string, Spec>();
            string[] dirs = { "SE", "NE" };

            // 곰인형 48x48, SE·NE (dead는 SE만)
            var teddy = new (string anim, int frames)[]
            {
                ("idle", 4), ("walk", 6), ("run", 6), ("dash", 3), ("slash1", 4), ("slash2", 4),
                ("slash3", 5), ("charge", 3), ("wing", 4), ("hurt", 2),
            };
            foreach (var (anim, n) in teddy)
                foreach (var d in dirs) s[$"teddy_{anim}_{d}"] = new Spec("Player", 48, 48, n);
            s["teddy_dead_SE"] = new Spec("Player", 48, 48, 5);

            // 몬스터
            foreach (var c in new[] { "red", "blue" })
                foreach (var d in dirs) s[$"soldier_{c}_walk_{d}"] = new Spec("Enemies", 32, 32, 4);
            foreach (var c in new[] { "yellow", "purple" })
            {
                s[$"jackbox_{c}_hidden"] = new Spec("Enemies", 32, 32, 1);
                s[$"jackbox_{c}_pop"] = new Spec("Enemies", 32, 32, 4);
                foreach (var a in new[] { "aim", "dash", "rest" })
                    foreach (var d in dirs) s[$"jackbox_{c}_{a}_{d}"] = new Spec("Enemies", 32, 32, 2);
            }
            foreach (var c in new[] { "white", "gold" })
                foreach (var d in dirs) s[$"doll_{c}_walk_{d}"] = new Spec("Enemies", 32, 40, 4);

            // 보스·아이
            foreach (var d in dirs) s[$"boss_walk_{d}"] = new Spec("Boss", 80, 96, 4);
            s["boss_summon_SE"] = new Spec("Boss", 80, 96, 4);
            s["boss_dead_SE"] = new Spec("Boss", 80, 96, 6);
            s["child_caged_idle"] = new Spec("Boss", 48, 64, 2);

            // 아이템·이펙트
            s["item_battery_small"] = new Spec("Effects", 16, 16, 4);
            s["item_battery_big"] = new Spec("Effects", 24, 24, 4);
            s["fx_slash_light_SE"] = new Spec("Effects", 64, 64, 3);
            s["fx_slash_heavy_SE"] = new Spec("Effects", 64, 64, 3);
            s["fx_wing_spark"] = new Spec("Effects", 16, 16, 3);
            s["fx_charge_glow"] = new Spec("Effects", 16, 16, 3);
            s["fx_dash_dust"] = new Spec("Effects", 16, 16, 3);
            s["fx_fluff_cloud"] = new Spec("Effects", 32, 32, 4);
            foreach (var m in new[] { "cotton", "screw", "gear", "spring", "button", "porcelain", "gold", "paper" })
                s[$"fx_debris_{m}"] = new Spec("Effects", 8, 8, 0);
            s["fx_floor_fluff"] = new Spec("Effects", 16, 16, 3);
            s["fx_floor_parts"] = new Spec("Effects", 16, 16, 3);

            // 타일 (낱장)
            foreach (var room in new[] { "entrance", "hall", "tower", "boss" })
            {
                for (int i = 1; i <= 3; i++) s[$"tile_{room}_floor_{i}"] = new Spec("Tiles", 32, 16, 1);
                s[$"tile_{room}_edge_SW"] = new Spec("Tiles", 32, 16, 1);
                s[$"tile_{room}_edge_SE"] = new Spec("Tiles", 32, 16, 1);
                s[$"tile_{room}_wall_NW"] = new Spec("Tiles", 32, 48, 1);
                s[$"tile_{room}_wall_NE"] = new Spec("Tiles", 32, 48, 1);
                s[$"tile_{room}_wallcorner"] = new Spec("Tiles", 32, 48, 1);
            }
            s["door_exit_closed"] = new Spec("Tiles", 32, 48, 1);
            s["door_exit_open"] = new Spec("Tiles", 32, 48, 4);
            foreach (var d in new[] { "blocks", "flag", "windup_key", "ball" }) s[$"deco_{d}"] = new Spec("Tiles", 32, 32, 1);
            s["deco_rail"] = new Spec("Tiles", 32, 16, 1);

            // UI (크기는 권장값 — 다르면 경고)
            s["ui_heart_full"] = new Spec("UI", 16, 16, 1, false);
            s["ui_heart_empty"] = new Spec("UI", 16, 16, 1, false);
            s["ui_battery_frame"] = new Spec("UI", 100, 12, 1, false);
            s["ui_battery_cell"] = new Spec("UI", 9, 8, 1, false);
            s["ui_bossbar_frame"] = new Spec("UI", 320, 12, 1, false);
            s["ui_bossbar_fill"] = new Spec("UI", 4, 8, 1, false);
            s["ui_button_normal"] = new Spec("UI", 96, 24, 1, false);
            s["ui_button_selected"] = new Spec("UI", 96, 24, 1, false);
            s["ui_door_arrow"] = new Spec("UI", 16, 16, 2);
            s["ui_title_logo"] = new Spec("UI", 240, 80, 1, false);
            s["ui_title_illust"] = new Spec("UI", 480, 270, 1, false);
            s["ui_ending_1"] = new Spec("UI", 480, 270, 1, false);
            return s;
        }

        [MenuItem("Nightmare Teddy/Art/Validate All Art (spec check)")]
        public static void ValidateAll() => Run(includeMain: true);

        [MenuItem("Nightmare Teddy/Art/Validate _Incoming Only")]
        public static void ValidateIncoming() => Run(includeMain: false);

        /// <summary>검사하고 오류 수를 돌려준다 (MCP·배치에서 호출용).</summary>
        public static int Run(bool includeMain)
        {
            var rows = new List<(Level level, string path, string msg)>();
            var seen = new HashSet<string>();
            var lowerToName = Specs.Keys.ToDictionary(k => k.ToLowerInvariant(), k => k);

            var roots = new List<string>();
            if (AssetDatabase.IsValidFolder(IncomingRoot)) roots.Add(IncomingRoot);
            if (includeMain) roots.Add(ArtRoot);

            var paths = new SortedSet<string>();
            foreach (var root in roots)
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { root }))
                    paths.Add(AssetDatabase.GUIDToAssetPath(guid));

            foreach (var path in paths)
            {
                bool incoming = path.StartsWith(IncomingRoot + "/");
                if (!includeMain && !incoming) continue;

                string name = Path.GetFileNameWithoutExtension(path);
                if (Ignored.Contains(name)) continue;
                if (!incoming) seen.Add(name);

                var issues = new List<(Level, string)>();
                if (!Path.GetExtension(path).Equals(".png", System.StringComparison.OrdinalIgnoreCase))
                    issues.Add((Level.Warn, "PNG가 아님"));

                if (!Specs.TryGetValue(name, out var spec))
                {
                    if (lowerToName.TryGetValue(name.ToLowerInvariant(), out var proper))
                        issues.Add((Level.Error, $"대소문자 다름 → '{proper}'"));
                    else
                        issues.Add((Level.Error, "규격에 없는 이름 (슬라이서가 건너뜀). docs/art-placeholders.md 이름 확인"));
                    rows.Add(Worst(issues, path));
                    continue;
                }

                CheckFolder(path, incoming, spec, issues);
                CheckSize(path, spec, issues, out int frames);
                CheckImport(path, issues);
                if (!incoming) CheckSlices(path, name, spec, frames, issues);
                CheckSlicerTable(name, spec, issues);

                rows.Add(issues.Count == 0
                    ? (Level.OK, path, $"{spec.FrameW}x{spec.FrameH} x{frames}")
                    : Worst(issues, path));
            }

            if (includeMain)
            {
                foreach (var kv in Specs.Where(kv => !seen.Contains(kv.Key)).OrderBy(kv => kv.Key))
                    rows.Add((Level.Error, $"{ArtRoot}/{kv.Value.Folder}/{kv.Key}.png", "파일 없음"));
            }

            return Report(rows, includeMain);
        }

        private static void CheckFolder(string path, bool incoming, Spec spec, List<(Level, string)> issues)
        {
            string root = incoming ? IncomingRoot : ArtRoot;
            string expected = $"{root}/{spec.Folder}/";
            if (!path.StartsWith(expected))
                issues.Add((incoming ? Level.Warn : Level.Error, $"폴더가 {expected} 가 아님"));
        }

        private static void CheckSize(string path, Spec spec, List<(Level, string)> issues, out int frames)
        {
            frames = 0;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { issues.Add((Level.Error, "텍스처 임포터 없음")); return; }
            importer.GetSourceTextureWidthAndHeight(out int w, out int h);

            if (h != spec.FrameH)
                issues.Add((spec.StrictSize ? Level.Error : Level.Warn, $"높이 {h} ≠ 규격 {spec.FrameH}"));

            if (spec.Frames == 1 && !spec.StrictSize)
            {
                frames = 1;
                if (w != spec.FrameW) issues.Add((Level.Warn, $"폭 {w} ≠ 권장 {spec.FrameW}"));
                return;
            }
            if (w % spec.FrameW != 0)
            {
                issues.Add((Level.Error, $"폭 {w}이 프레임 폭 {spec.FrameW}의 배수가 아님 (슬라이서가 건너뜀)"));
                return;
            }
            frames = w / spec.FrameW;
            if (spec.Frames > 0 && frames != spec.Frames)
                issues.Add((Level.Error, $"프레임 {frames}개 ≠ 규격 {spec.Frames}개 (코드의 프레임 기대가 달라짐)"));
        }

        private static void CheckImport(string path, List<(Level, string)> issues)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) return;
            var bad = new List<string>();
            if (ti.textureType != TextureImporterType.Sprite) bad.Add("Sprite 아님");
            if (!Mathf.Approximately(ti.spritePixelsPerUnit, 32f)) bad.Add($"PPU {ti.spritePixelsPerUnit}");
            if (ti.filterMode != FilterMode.Point) bad.Add($"Filter {ti.filterMode}");
            if (ti.textureCompression != TextureImporterCompression.Uncompressed) bad.Add($"압축 {ti.textureCompression}");
            if (ti.mipmapEnabled) bad.Add("밉맵 켜짐");
            if (bad.Count > 0) issues.Add((Level.Warn, "임포트 설정: " + string.Join(", ", bad)));
        }

        private static void CheckSlices(string path, string name, Spec spec, int frames, List<(Level, string)> issues)
        {
            if (frames <= 1 && SpriteStripSlicer.GetFrameWidth(name) == 0) return; // 낱장
            int sprites = AssetDatabase.LoadAllAssetRepresentationsAtPath(path).OfType<Sprite>().Count();
            if (frames > 0 && sprites != frames)
                issues.Add((Level.Warn, $"스프라이트 {sprites}개 ≠ 프레임 {frames}개 → Slice All Character Strips 필요"));
        }

        private static void CheckSlicerTable(string name, Spec spec, List<(Level, string)> issues)
        {
            int slicerW = SpriteStripSlicer.GetFrameWidth(name);
            bool isStrip = spec.Frames != 1 || name.StartsWith("door_exit_");
            if (isStrip && slicerW != spec.FrameW)
                issues.Add((Level.Error, $"SpriteStripSlicer 표 프레임 폭 {slicerW} ≠ 규격 {spec.FrameW}"));
        }

        private static (Level, string, string) Worst(List<(Level level, string msg)> issues, string path)
        {
            var level = issues.Max(i => i.level);
            return (level, path, string.Join(" / ", issues.Select(i => (i.level == Level.Error ? "[오류] " : "[경고] ") + i.msg)));
        }

        private static int Report(List<(Level level, string path, string msg)> rows, bool includeMain)
        {
            int ok = rows.Count(r => r.level == Level.OK);
            int warn = rows.Count(r => r.level == Level.Warn);
            int err = rows.Count(r => r.level == Level.Error);

            var sb = new StringBuilder();
            sb.AppendLine($"[ArtSpecValidator] {(includeMain ? "05.Art 전체 + _Incoming" : "_Incoming만")} — OK {ok} / 경고 {warn} / 오류 {err}");
            foreach (var r in rows.Where(r => r.level != Level.OK).OrderByDescending(r => r.level).ThenBy(r => r.path))
                sb.AppendLine($"{(r.level == Level.Error ? "오류" : "경고")} | {r.path} | {r.msg}");
            sb.AppendLine("--- OK ---");
            foreach (var r in rows.Where(r => r.level == Level.OK)) sb.AppendLine($"OK | {r.path} | {r.msg}");
            if (rows.Count == 0) sb.AppendLine("검사할 파일이 없습니다.");

            string text = sb.ToString();
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, text, Encoding.UTF8);

            string head = text.Split('\n')[0] + $" (전체: {ReportPath})";
            if (err > 0) Debug.LogError(head + "\n" + text);
            else if (warn > 0) Debug.LogWarning(head + "\n" + text);
            else Debug.Log(head + "\n" + text);
            return err;
        }
    }
}

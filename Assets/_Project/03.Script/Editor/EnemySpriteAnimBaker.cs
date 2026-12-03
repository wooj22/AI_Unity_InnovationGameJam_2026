using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NightmareTeddy.Core;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NightmareTeddy.Editor
{
    /// <summary>
    /// Enemy_1~3 FBX(리깅된 Tripo 모델)를 절차적으로 포즈 잡아 8방향 idle·walk 프레임으로 굽는다.
    /// - 렌더 파이프라인을 거치지 않고 C# 소프트웨어 래스터라이저로 그린다 (2D 렌더러에서 3D Lit이 안 나오는 문제 회피, 결과가 항상 같다).
    /// - 카메라: 정사영, 고도 30° (바닥 세로 0.5배 = ViewConfig groundYScale). 열 순서 E, NE, N, NW, W, SW, S, SE.
    /// - 출력: 05.Art/Enemies/stage{n}_enemy_{clip}.png (가로 8방향 × 세로 프레임, 칸 64px, 피벗 발밑 14px)
    ///   → 슬라이스 → 04.Data/SpriteSets/Anim_EnemyModelStage{n}.asset의 idle·walk 클립 갱신 (hidden 등 다른 클립은 유지).
    /// 메뉴: Nightmare Teddy/Art/Bake Enemy Animations
    /// </summary>
    public static partial class EnemySpriteAnimBaker
    {
        private const string ModelDir = "Assets/_Project/05.Art/Enemies_3D";
        private const string ArtDir = "Assets/_Project/05.Art/Enemies";
        private const string SetDir = "Assets/_Project/04.Data/SpriteSets";
        private static int Cell = 64;
        private static int PivotPx = 14;
        private static float debugPpuScale = 1f;
        private const int SS = 4; // 슈퍼샘플 배율
        private const float Elevation = 30f;
        private const float DefaultPixelsPerUnit = 32f;

        private static readonly Dir8[] Columns = { Dir8.E, Dir8.NE, Dir8.N, Dir8.NW, Dir8.W, Dir8.SW, Dir8.S, Dir8.SE };

        // ---------------------------------------------------------------- 정의

        private delegate void PoseFn(Rig rig, float t);

        private sealed class ClipDef
        {
            public string Name;
            public int Frames;
            public float Fps;
            public bool Loop = true;
            public PoseFn Pose;
            public string StaffTipsPath;
        }

        private sealed class EnemyDef
        {
            public int Stage;
            public string Model;
            public string ModelFolder = ModelDir;
            public string TexturePath;
            public string OutputPrefix;
            public string SpriteSetPath;
            public bool TrimFrames;
            public float TargetHeightPx; // 쉬는 자세 S 방향 화면 높이(px). 기존 스프라이트 크기에 맞춘다.
            public float SpritePixelsPerUnit = DefaultPixelsPerUnit;
            public Func<Color32, Color32> GradePixel;
            public Action<Rig> Setup;
            public ClipDef[] Clips;
        }

        private static EnemyDef[] Defs => new[]
        {
            new EnemyDef
            {
                Stage = 1, Model = "Enemy_1", TargetHeightPx = 28f * 1.3f, // 기존 28px의 1.3배 (우정 요청)
                Clips = new[]
                {
                    new ClipDef { Name = "idle", Frames = 8, Fps = 8f, Pose = SoldierIdle },
                    new ClipDef { Name = "walk", Frames = 8, Fps = 10f, Pose = SoldierWalk },
                },
            },
            new EnemyDef
            {
                Stage = 2, Model = "Enemy_2", TargetHeightPx = 32f, Setup = JackBoxSetup,
                Clips = new[]
                {
                    new ClipDef { Name = "idle", Frames = 10, Fps = 12f, Pose = JackBoxIdle },
                    new ClipDef { Name = "walk", Frames = 8, Fps = 16f, Pose = JackBoxWalk },
                },
            },
            new EnemyDef
            {
                Stage = 3, Model = "Enemy_3", TargetHeightPx = 30f, Setup = DollSetup,
                Clips = new[]
                {
                    new ClipDef { Name = "idle", Frames = 8, Fps = 7f, Pose = DollIdle },
                    new ClipDef { Name = "walk", Frames = 12, Fps = 12f, Pose = DollWalk },
                },
            },
        };

        // ---------------------------------------------------------------- 메뉴

        [MenuItem("Nightmare Teddy/Art/Bake Enemy Animations")]
        public static void BakeAllMenu() => BakeAll();

        /// <summary>3종 모두 굽고 슬라이스·스프라이트 세트까지 갱신. 반환: 만든 시트 경로들.</summary>
        public static List<string> BakeAll()
        {
            var written = new List<string>();
            // 플레이 모드에서는 Read/Write가 꺼진 메시의 uv·삼각형을 읽을 수 없어 빈 시트가 나온다
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[EnemySpriteAnimBaker] 플레이 모드를 끄고 다시 실행하세요.");
                return written;
            }
            foreach (var def in Defs) written.AddRange(Bake(def));
            AssetDatabase.SaveAssets();
            return written;
        }

        /// <summary>디버그: 한 스테이지의 클립을 확대 미리보기 PNG로 저장 (에셋 변경 없음).</summary>
        /// <param name="detail">1이면 실제 크기, 2 이상이면 칸·모델을 그만큼 키워 자세를 자세히 본다.</param>
        public static void Preview(int stage, string outDir, int scale = 3, int detail = 1)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("[EnemySpriteAnimBaker] 플레이 모드를 끄고 다시 실행하세요."); return; }
            var def = Array.Find(Defs, d => d.Stage == stage);
            Cell = 64 * detail;
            PivotPx = 14 * detail;
            debugPpuScale = detail;
            try
            {
                using var rig = new Rig(def);
                Directory.CreateDirectory(outDir);
                foreach (var clip in def.Clips)
                {
                    var sheet = RenderClip(rig, clip);
                    var up = Upscale(sheet, scale, new Color32(90, 90, 110, 255));
                    string suffix = detail > 1 ? "_detail" : "";
                    File.WriteAllBytes(Path.Combine(outDir, $"stage{stage}_{clip.Name}{suffix}.png"), up.EncodeToPNG());
                    Object.DestroyImmediate(sheet);
                    Object.DestroyImmediate(up);
                }
            }
            finally
            {
                Cell = 64;
                PivotPx = 14;
                debugPpuScale = 1f;
            }
        }

        // ---------------------------------------------------------------- 굽기

        private static IEnumerable<string> Bake(EnemyDef def)
        {
            var paths = new List<string>();
            var frameRects = new List<RectInt[,]>();
            using (var rig = new Rig(def))
            {
                foreach (var clip in def.Clips)
                {
                    var rects = def.TrimFrames ? new RectInt[clip.Frames, Columns.Length] : null;
                    var staffTips = clip.StaffTipsPath != null ? new Vector2[clip.Frames * Columns.Length] : null;
                    var sheet = RenderClip(rig, clip, rects, def.GradePixel, staffTips, def.SpritePixelsPerUnit);
                    string path = SheetPath(def, clip);
                    File.WriteAllBytes(path, sheet.EncodeToPNG());
                    if (staffTips != null)
                        File.WriteAllText(clip.StaffTipsPath, JsonUtility.ToJson(new BossStaffTips { tips = staffTips }));
                    Object.DestroyImmediate(sheet);
                    paths.Add(path);
                    frameRects.Add(rects);
                }
            }
            AssetDatabase.Refresh();
            var clipSprites = new Dictionary<string, Sprite[][]>();
            for (int i = 0; i < def.Clips.Length; i++)
                clipSprites[def.Clips[i].Name] = Slice(paths[i], def.Clips[i], frameRects[i], def.SpritePixelsPerUnit);
            UpdateSpriteSet(def, clipSprites);
            return paths;
        }

        private static Texture2D RenderClip(Rig rig, ClipDef clip, RectInt[,] frameRects = null,
            Func<Color32, Color32> gradePixel = null, Vector2[] staffTips = null, float spritePixelsPerUnit = 1f)
        {
            var sheet = new Texture2D(Cell * Columns.Length, Cell * clip.Frames, TextureFormat.RGBA32, false);
            sheet.SetPixels32(new Color32[sheet.width * sheet.height]);
            for (int f = 0; f < clip.Frames; f++)
            {
                rig.Reset();
                clip.Pose(rig, (float)f / clip.Frames);
                rig.Build();
                int rowY = (clip.Frames - 1 - f) * Cell; // 0번 프레임이 맨 위 줄
                for (int c = 0; c < Columns.Length; c++)
                {
                    float groundAngle = c * 45f; // E=0, NE=45, ... 반시계
                    float yaw = 90f - groundAngle;
                    var px = rig.Render(yaw, gradePixel);
                    if (staffTips != null)
                        staffTips[f * Columns.Length + (int)Columns[c]] = rig.StaffTipPixels(yaw) / spritePixelsPerUnit;
                    int columnX = c * Cell;
                    sheet.SetPixels32(columnX, rowY, Cell, Cell, px);
                    if (frameRects != null) frameRects[f, c] = TrimFrame(px, columnX, rowY);
                }
            }
            sheet.Apply();
            return sheet;
        }

        private static string SheetPath(EnemyDef def, ClipDef clip) =>
            $"{def.OutputPrefix ?? $"{ArtDir}/stage{def.Stage}_enemy"}_{clip.Name}.png";

        private static RectInt TrimFrame(Color32[] pixels, int columnX, int rowY)
        {
            // Include the foot anchor even if the projected feet land away from it.
            int left = Cell / 2, right = left, bottom = PivotPx, top = bottom;
            for (int y = 0; y < Cell; y++)
            for (int x = 0; x < Cell; x++)
            {
                if (pixels[y * Cell + x].a == 0) continue;
                left = Mathf.Min(left, x);
                right = Mathf.Max(right, x);
                bottom = Mathf.Min(bottom, y);
                top = Mathf.Max(top, y);
            }
            return new RectInt(columnX + left, rowY + bottom, right - left + 1, top - bottom + 1);
        }

        private static Sprite[][] Slice(string path, ClipDef clip, RectInt[,] frameRects, float pixelsPerUnit)
        {
            string prefix = Path.GetFileNameWithoutExtension(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var existing = new Dictionary<string, GUID>();
            foreach (var r in provider.GetSpriteRects()) existing[r.name] = r.spriteID;

            var rects = new List<SpriteRect>();
            var pairs = new List<SpriteNameFileIdPair>();
            for (int f = 0; f < clip.Frames; f++)
            for (int c = 0; c < Columns.Length; c++)
            {
                string name = SpriteName(prefix, Columns[c], f);
                var id = existing.TryGetValue(name, out var old) ? old : GUID.Generate();
                int columnX = c * Cell;
                int rowY = (clip.Frames - 1 - f) * Cell;
                var rect = frameRects == null ? new RectInt(columnX, rowY, Cell, Cell) : frameRects[f, c];
                rects.Add(new SpriteRect
                {
                    name = name,
                    rect = new Rect(rect.x, rect.y, rect.width, rect.height),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2((columnX + Cell * 0.5f - rect.x) / rect.width,
                        (float)(rowY + PivotPx - rect.y) / rect.height),
                    spriteID = id,
                });
                pairs.Add(new SpriteNameFileIdPair(name, id));
            }
            provider.SetSpriteRects(rects.ToArray());
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(pairs);
            provider.Apply();
            importer.SaveAndReimport();
            return LoadSlicedFrames(path, clip);
        }

        private static Sprite[][] LoadSlicedFrames(string path, ClipDef clip)
        {
            string prefix = Path.GetFileNameWithoutExtension(path);
            var byName = new Dictionary<string, Sprite>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is Sprite s) byName[s.name] = s;
            var result = new Sprite[Columns.Length][];
            for (int c = 0; c < Columns.Length; c++)
            {
                result[c] = new Sprite[clip.Frames];
                for (int f = 0; f < clip.Frames; f++)
                {
                    string name = SpriteName(prefix, Columns[c], f);
                    if (!byName.TryGetValue(name, out result[c][f]))
                        throw new InvalidOperationException($"스프라이트 {name}을 찾을 수 없습니다. ({path})");
                }
            }
            return result;
        }

        private static string SpriteName(string prefix, Dir8 dir, int frame) => $"{prefix}_{dir}_{frame}";

        private static void UpdateSpriteSet(EnemyDef def, Dictionary<string, Sprite[][]> clipSprites, bool keepTiming = false)
        {
            string path = def.SpriteSetPath ?? $"{SetDir}/Anim_EnemyModelStage{def.Stage}.asset";
            var set = AssetDatabase.LoadAssetAtPath<SpriteAnimationSet>(path);
            if (set == null) { Debug.LogError($"[EnemySpriteAnimBaker] {path} 없음"); return; }
            var field = typeof(SpriteAnimationSet).GetField("clips", BindingFlags.NonPublic | BindingFlags.Instance);
            var clips = new List<SpriteAnimationSet.Clip>((SpriteAnimationSet.Clip[])field.GetValue(set));
            foreach (var clipDef in def.Clips)
            {
                var frames = clipSprites[clipDef.Name];
                var clip = clips.Find(c => string.Equals(c.name, clipDef.Name, StringComparison.OrdinalIgnoreCase));
                if (clip == null)
                {
                    clip = new SpriteAnimationSet.Clip { name = clipDef.Name, fps = clipDef.Fps, loop = clipDef.Loop };
                    clips.Add(clip);
                }
                else if (!keepTiming)
                {
                    clip.fps = clipDef.Fps;
                    clip.loop = clipDef.Loop;
                }
                clip.e = frames[0]; clip.ne = frames[1]; clip.n = frames[2]; clip.nw = frames[3];
                clip.w = frames[4]; clip.sw = frames[5]; clip.s = frames[6]; clip.se = frames[7];
            }
            field.SetValue(set, clips.ToArray());
            EditorUtility.SetDirty(set);
        }

        private static Texture2D Upscale(Texture2D src, int s, Color32 bg)
        {
            var dst = new Texture2D(src.width * s, src.height * s, TextureFormat.RGBA32, false);
            var sp = src.GetPixels32();
            var dp = new Color32[dst.width * dst.height];
            for (int y = 0; y < dst.height; y++)
            for (int x = 0; x < dst.width; x++)
            {
                var c = sp[(y / s) * src.width + x / s];
                dp[y * dst.width + x] = c.a > 0 ? c : ((x / s) % Cell == 0 || (y / s) % Cell == 0 ? new Color32(70, 70, 85, 255) : bg);
            }
            dst.SetPixels32(dp);
            dst.Apply();
            return dst;
        }

        // ---------------------------------------------------------------- 리그 + 래스터라이저

        private sealed partial class Rig : IDisposable
        {
            private readonly GameObject root;
            private readonly SkinnedMeshRenderer smr;
            private readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
            private readonly List<(Transform t, Quaternion r, Vector3 p, Vector3 s)> rest = new List<(Transform, Quaternion, Vector3, Vector3)>();
            private readonly Mesh baked = new Mesh();
            private readonly Vector2[] uv;
            private readonly int[] tris;
            private readonly Color32[] tex;
            private readonly int texW, texH;
            private readonly Color tint;
            private readonly float ppu;

            // 프레임마다 Pose가 채우는 값
            /// <summary>정점 단위 변형 (모델 공간, 정면 +Z). 인덱스로 부위를 고른다.</summary>
            public Func<Vector3, int, Vector3> Deform;
            /// <summary>몸 전체 회전 (BodyPivot 기준).</summary>
            public Quaternion BodyRot = Quaternion.identity;
            public Vector3 BodyPivot;
            /// <summary>몸 전체 스케일 (BodyPivot 기준, 찌그러짐).</summary>
            public Vector3 BodyScale = Vector3.one;
            /// <summary>바닥에 붙인 뒤 띄우는 높이 (점프).</summary>
            public float Lift;
            /// <summary>0보다 크면 발밑에 반투명 타원 그림자를 그린다 (반지름, 유닛). 점프 높이를 읽히게 한다.</summary>
            public float ShadowRadius;
            /// <summary>true면 가장 낮은 점을 바닥(0)에 붙인다.</summary>
            public bool Ground = true;
            /// <summary>복제 부위: 이 삼각형들을 한 벌 더 그린다 (정점 변형은 DuplicateDeform).</summary>
            public int[] DuplicateTris;
            public Func<Vector3, int, Vector3> DuplicateDeform;

            // 셋업이 채우는 부위 정보
            public Vector3[] RestVerts; // 모델 공간 쉬는 자세 정점
            public BoneWeight[] Weights;
            public int[] Triangles => tris;
            public Transform[] BoneList;
            public readonly Dictionary<string, object> Data = new Dictionary<string, object>();

            private Vector3[] verts;
            private Vector3[] normals;
            private Vector3[] dupVerts;
            private int[] dupMap; // 복제 정점 → 원본 정점
            private int[] dupTris;
            private float groundY;
            private readonly float modelHeight;

            public Rig(EnemyDef def)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{def.ModelFolder}/{def.Model}.fbx");
                root = Object.Instantiate(prefab);
                root.hideFlags = HideFlags.HideAndDontSave;
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                smr = root.GetComponentInChildren<SkinnedMeshRenderer>();
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    bones[t.name] = t;
                    rest.Add((t, t.localRotation, t.localPosition, t.localScale));
                }
                BoneList = smr.bones;
                Weights = smr.sharedMesh.boneWeights;
                uv = smr.sharedMesh.uv;
                tris = smr.sharedMesh.triangles;

                var mat = smr.sharedMaterial;
                string texturePath = def.TexturePath;
                tint = Color.white;
                if (texturePath == null)
                {
                    var t2d = (mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : mat.mainTexture) as Texture2D;
                    texturePath = AssetDatabase.GetAssetPath(t2d);
                    tint = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
                }
                var readable = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                readable.LoadImage(File.ReadAllBytes(texturePath));
                tex = readable.GetPixels32();
                texW = readable.width;
                texH = readable.height;
                Object.DestroyImmediate(readable);

                Reset();
                Skin();
                RestVerts = (Vector3[])verts.Clone();
                float lower = float.PositiveInfinity, upper = float.NegativeInfinity;
                foreach (var vertex in RestVerts)
                {
                    lower = Mathf.Min(lower, vertex.y);
                    upper = Mathf.Max(upper, vertex.y);
                }
                modelHeight = upper - lower;
                def.Setup?.Invoke(this);

                // 쉬는 자세 S 방향 화면 높이로 ppu를 정한다
                Reset();
                Build();
                float minY = float.MaxValue, maxY = float.MinValue;
                var view = ViewRotation(0f);
                foreach (var v in verts)
                {
                    float y = (view * v).y;
                    minY = Mathf.Min(minY, y);
                    maxY = Mathf.Max(maxY, y);
                }
                ppu = def.TargetHeightPx / (maxY - minY) * debugPpuScale;
            }

            public void Dispose()
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(baked);
            }

            public Transform B(string name) =>
                bones.TryGetValue(name, out var t) ? t : throw new ArgumentException($"뼈 없음: {name}");

            public bool Has(string name) => bones.ContainsKey(name);

            public void Reset()
            {
                foreach (var (t, r, p, s) in rest) { t.localRotation = r; t.localPosition = p; t.localScale = s; }
                Deform = null;
                DuplicateDeform = null;
                BodyRot = Quaternion.identity;
                BodyPivot = Vector3.zero;
                BodyScale = Vector3.one;
                Lift = 0f;
                ShadowRadius = 0f;
                Ground = true;
                staffVisible = false;
            }

            /// <summary>뼈를 월드(모델) 축 기준으로 돌린다. 부모를 먼저 돌려야 한다.</summary>
            public void Rot(string bone, Vector3 axis, float deg)
            {
                var b = B(bone);
                b.rotation = Quaternion.AngleAxis(deg, axis) * b.rotation;
            }

            /// <summary>뼈를 월드 기준으로 옮긴다.</summary>
            public void Move(string bone, Vector3 delta) => B(bone).position += delta;

            private void Skin()
            {
                smr.BakeMesh(baked, true);
                var m = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                var bv = baked.vertices;
                var bn = baked.normals;
                verts ??= new Vector3[bv.Length];
                normals ??= new Vector3[bv.Length];
                for (int i = 0; i < bv.Length; i++)
                {
                    verts[i] = m.MultiplyPoint3x4(bv[i]);
                    normals[i] = m.MultiplyVector(bn[i]).normalized;
                }
            }

            /// <summary>Pose 이후 호출: 스키닝 → 정점 변형 → 몸 전체 변환 → 바닥 맞춤.</summary>
            public void Build()
            {
                Skin();
                var src = (Vector3[])verts.Clone();
                if (Deform != null)
                    for (int i = 0; i < verts.Length; i++) verts[i] = Deform(src[i], i);

                if (DuplicateTris != null && DuplicateDeform != null)
                {
                    if (dupMap == null)
                    {
                        var map = new Dictionary<int, int>();
                        var list = new List<int>();
                        dupTris = new int[DuplicateTris.Length];
                        for (int k = 0; k < DuplicateTris.Length; k++)
                        {
                            int vi = DuplicateTris[k];
                            if (!map.TryGetValue(vi, out int ni)) { ni = list.Count; map[vi] = ni; list.Add(vi); }
                            dupTris[k] = ni;
                        }
                        dupMap = list.ToArray();
                        dupVerts = new Vector3[dupMap.Length];
                    }
                    for (int k = 0; k < dupMap.Length; k++) dupVerts[k] = DuplicateDeform(src[dupMap[k]], dupMap[k]);
                }

                for (int i = 0; i < verts.Length; i++) verts[i] = BodyXf(verts[i]);
                if (dupVerts != null && DuplicateDeform != null)
                    for (int k = 0; k < dupVerts.Length; k++) dupVerts[k] = BodyXf(dupVerts[k]);
                for (int i = 0; i < normals.Length; i++) normals[i] = BodyRot * normals[i];

                groundY = 0f;
                if (Ground)
                {
                    float min = float.MaxValue;
                    foreach (var v in verts) min = Mathf.Min(min, v.y);
                    if (dupVerts != null && DuplicateDeform != null) foreach (var v in dupVerts) min = Mathf.Min(min, v.y);
                    groundY = min;
                }
            }

            private Vector3 BodyXf(Vector3 v)
            {
                var d = v - BodyPivot;
                d = Vector3.Scale(d, BodyScale);
                return BodyPivot + BodyRot * d;
            }

            private static Quaternion ViewRotation(float yawDeg) =>
                Quaternion.Inverse(Quaternion.Euler(Elevation, 0f, 0f)) * Quaternion.Euler(0f, yawDeg, 0f);

            // 화면 공간 조명 방향 (왼쪽 위 앞에서)
            private static readonly Vector3 LightDir = new Vector3(-0.45f, 0.75f, -0.5f).normalized;

            public Color32[] Render(float yawDeg, Func<Color32, Color32> gradePixel)
            {
                int size = Cell * SS;
                var colR = new float[size * size];
                var colG = new float[size * size];
                var colB = new float[size * size];
                var depth = new float[size * size];
                for (int i = 0; i < depth.Length; i++) depth[i] = float.MaxValue;

                var view = ViewRotation(yawDeg);
                var lift = new Vector3(0f, Lift - groundY, 0f);
                float scale = ppu * SS;
                float ox = size * 0.5f, oy = PivotPx * SS;

                var sv = new Vector3[verts.Length];
                var sn = new Vector3[verts.Length];
                for (int i = 0; i < verts.Length; i++)
                {
                    var p = view * (verts[i] + lift);
                    sv[i] = new Vector3(p.x * scale + ox, p.y * scale + oy, p.z);
                    sn[i] = view * normals[i];
                }
                DrawTris(tris, sv, sn, uv, null, size, colR, colG, colB, depth);

                if (dupVerts != null && DuplicateDeform != null)
                {
                    var dv = new Vector3[dupVerts.Length];
                    var dn = new Vector3[dupVerts.Length];
                    var du = new Vector2[dupVerts.Length];
                    for (int k = 0; k < dupVerts.Length; k++)
                    {
                        var p = view * (dupVerts[k] + lift);
                        dv[k] = new Vector3(p.x * scale + ox, p.y * scale + oy, p.z);
                        dn[k] = sn[dupMap[k]];
                        du[k] = uv[dupMap[k]];
                    }
                    DrawTris(dupTris, dv, dn, du, null, size, colR, colG, colB, depth);
                }

                if (staffVisible)
                    DrawStaff(view, lift, scale, ox, oy, size, colR, colG, colB, depth);

                // 다운샘플: 커버리지 40% 이상이면 불투명, 색은 덮인 샘플 평균
                var outPx = new Color32[Cell * Cell];
                int need = Mathf.CeilToInt(SS * SS * 0.4f);
                for (int y = 0; y < Cell; y++)
                for (int x = 0; x < Cell; x++)
                {
                    int n = 0;
                    float r = 0, g = 0, b = 0;
                    for (int sy = 0; sy < SS; sy++)
                    for (int sx = 0; sx < SS; sx++)
                    {
                        int k = (y * SS + sy) * size + x * SS + sx;
                        if (depth[k] == float.MaxValue) continue;
                        n++;
                        r += colR[k]; g += colG[k]; b += colB[k];
                    }
                    if (n < need) continue;
                    var pixel = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(r / n), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(g / n), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(b / n), 0, 255), 255);
                    outPx[y * Cell + x] = gradePixel?.Invoke(pixel) ?? pixel;
                }

                // 바닥 그림자: 발밑(피벗) 중심의 2:1 타원, 몸이 그려지지 않은 칸에만
                if (ShadowRadius > 0f)
                {
                    float rx = ShadowRadius * ppu, ry = rx * 0.5f;
                    float cx = Cell * 0.5f, cy = PivotPx;
                    var shadow = new Color32(30, 16, 34, 120);
                    for (int y = 0; y < Cell; y++)
                    for (int x = 0; x < Cell; x++)
                    {
                        float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                        if (dx * dx + dy * dy <= 1f && outPx[y * Cell + x].a == 0) outPx[y * Cell + x] = shadow;
                    }
                }
                return outPx;
            }

            private void DrawTris(int[] tri, Vector3[] sv, Vector3[] sn, Vector2[] tuv, object _, int size,
                float[] colR, float[] colG, float[] colB, float[] depth)
            {
                for (int t = 0; t < tri.Length; t += 3)
                {
                    int i0 = tri[t], i1 = tri[t + 1], i2 = tri[t + 2];
                    Vector3 a = sv[i0], b = sv[i1], c = sv[i2];
                    float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    if (Mathf.Abs(area) < 1e-6f) continue;
                    int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
                    int maxX = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
                    int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
                    int maxY = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
                    float inv = 1f / area;
                    for (int y = minY; y <= maxY; y++)
                    for (int x = minX; x <= maxX; x++)
                    {
                        float px = x + 0.5f, py = y + 0.5f;
                        float w0 = ((b.x - px) * (c.y - py) - (b.y - py) * (c.x - px)) * inv;
                        float w1 = ((c.x - px) * (a.y - py) - (c.y - py) * (a.x - px)) * inv;
                        float w2 = 1f - w0 - w1;
                        if (w0 < 0f || w1 < 0f || w2 < 0f) continue;
                        float z = a.z * w0 + b.z * w1 + c.z * w2;
                        int k = y * size + x;
                        if (z >= depth[k]) continue;
                        depth[k] = z;

                        var u = tuv[i0] * w0 + tuv[i1] * w1 + tuv[i2] * w2;
                        int tx = Mathf.Clamp((int)(Mathf.Repeat(u.x, 1f) * texW), 0, texW - 1);
                        int ty = Mathf.Clamp((int)(Mathf.Repeat(u.y, 1f) * texH), 0, texH - 1);
                        var texel = tex[ty * texW + tx];
                        var n = (sn[i0] * w0 + sn[i1] * w1 + sn[i2] * w2).normalized;
                        float lambert = Mathf.Max(0f, Vector3.Dot(n, LightDir));
                        float shade = 0.72f + 0.42f * lambert;
                        colR[k] = texel.r * tint.r * shade;
                        colG[k] = texel.g * tint.g * shade;
                        colB[k] = texel.b * tint.b * shade;
                    }
                }
            }
        }

        // ---------------------------------------------------------------- 포즈 공통
        // 모델 공간: 정면 +Z, 오른쪽 +X, 위 +Y. X축 +회전 = 윗부분이 앞으로(아래로 뻗은 다리는 뒤로).

        private static readonly Vector3 AxisX = Vector3.right;
        private static readonly Vector3 AxisY = Vector3.up;
        private static readonly Vector3 AxisZ = Vector3.forward;
        private const float Tau = Mathf.PI * 2f;

        /// <summary>0..1 → 0..1..0 (사인 숨쉬기 곡선).</summary>
        private static float Breath(float t) => 0.5f - 0.5f * Mathf.Cos(t * Tau);

        // ---------------------------------------------------------------- Enemy_1 태엽 병정

        /// <summary>가만히 숨쉬기: 가슴이 1px 오르내리고 어깨·팔이 살짝 따라 움직인다.</summary>
        private static void SoldierIdle(Rig rig, float t)
        {
            float b = Breath(t);
            rig.Move("UpperChest", AxisY * (0.045f * b));
            rig.Rot("Left_UpperArm", AxisZ, -3f * b);
            rig.Rot("Right_UpperArm", AxisZ, 3f * b);
            rig.Rot("Head", AxisX, -2f * b);
        }

        /// <summary>뻣뻣한 걸음: 무릎을 굽히지 않고 다리를 통째로 앞뒤로 휘두르며, 몸은 좌우로 뒤뚱인다.</summary>
        private static void SoldierWalk(Rig rig, float t)
        {
            float s = Mathf.Sin(t * Tau);
            rig.Rot("Hips", AxisZ, 5f * s);                 // 뒤뚱 (지면은 Build가 맞춘다)
            rig.Rot("Left_UpperLeg", AxisX, -28f * s);      // 무릎은 그대로 = 뻣뻣한 다리
            rig.Rot("Right_UpperLeg", AxisX, 28f * s);
            rig.Rot("Left_UpperArm", AxisX, 30f * s);       // 팔은 반대로, 팔꿈치도 펴진 채
            rig.Rot("Right_UpperArm", AxisX, -30f * s);
            rig.Rot("Head", AxisZ, -3f * s);
            rig.BodyRot = Quaternion.AngleAxis(3f, AxisX);   // 살짝 앞으로 기운 행진 자세
        }

        // ---------------------------------------------------------------- Enemy_2 깜짝 상자
        // 뼈 구조가 불규칙해 정점 단위로 움직인다: 상자(Root 가중치)·뚜껑(bone_9)은 고정, 그 위 광대는 용수철 위에 얹힌다.

        private const string JbBoxTop = "jb.boxTop";
        private const string JbPart = "jb.part"; // 0 상자, 1 뚜껑, 2 광대

        private static void JackBoxSetup(Rig rig)
        {
            var part = new int[rig.RestVerts.Length];
            float boxTop = 0f;
            for (int i = 0; i < part.Length; i++)
            {
                string bone = rig.BoneList[rig.Weights[i].boneIndex0].name;
                part[i] = bone == "tripo::Root" ? 0 : bone == "bone_9" ? 1 : 2;
                if (part[i] == 0) boxTop = Mathf.Max(boxTop, rig.RestVerts[i].y);
            }
            rig.Data[JbPart] = part;
            rig.Data[JbBoxTop] = boxTop;
        }

        /// <summary>광대를 용수철 위에서 흔든다. bounce: 위아래(유닛), tiltX/Z: 앞뒤·좌우 기울기(도), squash: 세로 배율.</summary>
        private static Func<Vector3, int, Vector3> JackBoxSpring(Rig rig, float bounce, float tiltX, float tiltZ, float squash)
        {
            var part = (int[])rig.Data[JbPart];
            float top = (float)rig.Data[JbBoxTop];
            var pivot = new Vector3(0f, top - 0.04f, 0f);
            return (v, i) =>
            {
                if (part[i] != 2) return v;
                // 상자 안쪽(아래)은 덜 움직이고, 위로 갈수록 온전히 따라간다 → 용수철이 늘어나는 느낌
                float w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(top - 0.06f, top + 0.10f, v.y));
                var d = v - pivot;
                d.y *= Mathf.Lerp(1f, squash, w);
                var rot = Quaternion.Euler(tiltX * w, 0f, tiltZ * w);
                return pivot + rot * d + AxisY * (bounce * w);
            };
        }

        /// <summary>용수철 띠용: 광대가 위아래로 튕기며 원을 그리듯 흔들린다 (끊김 없는 루프).</summary>
        private static void JackBoxIdle(Rig rig, float t)
        {
            float p = t * Tau;
            // 광대를 상자 밖으로 뽑아 둔 채(얼굴이 항상 보이게) 그 높이를 중심으로 위아래로 튕긴다
            float bounce = 0.13f + 0.06f * Mathf.Sin(2f * p);
            float squash = 1f + 0.12f * Mathf.Sin(2f * p);
            rig.Deform = JackBoxSpring(rig, bounce, 10f * Mathf.Cos(p), 14f * Mathf.Sin(p), squash);
        }


        // 한 번의 돌진(dashTime 0.5초) = 큰 점프 한 번. 8프레임 × 16fps = 0.5초, walk는 돌진 시작에 0번 프레임부터 재생된다.
        // 프레임별 키: 높이(유닛), 세로 배율, 앞으로 기울기(도), 광대 튕김(유닛), 광대 앞뒤 젖힘(도)
        private static readonly float[] JbHopLift = { 0.00f, 0.11f, 0.26f, 0.35f, 0.35f, 0.26f, 0.11f, 0.00f };
        private static readonly float[] JbHopScaleY = { 0.74f, 1.14f, 1.07f, 1.00f, 1.00f, 1.04f, 1.08f, 0.80f };
        private static readonly float[] JbHopTilt = { -10f, 6f, 14f, 18f, 18f, 12f, 6f, 0f };
        private static readonly float[] JbSpringBounce = { -0.05f, -0.03f, 0.02f, 0.05f, 0.05f, 0.03f, 0.00f, -0.06f };
        private static readonly float[] JbSpringTilt = { 6f, -16f, -14f, -6f, -2f, 4f, 10f, 16f };

        /// <summary>
        /// 점프 이동: 웅크렸다가(예비 동작) 앞으로 기울며 높이 뛰어오르고, 착지에서 납작하게 찌그러진다.
        /// 광대는 용수철 위에서 몸보다 늦게 따라와 뜰 때 뒤로 젖혀지고 착지에서 앞으로 튄다. 바닥 그림자가 높이를 보여 준다.
        /// </summary>
        private static void JackBoxWalk(Rig rig, float t)
        {
            int k = Mathf.Clamp(Mathf.RoundToInt(t * JbHopLift.Length), 0, JbHopLift.Length - 1);
            float sy = JbHopScaleY[k];
            float sxz = 1f / Mathf.Sqrt(sy); // 부피 유지
            rig.BodyPivot = Vector3.zero;
            rig.BodyRot = Quaternion.AngleAxis(JbHopTilt[k], AxisX);
            rig.BodyScale = new Vector3(sxz, sy, sxz);
            rig.Lift = JbHopLift[k];
            rig.ShadowRadius = 0.30f * (1f - 0.45f * JbHopLift[k] / 0.35f);
            rig.Deform = JackBoxSpring(rig, JbSpringBounce[k], JbSpringTilt[k], 0f, 1f + 0.6f * JbSpringBounce[k]);
        }

        // ---------------------------------------------------------------- Enemy_3 발레리나
        // 모델은 한 줄기 다리 + 바닥 원판(받침)이다. 원판은 그대로 두고, 다리만 두 다리로 해석해
        // 다리 메시를 한 벌 복제(좌·우)한다. 다리는 뼈 대신 정점 변환으로 움직인다.

        private const string DollLeg = "doll.leg";      // bool[]: 다리 정점 (원판 제외)
        private const string DollCenter = "doll.center"; // Vector2: 다리 중심 (x, z)
        private const float DollHip = 0.40f;     // 다리가 튀튀 안으로 들어가는 높이
        private const float DollFootTop = 0.15f; // 원판 윗면 = 발끝
        private const float DollLegGap = 0.030f; // 다리 중심의 좌우 간격(절반)

        private static void DollSetup(Rig rig)
        {
            int n = rig.RestVerts.Length;
            var leg = new bool[n];
            float cx = 0f, cz = 0f;
            int cn = 0;
            for (int i = 0; i < n; i++)
            {
                var v = rig.RestVerts[i];
                string bone = rig.BoneList[rig.Weights[i].boneIndex0].name;
                if (bone.EndsWith("ToeBase")) continue; // 원판은 그대로
                if (v.y < DollHip + 0.02f && v.y > DollFootTop - 0.01f && bone.Contains("Calf") || bone.EndsWith("_Foot"))
                {
                    leg[i] = true;
                    cx += v.x; cz += v.z; cn++;
                }
            }
            rig.Data[DollLeg] = leg;
            rig.Data[DollCenter] = new Vector2(cx / Mathf.Max(1, cn), cz / Mathf.Max(1, cn));

            var tris = rig.Triangles;
            var dup = new List<int>();
            for (int t = 0; t < tris.Length; t += 3)
                if (leg[tris[t]] && leg[tris[t + 1]] && leg[tris[t + 2]])
                    dup.AddRange(new[] { tris[t], tris[t + 1], tris[t + 2] });
            rig.DuplicateTris = dup.ToArray();
        }

        /// <summary>한 다리 자세. hip: 엉덩이 앞뒤(도, −가 앞), knee: 무릎(도, +가 뒤로 접힘), splay: 옆으로 벌림(도).</summary>
        private struct LegPose
        {
            public float Hip, Knee, Splay;
            public LegPose(float hip, float knee, float splay = 0f) { Hip = hip; Knee = knee; Splay = splay; }
        }

        /// <summary>side: -1 왼쪽, +1 오른쪽. 다리를 조금 가늘게 해 좌우로 나란히 세운 뒤 엉덩이·무릎을 돌린다.</summary>
        private static Func<Vector3, int, Vector3> DollLegXf(Rig rig, float side, LegPose pose)
        {
            var c = (Vector2)rig.Data[DollCenter];
            float sideX = side * DollLegGap;
            float kneeY = (DollHip + DollFootTop) * 0.5f;
            var hipP = new Vector3(sideX, DollHip, c.y);
            var kneeP = new Vector3(sideX, kneeY, c.y);
            var hipRot = Quaternion.AngleAxis(pose.Hip, AxisX) * Quaternion.AngleAxis(side * pose.Splay, AxisZ);
            var kneeRot = Quaternion.AngleAxis(pose.Knee, AxisX);
            return (src, i) =>
            {
                var v = rig.RestVerts[i];
                var p = new Vector3(sideX + (v.x - c.x) * 0.8f, v.y, c.y + (v.z - c.y) * 0.8f);
                if (p.y < kneeY) p = kneeP + kneeRot * (p - kneeP);
                return hipP + hipRot * (p - hipP);
            };
        }

        /// <summary>몸(뼈 포즈 결과)과 원판은 그대로, 원본 다리는 왼다리, 복제 다리는 오른다리로.</summary>
        private static void DollLegs(Rig rig, LegPose left, LegPose right)
        {
            var leg = (bool[])rig.Data[DollLeg];
            var l = DollLegXf(rig, -1f, left);
            rig.Deform = (v, i) => leg[i] ? l(v, i) : v;
            rig.DuplicateDeform = DollLegXf(rig, 1f, right);
        }

        /// <summary>가만히 숨쉬기: 원판 위에 두 발로 서서 가슴·머리가 오르내리고, 머리 위 팔이 살짝 떠오른다.</summary>
        private static void DollIdle(Rig rig, float t)
        {
            float b = Breath(t);
            rig.Move("Spine02", AxisY * (0.035f * b));
            rig.Rot("L_Upperarm", AxisZ, 4f * b);
            rig.Rot("R_Upperarm", AxisZ, -4f * b);
            rig.Rot("Head", AxisX, -3f * b);
            DollLegs(rig, new LegPose(0f, 0f, 1f), new LegPose(0f, 0f, 1f));
        }

        /// <summary>
        /// 원판 위에서 다리 들기: 한 발로 원판을 딛고, 진행 방향 다리를 앞으로 들어 올린다(무릎 살짝).
        /// 다리를 들 때 원판째 살짝 떠올라 통통 뛰듯 나아간다. 루프 동안 두 번, 드는 다리를 번갈아 바꾼다.
        /// </summary>
        private static void DollWalk(Rig rig, float t)
        {
            float h = (t * 2f) % 1f;
            bool leftLeads = t < 0.5f;
            float air = Mathf.Sin(h * Mathf.PI);
            float lift = Mathf.Sin(Mathf.Min(1f, h * 1.2f) * Mathf.PI); // 다리는 몸보다 조금 먼저 올라갔다 내려온다

            var lead = new LegPose(-8f - 74f * lift, 6f + 16f * lift, 3f);
            var stand = new LegPose(0f, 0f, 1f); // 딛는 다리는 원판 위에 곧게
            DollLegs(rig, leftLeads ? lead : stand, leftLeads ? stand : lead);

            rig.Lift = 0.07f * air;
            rig.BodyPivot = Vector3.zero;
            rig.BodyRot = Quaternion.AngleAxis((leftLeads ? 3f : -3f) * air, AxisZ);
            // 팔은 머리 위에서 다리를 들 때 살짝 벌어진다
            rig.Rot("L_Upperarm", AxisZ, 10f * lift);
            rig.Rot("R_Upperarm", AxisZ, -10f * lift);
            rig.Rot("Waist", AxisX, -4f * lift); // 다리를 들 때 상체를 살짝 뒤로 젖혀 균형
            rig.Rot("Head", AxisX, 4f * lift);
        }
    }
}

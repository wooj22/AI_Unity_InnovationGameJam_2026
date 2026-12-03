using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightmareTeddy.Core
{
    /// <summary>
    /// 게임 전체 효과음·BGM 재생. 실행 시 자동으로 만들어져 씬을 넘어 유지된다.
    /// BGM 흐름: Title 씬 → 타이틀곡. Castle Stage 1 입장 → Area1 도입부(오르골만) 반복 → 지역 배너(EnterStage)에서
    /// 비트가 들어간 본편으로 넘어가 본편만 반복. 방 클리어(증강 시작)부터 다음 Stage 배너까지는 같은 곡을 작게(DuckBgm).
    /// Stage 3·5 배너에서 Area2·3으로 교차 페이드, 보스 등장에서 보스곡, 보스 처치에서 멈춘다.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        private class Track
        {
            public AudioSource source;
            public SoundBank.BgmEntry entry;
            public float gain, target;
            public bool intro;
            public int IntroEndSample => entry != null && entry.introEnd > 0f && entry.clip != null
                ? Mathf.Clamp(Mathf.RoundToInt(entry.introEnd * entry.clip.frequency), 0, entry.clip.samples - 1) : 0;
        }

        private static GameAudio instance;
        private SoundBank bank;
        private AudioSource[] sfxSources;
        private int nextSource;
        private readonly Track[] tracks = new Track[2];
        private int active;
        private Bgm currentBgm = Bgm.None;
        private bool ducked;
        private float duckLevel = 1f;
        private readonly Dictionary<Sfx, float> lastPlayed = new Dictionary<Sfx, float>();
        private readonly Dictionary<SoundBank.SfxEntry, AudioClip> trimmed = new Dictionary<SoundBank.SfxEntry, AudioClip>();
        private readonly Dictionary<Sfx, AudioSource> loops = new Dictionary<Sfx, AudioSource>();
        private const string BgmKey = "Menu.BgmVolume", SfxKey = "Menu.SfxVolume";
        private float bgmScale = 1f, sfxScale = 1f;

        /// <summary>설정 화면의 배경음 볼륨 (0~100). 바꾸면 저장한다.</summary>
        public static int BgmSetting
        {
            get => PlayerPrefs.GetInt(BgmKey, 100);
            set
            {
                PlayerPrefs.SetInt(BgmKey, Mathf.Clamp(value, 0, 100));
                PlayerPrefs.Save();
                if (instance != null) instance.bgmScale = BgmSetting / 100f;
            }
        }

        /// <summary>설정 화면의 효과음 볼륨 (0~100). 반복 효과음(레일·환경음)에도 바로 반영된다.</summary>
        public static int SfxSetting
        {
            get => PlayerPrefs.GetInt(SfxKey, 100);
            set
            {
                PlayerPrefs.SetInt(SfxKey, Mathf.Clamp(value, 0, 100));
                PlayerPrefs.Save();
                if (instance == null || instance.bank == null) return;
                instance.sfxScale = SfxSetting / 100f;
                foreach (var loop in instance.loops)
                {
                    var e = instance.bank.Find(loop.Key);
                    if (e != null) loop.Value.volume = e.volume * instance.bank.sfxVolume * instance.sfxScale;
                }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("Game Audio");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<GameAudio>();
        }

        private void Awake()
        {
            // 첫 씬의 sceneLoaded가 Boot의 대입보다 먼저 올 수 있어 여기서 바로 정한다 (타이틀곡 무음 원인).
            instance = this;
            bank = Resources.Load<SoundBank>("SoundBank");
            bgmScale = BgmSetting / 100f;
            sfxScale = SfxSetting / 100f;
            sfxSources = new AudioSource[12];
            for (int i = 0; i < sfxSources.Length; i++)
            {
                sfxSources[i] = gameObject.AddComponent<AudioSource>();
                sfxSources[i].playOnAwake = false;
                // 일시 정지 메뉴 UI음도 들리게 (게임 효과음은 timeScale 0이라 새로 나지 않는다).
                sfxSources[i].ignoreListenerPause = true;
            }
            for (int i = 0; i < tracks.Length; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                // 일시 정지(timeScale 0) 중에도 BGM은 이어진다.
                source.ignoreListenerPause = true;
                tracks[i] = new Track { source = source };
            }
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureListener();
            // Castle의 곡은 RoomController가 Stage에 맞춰 정한다.
            // 에디터에서 플레이를 시작할 때 첫 씬은 Single이 아닌 모드로 들어와 타이틀곡이 안 나왔다.
            // 이 게임은 씬을 겹쳐 불러오지 않으므로 모드는 보지 않는다.
            if (scene.name == GameSession.TitleScene) PlayBgm(Bgm.Title);
            // 성 환경음: Castle에 있는 동안만 BGM 아래 작게 반복한다.
            if (scene.name == GameSession.RoomScene(1)) StartLoop(Sfx.AmbCastle); else StopLoop(Sfx.AmbCastle);
        }

        /// <summary>
        /// 씬에 AudioListener가 없으면(Title 씬) 소리가 아예 안 들리므로 이 오브젝트의 리스너를 켠다.
        /// 씬 카메라에 리스너가 있으면(Castle) 끈다. 효과음·BGM은 2D라 리스너 위치와 상관없다.
        /// </summary>
        private void EnsureListener()
        {
            if (!TryGetComponent<AudioListener>(out var own)) own = gameObject.AddComponent<AudioListener>();
            own.enabled = false;
            bool sceneHasListener = false;
            foreach (var listener in FindObjectsByType<AudioListener>())
                if (listener != own && listener.isActiveAndEnabled) sceneHasListener = true;
            own.enabled = !sceneHasListener;
        }

        /// <summary>효과음을 낸다. 클립이 없으면 false (호출 측이 기존 합성음을 쓸 수 있게).</summary>
        public static bool Play(Sfx id, float volumeScale = 1f)
        {
            if (instance == null || instance.bank == null) return false;
            var e = instance.bank.Find(id);
            if (e == null || e.clip == null) return false;
            float now = Time.unscaledTime;
            if (instance.lastPlayed.TryGetValue(id, out float last) && now - last < e.minInterval) return true;
            instance.lastPlayed[id] = now;
            // 피치는 소스 단위라, 소스를 돌려 가며 써서 이미 울리는 소리의 피치가 바뀌지 않게 한다.
            var source = instance.sfxSources[instance.nextSource];
            instance.nextSource = (instance.nextSource + 1) % instance.sfxSources.Length;
            source.pitch = Random.Range(e.pitch.x, e.pitch.y);
            source.PlayOneShot(instance.Trimmed(e), e.volume * instance.bank.sfxVolume * instance.sfxScale * volumeScale);
            return true;
        }

        /// <summary>계속 도는 효과음(레일 주행 등)을 켠다. 이미 돌고 있으면 그대로 둔다.</summary>
        public static void StartLoop(Sfx id)
        {
            if (instance == null || instance.bank == null) return;
            var e = instance.bank.Find(id);
            if (e == null || e.clip == null) return;
            if (!instance.loops.TryGetValue(id, out var source))
            {
                source = instance.gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                instance.loops[id] = source;
            }
            source.volume = e.volume * instance.bank.sfxVolume * instance.sfxScale;
            if (source.isPlaying) return;
            source.clip = instance.Trimmed(e);
            source.pitch = 1f;
            source.Play();
        }

        public static void StopLoop(Sfx id)
        {
            if (instance != null && instance.loops.TryGetValue(id, out var source)) source.Stop();
        }

        /// <summary>trimStart·trimLength를 준 항목은 그 구간만 잘라 짧은 페이드를 입힌 사본을 한 번 만들어 쓴다.</summary>
        private AudioClip Trimmed(SoundBank.SfxEntry e)
        {
            if (e.trimStart <= 0f && e.trimLength <= 0f) return e.clip;
            if (trimmed.TryGetValue(e, out var cached)) return cached;
            var clip = e.clip;
            int ch = clip.channels, rate = clip.frequency;
            int start = Mathf.Clamp(Mathf.RoundToInt(e.trimStart * rate), 0, clip.samples - 1);
            int length = e.trimLength > 0f ? Mathf.RoundToInt(e.trimLength * rate) : clip.samples - start;
            length = Mathf.Clamp(length, 1, clip.samples - start);
            var data = new float[length * ch];
            if (!clip.GetData(data, start)) return trimmed[e] = clip;
            int fade = Mathf.Min(length / 4, Mathf.RoundToInt(0.004f * rate));
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                for (int c = 0; c < ch; c++)
                {
                    data[i * ch + c] *= k;
                    data[(length - 1 - i) * ch + c] *= k;
                }
            }
            var copy = AudioClip.Create(clip.name + " (trim)", length, ch, rate, false);
            copy.SetData(data, 0);
            return trimmed[e] = copy;
        }

        /// <summary>곡을 본편으로 튼다 (도입부가 있는 곡이면 비트 구간부터). 볼륨 줄임도 푼다.</summary>
        public static void PlayBgm(Bgm id) => instance?.Switch(id, false);

        /// <summary>도입부(오르골만)를 반복한다. 도입부가 없는 곡은 본편과 같다.</summary>
        public static void PlayBgmIntro(Bgm id) => instance?.Switch(id, true);

        public static void StopBgm() => instance?.Switch(Bgm.None, false);

        public static bool HasBgm(Bgm id) => instance != null && instance.bank != null && instance.bank.Find(id)?.clip != null;

        /// <summary>증강 시작 ~ 다음 Stage 배너까지 곡을 유지한 채 볼륨만 줄인다.</summary>
        public static void DuckBgm()
        {
            if (instance != null) instance.ducked = true;
        }

        /// <summary>Stage 지역 배너가 뜨는 순간. 그 Stage의 곡 본편을 원래 볼륨으로 튼다. 보스 방은 보스가 정한다.</summary>
        public static void EnterStage(int roomIndex)
        {
            if (roomIndex >= 7) return;
            PlayBgm(roomIndex <= 2 ? Bgm.Area1 : roomIndex <= 4 ? Bgm.Area2 : Bgm.Area3);
        }

        private void Switch(Bgm id, bool intro)
        {
            ducked = false;
            var current = tracks[active];
            if (id == currentBgm)
            {
                // 같은 곡: 도입부 → 본편 전환만 처리 (본편 첫 박에서 교차 페이드).
                if (current.intro && !intro && current.IntroEndSample > 0) StartTrack(current.entry, false);
                return;
            }
            currentBgm = id;
            var e = bank != null ? bank.Find(id) : null;
            if (e == null || e.clip == null)
            {
                current.target = 0f;
                return;
            }
            StartTrack(e, intro);
        }

        private void StartTrack(SoundBank.BgmEntry entry, bool intro)
        {
            tracks[active].target = 0f;
            active = 1 - active;
            var t = tracks[active];
            t.entry = entry;
            t.intro = intro && entry.introEnd > 0f;
            t.source.Stop();
            t.source.clip = entry.clip;
            t.source.timeSamples = t.intro ? 0 : t.IntroEndSample;
            t.gain = 0f;
            t.target = 1f;
            t.source.Play();
        }

        private void Update()
        {
            if (bank == null) return;
            float dt = Time.unscaledDeltaTime;
            duckLevel = Mathf.MoveTowards(duckLevel, ducked ? bank.duckVolume : 1f, dt / Mathf.Max(0.01f, bank.duckTime));
            float fadeStep = dt / Mathf.Max(0.01f, bank.bgmFade);
            foreach (var t in tracks)
            {
                if (t.entry == null || !t.source.isPlaying) continue;
                t.gain = Mathf.MoveTowards(t.gain, t.target, fadeStep);
                if (t.gain <= 0f && t.target <= 0f)
                {
                    t.source.Stop();
                    continue;
                }
                t.source.volume = t.gain * t.entry.volume * bank.bgmVolume * bgmScale * duckLevel;

                // 도입부가 있는 곡의 반복 구간: 도입부는 [0, introEnd), 본편은 [introEnd, 끝).
                int introEnd = t.IntroEndSample;
                if (introEnd <= 0) continue;
                if (t.intro && t.source.timeSamples >= introEnd) t.source.timeSamples -= introEnd;
                else if (!t.intro && t.source.timeSamples < introEnd) t.source.timeSamples += introEnd;
            }
        }
    }
}

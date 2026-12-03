using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NightmareTeddy.Core
{
    /// <summary>
    /// 씬 전환 + 페이드 (문서 09 §7-2). 처음 쓰일 때 스스로 만들어지고 DontDestroyOnLoad로 남는다.
    /// 페이드·로드 대기는 실시간. 로드 중 중복 호출은 무시. 입력 막기/허용은 각 씬(RoomController)이 IsBusy를 보고 한다.
    /// </summary>
    public class SceneFlow : MonoBehaviour
    {
        public enum FadeColor { Black, White }

        public const float RoomFade = 0.4f;

        private static SceneFlow instance;
        private Image overlay;

        public static bool IsBusy { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { instance = null; IsBusy = false; }

        private static SceneFlow Instance
        {
            get
            {
                if (instance != null) return instance;
                var go = new GameObject("SceneFlow");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<SceneFlow>();
                instance.BuildOverlay();
                return instance;
            }
        }

        public static void Load(string scene, FadeColor color = FadeColor.Black, float fadeTime = RoomFade,
            float? revealTime = null)
        {
            if (IsBusy) return;
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogWarning($"[SceneFlow] 빌드 설정에 없는 씬: {scene}");
                return;
            }
            Instance.StartCoroutine(Instance.Run(scene, color, fadeTime, revealTime ?? fadeTime));
        }

        private IEnumerator Run(string scene, FadeColor color, float fadeTime, float revealTime)
        {
            IsBusy = true;
            Time.timeScale = 1f;
            overlay.color = color == FadeColor.White ? new Color(1, 1, 1, 0) : new Color(0, 0, 0, 0);
            overlay.raycastTarget = true;
            yield return Fade(0f, 1f, fadeTime);

            var op = SceneManager.LoadSceneAsync(scene);
            while (!op.isDone) yield return null;

            yield return Fade(1f, 0f, revealTime);
            overlay.raycastTarget = false;
            IsBusy = false;
        }

        private IEnumerator Fade(float from, float to, float time)
        {
            var c = overlay.color;
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
            {
                c.a = Mathf.Lerp(from, to, t / time);
                overlay.color = c;
                yield return null;
            }
            c.a = to;
            overlay.color = c;
        }

        private void BuildOverlay()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var img = new GameObject("Fade").AddComponent<Image>();
            img.transform.SetParent(transform, false);
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            img.color = new Color(0, 0, 0, 0);
            img.raycastTarget = false;
            overlay = img;
        }
    }
}

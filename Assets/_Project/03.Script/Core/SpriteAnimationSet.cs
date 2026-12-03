using System;
using UnityEngine;

namespace NightmareTeddy.Core
{
    /// <summary>
    /// 애니 이름 × 방향 → 스프라이트 배열 (문서 15).
    /// - 클립 이름은 파일 이름의 애니 토큰 그대로 (teddy_<b>slash1</b>_SE → "slash1").
    /// - se/ne에는 슬라이스된 스프라이트 &lt;file&gt;_0, _1, ... 를 순서대로 넣는다.
    /// - 한 방향만 있는 애니(dead, hidden, pop 등)는 se에만 넣는다. ne가 비면 se를 쓴다.
    /// - 기존 세트는 SE·NE를 좌우 반전하고, eightDirectional 세트는 8방향 원본을 사용한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Nightmare Teddy/Sprite Animation Set", fileName = "Anim_")]
    public class SpriteAnimationSet : ScriptableObject
    {
        [Serializable]
        public class Clip
        {
            public string name;
            public float fps = 10f;
            public bool loop = true;
            public Sprite[] se;
            public Sprite[] ne;
            public Sprite[] e;
            public Sprite[] n;
            public Sprite[] nw;
            public Sprite[] w;
            public Sprite[] sw;
            public Sprite[] s;

            public Sprite[] Frames(Dir8 spriteDir)
            {
                var frames = spriteDir switch
                {
                    Dir8.E => e,
                    Dir8.NE => ne,
                    Dir8.N => n,
                    Dir8.NW => nw,
                    Dir8.W => w,
                    Dir8.SW => sw,
                    Dir8.S => s,
                    _ => se
                };
                return frames != null && frames.Length > 0 ? frames : se;
            }

            /// <summary>재생 시간(초). 루프가 아니면 마지막 프레임에서 멈추는 시점.</summary>
            public float Duration => se == null || fps <= 0f ? 0f : se.Length / fps;
        }

        [SerializeField] private bool eightDirectional;
        [SerializeField] private Clip[] clips = Array.Empty<Clip>();

        public bool EightDirectional => eightDirectional;

        public Clip Find(string clipName)
        {
            foreach (var c in clips)
                if (string.Equals(c.name, clipName, StringComparison.OrdinalIgnoreCase)) return c;
            return null;
        }
    }
}

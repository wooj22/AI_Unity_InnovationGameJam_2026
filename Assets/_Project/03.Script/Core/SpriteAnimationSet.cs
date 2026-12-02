using System;
using UnityEngine;

namespace NightmareTeddy.Core
{
    /// <summary>
    /// 애니 이름 × 방향(SE·NE) → 스프라이트 배열 (문서 15). DirectionalSpriteAnimator가 읽는다.
    /// - 클립 이름은 파일 이름의 애니 토큰 그대로 (teddy_<b>slash1</b>_SE → "slash1").
    /// - se/ne에는 슬라이스된 스프라이트 &lt;file&gt;_0, _1, ... 를 순서대로 넣는다.
    /// - 한 방향만 있는 애니(dead, hidden, pop 등)는 se에만 넣는다. ne가 비면 se를 쓴다.
    /// - SW·NW는 SE·NE를 좌우 반전해서 그린다 (애니메이터가 처리).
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

            /// <summary>그려진 방향(SE 또는 NE)의 프레임. NE가 비면 SE.</summary>
            public Sprite[] Frames(Dir8 spriteDir) =>
                spriteDir == Dir8.NE && ne != null && ne.Length > 0 ? ne : se;

            /// <summary>재생 시간(초). 루프가 아니면 마지막 프레임에서 멈추는 시점.</summary>
            public float Duration => se == null || fps <= 0f ? 0f : se.Length / fps;
        }

        [SerializeField] private Clip[] clips = Array.Empty<Clip>();

        public Clip Find(string clipName)
        {
            foreach (var c in clips)
                if (string.Equals(c.name, clipName, StringComparison.OrdinalIgnoreCase)) return c;
            return null;
        }
    }
}

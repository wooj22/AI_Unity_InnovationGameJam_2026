namespace NightmareTeddy.Combat
{
    /// <summary>데미지를 받는 대상 (몬스터, 보스). 문서 04 §3.</summary>
    public interface IDamageable
    {
        float Health { get; }
        void TakeDamage(DamageInfo info);
    }
}

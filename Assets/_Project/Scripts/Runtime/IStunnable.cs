namespace HH
{
    /// <summary>Anything the poker can knock down for a while (the chaser ~60 s and the crawler ~90 s, Day 5).</summary>
    public interface IStunnable
    {
        bool IsStunned { get; }
        /// <summary>How long one poker hit keeps this enemy down.</summary>
        float StunSeconds { get; }
        void Stun(float seconds);
    }
}

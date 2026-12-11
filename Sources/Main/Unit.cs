namespace DevOnBike.LeMonad
{
    /// <summary>
    /// Represents the absence of a meaningful value (a functional "void").
    /// Use as TValue in Result when the operation returns nothing, e.g. Result&lt;Unit, TError&gt;.
    /// </summary>
    public readonly record struct Unit
    {
        /// <summary>
        /// The single instance of Unit.
        /// </summary>
        public static Unit Value => default;
    }
}

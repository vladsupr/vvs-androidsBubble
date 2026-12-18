using Game.Core.Evil;

namespace Game.Core.Drops
{
    /// <summary>
    /// The built-in drop kinds, as data.
    ///
    /// <para><b>How to add a drop kind</b></para>
    /// <list type="number">
    /// <item>Add a definition to <see cref="Create"/> (or to <c>GameConfig.Drops.Types</c> at runtime): id, name, size,
    /// fall speed, warning seconds, asset keys, a rule (when it appears) and an effect (what collecting it does).</item>
    /// <item>Reuse the registered rules (<c>livesPaced</c>) and effects (<c>gainLife</c>) where you can. Only for a new
    /// kind of timing or effect: write one class implementing <see cref="IDropRule"/> or <see cref="IDropEffect"/> and
    /// register it by id in <see cref="DropRegistry.CreateDefault"/>.</item>
    /// <item>Optional look and sound: the presentation looks them up by <c>VisualKey</c> / <c>AudioKey</c>; unknown keys
    /// fall back to a generic gold drop.</item>
    /// </list>
    /// </summary>
    public static class DropDefaults
    {
        public const string Health = "health";

        /// <summary>A fresh copy of the default kinds (callers may tweak it).</summary>
        public static DropDefinition[] Create() => new[]
        {
            new DropDefinition
            {
                Id = Health, Name = "Health",
                Size = 0.4f, FallSpeed = 0.5f, WarningSeconds = 1f,
                VisualKey = "drop.health", AudioKey = "drop.health",
                // Fewer lives, more hearts: on average every 30 s at 1 life ... 150 s at 4; never at 5 (the maximum).
                Rule = new BehaviorSpec("livesPaced").With("meanAt1", 30f).With("meanAt2", 60f).With("meanAt3", 90f)
                    .With("meanAt4", 150f).With("jitter", 0.5f),
                Effect = new BehaviorSpec("gainLife").With("count", 1f),
            },
        };
    }
}

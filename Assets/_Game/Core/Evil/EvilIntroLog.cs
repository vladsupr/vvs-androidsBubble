using System;

namespace Game.Core.Evil
{
    /// <summary>
    /// Remembers, per device, which evil types the player has already been introduced to, so each type's intro
    /// banner shows only once. Stored as <c>evil_intro_&lt;id&gt;</c> = 1; the write is flushed with the store's
    /// next save (pause or quit), like every other setting.
    /// </summary>
    public sealed class EvilIntroLog
    {
        public const string KeyPrefix = "evil_intro_";

        readonly IKeyValueStore _store;

        public EvilIntroLog(IKeyValueStore store) => _store = store ?? throw new ArgumentNullException(nameof(store));

        public bool WasShown(string typeId) => _store.GetInt(KeyPrefix + typeId, 0) != 0;

        /// <summary>True the first time it is asked about <paramref name="typeId"/>, then false forever.</summary>
        public bool TryMarkShown(string typeId)
        {
            if (WasShown(typeId)) return false;
            _store.SetInt(KeyPrefix + typeId, 1);
            return true;
        }
    }
}

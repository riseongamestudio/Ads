namespace RiseOn.Ads.AdMob.Native {
    /// <summary>
    /// Why something failed.<br/>
    /// It is reported only on the failure events, so a caller never has to test a code to find out whether anything went wrong at all.
    /// </summary>
    public readonly struct AdError {
        /// <summary>
        /// The load failure of a native pool that stopped loading: the last ads its ad unit served fit no place showing them on this device.<br/>
        /// It loads again when a place asks for a size those ads were not tried at.
        /// </summary>
        public const int PoolStalled = -3;

        public readonly int    Code;
        public readonly string Message;

        internal AdError(int code, string message) {
            Code    = code;
            Message = message ?? string.Empty;
        }

        public override string ToString() {
            return "[" + Code + "] " + Message;
        }
    }
}
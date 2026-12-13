using System.Windows.Forms;

namespace Assistant
{
    /// <summary>
    /// Marks the movement key this process is about to inject, so the hotkey
    /// dispatcher can tell it apart from a key the player pressed.
    ///
    /// OSIClient drives the character by sending real key messages, and every one
    /// of them comes back through the native keyboard hook looking exactly like a
    /// press from the player. A hotkey bound to a navigation key would then fire
    /// once per scripted step - walking west injects Home, which is commonly bound
    /// to a Dress list.
    ///
    /// One slot is the real invariant: movement goes through a single injector and
    /// is throttled by <see cref="Player.WalkSemaphore"/>, so only one injected key
    /// is ever in flight.
    /// </summary>
    internal static class InjectedKey
    {
        private static volatile int m_Vk;

        /// <summary>A key this process is about to inject.</summary>
        internal static void Arm(Keys key) => m_Vk = (int)(key & Keys.KeyCode);

        /// <summary>No injected key is in flight any more.</summary>
        internal static void Clear() => m_Vk = 0;

        /// <summary>
        /// True when <paramref name="key"/> is the key this process injected.
        /// Only the virtual key is compared: a run injects "^" plus the key, so the
        /// event arrives carrying Control while the binding itself is plain.
        /// </summary>
        internal static bool Matches(Keys key) => m_Vk != 0 && m_Vk == (int)(key & Keys.KeyCode);
    }
}

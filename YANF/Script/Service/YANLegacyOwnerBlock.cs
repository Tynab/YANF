using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace YANF.Script.Service
{
    /// <summary>
    /// Keeps the owner form of a legacy screen service (<see cref="YANLoadScrService"/>, <see cref="YANWaitScrService"/>,
    /// <see cref="YANUpdScrService"/>) from taking input while the screen is up, as <see cref="YANLoader"/> does: in 2.0.0 the owner
    /// stayed enabled, so clicks made while the UI thread was busy ran afterwards (a second click on a button started the work again).
    /// The owner is disabled only when the service is started on its UI thread; it gets its input back when the service is stopped,
    /// on its UI thread, after the mouse and key messages queued for it meanwhile are dropped. An owner that was already disabled
    /// (by a <see cref="YANLoader"/> or a modal dialog) is left as it is.
    /// </summary>
    internal sealed class YANLegacyOwnerBlock
    {
        #region Fields
        private const uint PM_REMOVE = 0x0001;
        private const uint WM_KEYFIRST = 0x0100;
        private const uint WM_KEYLAST = 0x0109;
        private const uint WM_MOUSEFIRST = 0x0200;
        private const uint WM_MOUSELAST = 0x020E;
        private readonly Form _owner;
        private readonly IntPtr _hwnd;
        private readonly IntPtr _focus;
        private int _is_Released;
        #endregion

        #region Constructors
        private YANLegacyOwnerBlock(Form owner, IntPtr hwnd, IntPtr focus)
        {
            _owner = owner;
            _hwnd = hwnd;
            _focus = focus;
        }
        #endregion

        #region Methods
        /// <summary>
        /// Disables <paramref name="owner"/> when it is an enabled, created form of the calling thread; returns null otherwise
        /// (no owner, another thread, or already disabled), and then <see cref="Leave"/> has nothing to give back.
        /// </summary>
        public static YANLegacyOwnerBlock Enter(Form owner)
        {
            if (owner == null || owner.IsDisposed || !owner.IsHandleCreated || owner.InvokeRequired)
            {
                return null;
            }
            var native = YANLoaderScope.Native;
            var hwnd = owner.Handle;
            // A disabled window loses the focus: remember the control that had it, to give it back
            var focus = native.GetFocus();
            if (focus != hwnd && !native.IsChild(hwnd, focus))
            {
                focus = IntPtr.Zero;
            }
            // EnableWindow returns true when the window was already disabled: then it is not this block's to enable again
            return native.EnableWindow(hwnd, false) ? null : new YANLegacyOwnerBlock(owner, hwnd, focus);
        }

        /// <summary>
        /// Gives the owner its input back, once, on its UI thread (at once when called there, posted otherwise).
        /// </summary>
        public void Leave()
        {
            if (Interlocked.Exchange(ref _is_Released, 1) != 0)
            {
                return;
            }
            if (!_owner.IsHandleCreated || !_owner.InvokeRequired)
            {
                ReleaseOnUi();
                return;
            }
            try
            {
                _ = _owner.BeginInvoke((MethodInvoker)ReleaseOnUi);
            }
            catch (InvalidOperationException)
            {
                // The owner's handle is gone: nothing to enable
            }
        }

        // UI thread: drop the clicks and keys queued for the owner (and its controls) while it was blocked, then enable it
        private void ReleaseOnUi()
        {
            if (_owner.IsDisposed || !_owner.IsHandleCreated || _owner.Handle != _hwnd)
            {
                // Destroyed or recreated meanwhile: the new window was never disabled
                return;
            }
            var native = YANLoaderScope.Native;
            FlushInput(_hwnd);
            _ = native.EnableWindow(_hwnd, true);
            // Give the focus back to the control that had it, unless the user moved it meanwhile
            if (_focus != IntPtr.Zero && native.GetFocus() == IntPtr.Zero && (_focus == _hwnd || native.IsChild(_hwnd, _focus)))
            {
                native.SetFocus(_focus);
            }
        }

        private static void FlushInput(IntPtr hwnd)
        {
            try
            {
                // A filter window also takes the messages of its child windows
                while (PeekMessage(out _, hwnd, WM_MOUSEFIRST, WM_MOUSELAST, PM_REMOVE))
                {
                }
                while (PeekMessage(out _, hwnd, WM_KEYFIRST, WM_KEYLAST, PM_REMOVE))
                {
                }
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
            {
                // No user32 (Mono): nothing queued to drop
            }
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool PeekMessage(out NativeMessage lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax, uint wRemoveMsg);
        #endregion

        #region Nested types
        // MSG
        [StructLayout(LayoutKind.Sequential)]
        private struct NativeMessage
        {
            public IntPtr hwnd;
            public uint message;
            public IntPtr wParam;
            public IntPtr lParam;
            public uint time;
            public int ptX;
            public int ptY;
        }
        #endregion
    }
}

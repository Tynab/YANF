using System;
using System.Threading;
using System.Windows.Forms;
using YANF.Screen;

namespace YANF.Script.Service
{
    public class YANLoadScrService : IYANDlvScrService
    {
        #region Fields
        private YANOverlayHost<YANLoadScreen> _host;
        private YANLegacyOwnerBlock _block;
        #endregion

        #region Properties
        public int Corner { get; set; } = 0;
        public bool IsTop { get; set; } = false;
        #endregion

        #region Methods
        // Implementation OnLoader
        public void OnLoader(Form pFrm)
        {
            if (pFrm == null)
            {
                throw new ArgumentNullException(nameof(pFrm));
            }
            // Snapshot on the calling thread: the screen is built on its own thread
            var bounds = pFrm.Bounds;
            var corner = Corner;
            var isTop = IsTop;
            var host = new YANOverlayHost<YANLoadScreen>(() => new YANLoadScreen(bounds, corner, isTop));
            Interlocked.Exchange(ref _host, host)?.Close();
            // The form takes no input while the screen is up (when started on its UI thread): clicks made meanwhile used to run afterwards
            Interlocked.Exchange(ref _block, null)?.Leave();
            Volatile.Write(ref _block, YANLegacyOwnerBlock.Enter(pFrm));
            try
            {
                host.Start();
            }
            catch
            {
                Interlocked.Exchange(ref _block, null)?.Leave();
                throw;
            }
        }

        // Implementation OffLoader
        public void OffLoader()
        {
            // Give the form its input back before the screen closes, so that it can be activated again when the screen goes away
            Interlocked.Exchange(ref _block, null)?.Leave();
            Interlocked.Exchange(ref _host, null)?.Close();
        }

        // Implementation UpdateValue
        public void PublishValue(int percent, string capacity, int width) => Volatile.Read(ref _host)?.Publish(s => s.SetProgress(percent, capacity));
        #endregion
    }
}

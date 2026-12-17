using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using YANF.Screen;
using static System.Windows.Forms.FormWindowState;

namespace YANF.Script.Service
{
    public class YANUpdScrService : IYANDlvScrService
    {
        #region Fields
        private YANOverlayHost<YANUpdateScreen> _host;
        private YANLegacyOwnerBlock _block;
        #endregion

        #region Methods
        // Implementation OnLoader
        public void OnLoader(Form pFrm)
        {
            // Snapshot on the calling thread: the box is centred on pFrm (on the screen, as before, when there is no usable pFrm)
            Rectangle? bounds = pFrm != null && pFrm.WindowState != Minimized ? pFrm.Bounds : null;
            var host = new YANOverlayHost<YANUpdateScreen>(() => bounds.HasValue ? new YANUpdateScreen(bounds.Value) : new YANUpdateScreen());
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
        // The caller's width is in 96-dpi pixels out of YANConstant.W_UPDATE_SCR (1.0.x contract; the same pixels at 96 dpi) and is scaled
        // with the screen; YANLoader computes the bar from the screen's own width instead
        public void PublishValue(int percent, string capacity, int width) => Volatile.Read(ref _host)?.Publish(s => s.ShowValues(percent, capacity, width));
        #endregion
    }
}
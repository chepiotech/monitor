// Core
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Media.Imaging;

namespace Chepio.Monitor
{
    internal static class ApplicationIcon
    {
        private static readonly IconBitmapDecoder Images = Decode();
        private static IconBitmapDecoder Decode()
        {
            using (var stream = typeof(ApplicationIcon).Assembly.GetManifestResourceStream("Monitor.ico"))
                return new IconBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        }
        internal static BitmapFrame WindowImage { get { return Images.Frames.Last(); } }
        internal static BitmapFrame HeaderImage { get { return Images.Frames.First(frame => frame.PixelWidth == 64); } }
        internal static Icon ForTray()
        {
            using (var stream = typeof(ApplicationIcon).Assembly.GetManifestResourceStream("Monitor.ico"))
            using (var icon = new Icon(stream, SystemInformation.SmallIconSize)) return (Icon)icon.Clone();
        }
    }
}

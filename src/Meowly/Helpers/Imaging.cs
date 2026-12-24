using System;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Meowly;

public static class Imaging
{
    /// <summary>Carica un'immagine dalle risorse (pack URI) congelata.</summary>
    public static ImageSource FromResource(string relative)
    {
        var bi = new BitmapImage();
        bi.BeginInit();
        bi.UriSource = new Uri("pack://application:,,,/" + relative.TrimStart('/'), UriKind.Absolute);
        bi.CacheOption = BitmapCacheOption.OnLoad;
        bi.EndInit();
        bi.Freeze();
        return bi;
    }

    /// <summary>Carica un file immagine senza tenerlo bloccato su disco.</summary>
    public static ImageSource FromFile(string path)
    {
        var bi = new BitmapImage();
        bi.BeginInit();
        bi.UriSource = new Uri(path, UriKind.Absolute);
        bi.CacheOption = BitmapCacheOption.OnLoad;
        bi.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
        bi.EndInit();
        bi.Freeze();
        return bi;
    }

    static readonly System.Collections.Generic.Dictionary<ImageSource, ImageSource> GrayCache = new();

    /// <summary>Versione in scala di grigi (alfa conservato) e un po' sbiadita di un'icona: per gli elementi il cui bersaglio non esiste più.</summary>
    public static ImageSource Gray(ImageSource src)
    {
        if (GrayCache.TryGetValue(src, out var hit)) return hit;
        ImageSource result = src;
        try
        {
            if (src is BitmapSource bs)
            {
                var conv = new FormatConvertedBitmap(bs, PixelFormats.Bgra32, null, 0);
                int w = conv.PixelWidth, h = conv.PixelHeight, stride = w * 4;
                var px = new byte[stride * h];
                conv.CopyPixels(px, stride, 0);
                for (int i = 0; i < px.Length; i += 4)
                {
                    byte g = (byte)(0.114 * px[i] + 0.587 * px[i + 1] + 0.299 * px[i + 2]);
                    px[i] = px[i + 1] = px[i + 2] = g;
                    px[i + 3] = (byte)(px[i + 3] * 0.6);   // sbiadita
                }
                var wb = BitmapSource.Create(w, h, conv.DpiX, conv.DpiY, PixelFormats.Bgra32, null, px, stride);
                wb.Freeze();
                result = wb;
            }
        }
        catch { }
        GrayCache[src] = result;
        return result;
    }

    public static BitmapSource FromHBitmapAlpha(IntPtr hbm)
    {
        var s = Imaging2.Create(hbm);
        s.Freeze();
        return s;
    }

    static class Imaging2
    {
        public static BitmapSource Create(IntPtr hbm) =>
            System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(
                hbm, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
    }
}

using System;
using System.IO;
using System.Windows.Media.Imaging;

namespace EPet;

/// <summary>Loads pet images (static and animated) from disk.</summary>
public static class ImageLoader
{
    public static bool IsSupported(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        return ext is ".png" or ".gif" or ".jpg" or ".jpeg" or ".bmp";
    }

    public static BitmapSource Load(string path)
    {
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
            bitmap.UriSource = new Uri(path, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>First frame (for GIFs) or the image itself, used in the list.</summary>
    public static BitmapSource Preview(PetModel pet)
    {
        var path = PetStore.ImagePath(pet);
        if (!File.Exists(path)) return null;

        if (pet.IsGif)
        {
            try
            {
                using var stream = File.OpenRead(path);
                var decoder = new GifBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                if (decoder.Frames.Count > 0)
                {
                    var first = decoder.Frames[0];
                    first.Freeze();
                    return first;
                }
            }
            catch
            {
                // Fall through to the plain image loader.
            }
        }

        return Load(path);
    }
}

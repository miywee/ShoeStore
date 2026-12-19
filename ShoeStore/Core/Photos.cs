using System;
using System.IO;
using System.Windows.Media.Imaging;
using System.Windows.Media;

namespace ShoeStore.Core
{
    public static class Photos
    {
        public static string Folder => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");

        public static string Resolve(string name)
        {
            string path = Path.Combine(Folder, Path.GetFileName(name ?? ""));
            if (File.Exists(path))
            {
                return path;
            }
            string fileName = Path.GetFileNameWithoutExtension(name ?? "");
            int number;
            if (int.TryParse(fileName, out number) && number >= 1 && number <= 12)
            {
                string alternative = Path.Combine(Folder, fileName + ".png");
                if (File.Exists(alternative))
                {
                    return alternative;
                }
                alternative = Path.Combine(Folder, fileName + ".jpg");
                if (File.Exists(alternative))
                {
                    return alternative;
                }
            }
            return Path.Combine(Folder, "picture.png");
        }

        public static string Save(string source)
        {
            Directory.CreateDirectory(Folder);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(source, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();
            double scale = Math.Min(1, Math.Min(300.0 / bitmap.PixelWidth, 200.0 / bitmap.PixelHeight));
            BitmapSource output = scale < 1
                ? (BitmapSource)new TransformedBitmap(bitmap, new ScaleTransform(scale, scale))
                : bitmap;
            string name = Guid.NewGuid().ToString("N") + ".jpg";
            var encoder = new JpegBitmapEncoder
            {
                QualityLevel = 90
            };
            encoder.Frames.Add(BitmapFrame.Create(output));
            using (var stream = File.Create(Path.Combine(Folder, name)))
            {
                encoder.Save(stream);
            }
            return name;
        }

        public static void DeleteIfUnused(string name)
        {
            if (string.IsNullOrEmpty(name) || name == "picture.png")
            {
                return;
            }
            using (var db = new ShopContext())
            {
                if (System.Linq.Queryable.Any(db.Products, p => p.Picture == name))
                {
                    return;
                }
            }
            string path = Path.Combine(Folder, Path.GetFileName(name));
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}

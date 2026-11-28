using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ThemeDemo
{
    /// <summary>
    /// The internal HackImage has to stay inside the HackButton: a 109x24 theme part inside a
    /// 22x22 menu button used to keep its natural size (WPF never arranges an element smaller
    /// than its DesiredSize), spilling out of the button.  Check every resize and the other two
    /// button classes.
    /// </summary>
    internal static class ButtonSizeProbe
    {
        private const string Switch = "--buttonsizeprobe";

        private static readonly List<string> Log = new List<string> ();

        private static int _failures;

        private static void Say (string format, params object[] args)
        {
            string line = string.Format (format, args);
            Log.Add (line);
            Console.WriteLine (line);
        }

        private static void Check (bool ok, string label, string detail)
        {
            if (!ok)
                _failures++;
            Say ("  [{0}] {1}{2}", ok ? "ok" : "FAIL", label,
                string.IsNullOrEmpty (detail) ? string.Empty : "  --  " + detail);
        }

        public static bool IsRequested (string[] args)
        {
            if (args == null)
                return false;

            foreach (string arg in args)
            {
                if (string.Equals (arg, Switch, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static BitmapSource Art (int width, int height)
        {
            var visual = new DrawingVisual ();
            using (DrawingContext dc = visual.RenderOpen ())
                dc.DrawRectangle (Brushes.SteelBlue, null, new Rect (0, 0, width, height));
            var bitmap = new RenderTargetBitmap (width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render (visual);
            bitmap.Freeze ();
            return bitmap;
        }

        private static HackImage ArtOf (Control button)
        {
            object chrome = button.GetType ().GetField ("_chrome", BindingFlags.NonPublic | BindingFlags.Instance)
                .GetValue (button);
            return (HackImage)chrome.GetType ().GetProperty ("Art", BindingFlags.NonPublic | BindingFlags.Instance)
                .GetValue (chrome, null);
        }

        private static int VisiblePixels (HackImage art)
        {
            int w = (int)Math.Ceiling (art.RenderSize.Width), h = (int)Math.Ceiling (art.RenderSize.Height);
            if (w <= 0 || h <= 0)
                return 0;
            var bitmap = new RenderTargetBitmap (w, h, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render (art);
            var pixels = new byte[w * h * 4];
            bitmap.CopyPixels (pixels, w * 4, 0);
            int visible = 0;
            for (int i = 3; i < pixels.Length; i += 4)
            {
                if (pixels [i] != 0)
                    visible++;
            }
            return visible;
        }

        private static string Describe (Size size)
        {
            return size.Width.ToString ("0.##") + "x" + size.Height.ToString ("0.##");
        }

        private static void CheckFits (string label, Control button)
        {
            HackImage art = ArtOf (button);
            bool fits = art.RenderSize.Width <= button.RenderSize.Width + 0.001
                && art.RenderSize.Height <= button.RenderSize.Height + 0.001;
            Check (fits, label, "button " + Describe (button.RenderSize) + ", art " + Describe (art.RenderSize));
        }

        public static int Run (bool transition)
        {
            _failures = 0;
            Log.Clear ();
            Say ("HackButton internal art stays inside  (theme: {0})", transition ? "transition" : "plain");

            ImageSource big = Art (109, 24);
            var button = new HackButton { Width = 22, Height = 22, NormalSource = big, HackThickness = new Thickness (3) };
            var repeat = new HackRepeatButton { Width = 22, Height = 22, NormalSource = big, HackThickness = new Thickness (3) };
            var toggle = new HackToggleButton { Width = 22, Height = 22, NormalSource = big, HackThickness = new Thickness (3) };
            var panel = new StackPanel ();
            panel.Children.Add (button);
            panel.Children.Add (repeat);
            panel.Children.Add (toggle);
            var window = new Window { Width = 200, Height = 160, Content = panel };
            window.Show ();
            window.UpdateLayout ();

            CheckFits ("22x22 HackButton with a 109x24 part", button);
            CheckFits ("22x22 HackRepeatButton with a 109x24 part", repeat);
            CheckFits ("22x22 HackToggleButton with a 109x24 part", toggle);

            button.Padding = new Thickness (8);
            window.UpdateLayout ();
            CheckFits ("padding 8 keeps the art inside", button);
            button.Padding = new Thickness (0);

            button.Width = 60;
            button.Height = 40;
            window.UpdateLayout ();
            CheckFits ("growing to 60x40 keeps the art inside", button);
            Check (Math.Abs (ArtOf (button).RenderSize.Width - 60) < 0.001, "art fills the grown button",
                Describe (ArtOf (button).RenderSize));

            button.Width = 10;
            button.Height = 10;
            window.UpdateLayout ();
            CheckFits ("shrinking to 10x10 keeps the art inside", button);
            Check (Math.Abs (ArtOf (button).RenderSize.Width - 10) < 0.001, "art follows the shrunk button",
                Describe (ArtOf (button).RenderSize));

            button.Width = double.NaN;
            button.Height = double.NaN;
            window.UpdateLayout ();
            CheckFits ("auto size (natural 109x24) keeps the art inside", button);

            // IsSourceShrink is forwarded to the internal HackImage and defaults to true:
            // a source smaller than the slice sums stretches as a whole image instead of vanishing.
            var tiny = new HackButton { Width = 40, Height = 40, NormalSource = Art (10, 10), HackThickness = new Thickness (8) };
            panel.Children.Add (tiny);
            window.UpdateLayout ();
            HackImage tinyArt = ArtOf (tiny);
            Check (tiny.IsSourceShrink && tinyArt.IsSourceShrink, "IsSourceShrink defaults to true and is forwarded",
                "button=" + tiny.IsSourceShrink + ", art=" + tinyArt.IsSourceShrink);
            Check (VisiblePixels (tinyArt) > 0, "small source still paints (whole-image fallback)", VisiblePixels (tinyArt).ToString ());

            tiny.IsSourceShrink = false;
            window.UpdateLayout ();
            Check (!tinyArt.IsSourceShrink, "turning the flag off reaches the internal art", "art=" + tinyArt.IsSourceShrink);
            Check (VisiblePixels (tinyArt) == 0, "flag off clears the small source", VisiblePixels (tinyArt).ToString ());

            Say (_failures == 0 ? "all button-size checks passed" : _failures + " check(s) failed");
            try
            {
                File.WriteAllLines ("buttonsizeprobe.log", Log.ToArray ());
            }
            catch (Exception ex)
            {
                Say ("log write failed: {0}", ex.Message);
            }
            window.Close ();
            return _failures == 0 ? 0 : 1;
        }
    }
}

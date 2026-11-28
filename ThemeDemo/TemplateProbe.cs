using System;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ThemeDemo
{
    /// <summary>
    /// A custom ControlTemplate only needs a HackImage bound to CurrentSource plus a
    /// ContentPresenter; the chrome visuals step aside once a Template is applied.
    /// </summary>
    internal static class TemplateProbe
    {
        private const string Switch = "--templateprobe";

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

        private static BitmapSource Art (Color color)
        {
            var visual = new DrawingVisual ();
            using (DrawingContext dc = visual.RenderOpen ())
                dc.DrawRectangle (new SolidColorBrush (color), null, new Rect (0, 0, 24, 24));
            var bitmap = new RenderTargetBitmap (24, 24, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render (visual);
            bitmap.Freeze ();
            return bitmap;
        }

        private static void SetPressed (ButtonBase button, bool value)
        {
            var key = (DependencyPropertyKey)typeof (ButtonBase)
                .GetField ("IsPressedPropertyKey", BindingFlags.NonPublic | BindingFlags.Static).GetValue (null);
            button.SetValue (key, value);
        }

        private static ControlTemplate BuildTemplate ()
        {
            var image = new FrameworkElementFactory (typeof (HackImage));
            image.Name = "PART_Art";
            image.SetBinding (HackImage.SourceProperty, new Binding ("CurrentSource")
            {
                RelativeSource = new RelativeSource (RelativeSourceMode.TemplatedParent)
            });
            var presenter = new FrameworkElementFactory (typeof (ContentPresenter));
            presenter.Name = "PART_Content";
            presenter.SetValue (FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            presenter.SetValue (FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            var grid = new FrameworkElementFactory (typeof (Grid));
            grid.AppendChild (image);
            grid.AppendChild (presenter);
            return new ControlTemplate (typeof (HackButton)) { VisualTree = grid };
        }

        public static int Run (bool transition)
        {
            _failures = 0;
            Log.Clear ();
            Say ("HackButton ControlTemplate  (theme: {0})", transition ? "transition" : "plain");

            ImageSource normal = Art (Colors.SteelBlue), hover = Art (Colors.Orange), active = Art (Colors.SeaGreen);
            var button = new HackButton
            {
                Width = 80,
                Height = 40,
                NormalSource = normal,
                HoverSource = hover,
                ActiveSource = active,
                Content = "label",
                Template = BuildTemplate ()
            };
            var window = new Window { Width = 200, Height = 120, Content = button };
            window.Show ();
            window.UpdateLayout ();

            int children = VisualTreeHelper.GetChildrenCount (button);
            Check (children == 1, "chrome visuals step aside when a Template is set", "children=" + children);
            Check (ReferenceEquals (button.CurrentSource, normal), "CurrentSource starts on the normal image", string.Empty);

            var art = (HackImage)button.Template.FindName ("PART_Art", button);
            var content = (ContentPresenter)button.Template.FindName ("PART_Content", button);
            Check (art != null && ReferenceEquals (art.Source, normal), "template HackImage binds to CurrentSource",
                art == null ? "missing" : (art.Source == null ? "null" : "set"));
            Check (content != null && ReferenceEquals (content.Content, "label"), "ContentPresenter shows the content",
                content == null ? "missing" : "content=" + content.Content);

            SetPressed (button, true);
            window.UpdateLayout ();
            Check (ReferenceEquals (button.CurrentSource, active), "pressed state updates CurrentSource", string.Empty);
            Check (art != null && ReferenceEquals (art.Source, active), "template image follows the pressed state", string.Empty);

            SetPressed (button, false);
            window.UpdateLayout ();
            Check (ReferenceEquals (button.CurrentSource, normal) && art != null && ReferenceEquals (art.Source, normal),
                "released state returns to the normal image", string.Empty);

            Say (_failures == 0 ? "all template checks passed" : _failures + " check(s) failed");
            try
            {
                File.WriteAllLines ("templateprobe.log", Log.ToArray ());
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

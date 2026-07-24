using System;
using System.Collections;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Xaml;
using System.Activities.Presentation;
using OpenRPA.Interfaces;

namespace OpenRPA.Themes
{
    /// <summary>
    /// Applies slate+cyan palette to WF designer canvas and property inspector.
    /// </summary>
    internal static class WorkflowDesignerTheme
    {
        private static bool _applied;

        public static void Apply()
        {
            if (_applied) return;
            try
            {
                var overlay = (ResourceDictionary)Application.LoadComponent(
                    new Uri("/OpenRPA;component/Themes/WorkflowDesignerChrome.xaml", UriKind.Relative));

                // WF reads colors from a private DefaultColors dictionary (StaticResource);
                // overlay keys so existing defaults remain for anything we do not set.
                var field = typeof(WorkflowDesignerColors).GetField("defaultColors",
                    BindingFlags.NonPublic | BindingFlags.Static);
                if (field?.GetValue(null) is ResourceDictionary defaults)
                {
                    foreach (var key in overlay.Keys)
                    {
                        defaults[key] = overlay[key];
                    }
                }

                if (Application.Current != null &&
                    !Application.Current.Resources.MergedDictionaries.Contains(overlay))
                {
                    Application.Current.Resources.MergedDictionaries.Add(overlay);
                }

                _applied = true;
            }
            catch (Exception ex)
            {
                Log.Debug("WorkflowDesignerTheme.Apply: " + ex.Message);
            }
        }

        public static void ApplyPropertyInspector(WorkflowDesigner designer)
        {
            if (designer == null) return;
            try
            {
                Apply();
                var hash = new Hashtable
                {
                    { WorkflowDesignerColors.PropertyInspectorBackgroundBrushKey, Brush("SurfaceRaisedColor", Colors.White) },
                    { WorkflowDesignerColors.PropertyInspectorPaneBrushKey, Brush("SurfaceColor", Color.FromRgb(0xED, 0xF3, 0xFA)) },
                    { WorkflowDesignerColors.PropertyInspectorBorderBrushKey, Brush("BorderColor", Color.FromRgb(0x9E, 0xB6, 0xD0)) },
                    { WorkflowDesignerColors.PropertyInspectorTextBrushKey, Brush("PrimaryTextColor", Color.FromRgb(0x0A, 0x16, 0x28)) },
                    { WorkflowDesignerColors.PropertyInspectorCategoryCaptionTextBrushKey, Brush("MutedFgColor", Color.FromRgb(0x3D, 0x55, 0x70)) },
                    { WorkflowDesignerColors.PropertyInspectorSelectedBackgroundBrushKey, Brush("HoverSurfaceColor", Color.FromRgb(0xD5, 0xEA, 0xF6)) },
                    { WorkflowDesignerColors.PropertyInspectorSelectedForegroundBrushKey, Brush("PrimaryTextColor", Color.FromRgb(0x0A, 0x16, 0x28)) },
                    { WorkflowDesignerColors.PropertyInspectorToolBarBackgroundBrushKey, Brush("SurfaceColor", Color.FromRgb(0xED, 0xF3, 0xFA)) },
                    { WorkflowDesignerColors.PropertyInspectorPopupBrushKey, Brush("SurfaceRaisedColor", Colors.White) },
                };
                designer.PropertyInspectorFontAndColorData = XamlServices.Save(hash);
            }
            catch (Exception ex)
            {
                Log.Debug("WorkflowDesignerTheme.ApplyPropertyInspector: " + ex.Message);
            }
        }

        private static SolidColorBrush Brush(string colorKey, Color fallback)
        {
            Color color = fallback;
            try
            {
                if (Application.Current?.TryFindResource(colorKey) is Color c)
                    color = c;
            }
            catch { }
            var brush = new SolidColorBrush(color);
            if (brush.CanFreeze) brush.Freeze();
            return brush;
        }
    }
}

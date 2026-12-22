using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;

namespace PGK.Desktop.Wpf;

// The stock Windows TabItem selected template paints a light background even
// in the dark reader theme. Use the existing semantic theme resources.
internal static class EditionTabStyle15
{
 internal static Style Create()
 {
  var style=new Style(typeof(TabItem));
  style.Setters.Add(new Setter(Control.BackgroundProperty,new DynamicResourceExtension("Paper")));
  style.Setters.Add(new Setter(Control.ForegroundProperty,new DynamicResourceExtension("Ink")));
  style.Setters.Add(new Setter(Control.BorderBrushProperty,new DynamicResourceExtension("Stroke")));
  style.Setters.Add(new Setter(Control.BorderThicknessProperty,new Thickness(1)));
  style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(10,6,10,6)));
  style.Setters.Add(new Setter(FrameworkElement.MarginProperty,new Thickness(0,0,3,2)));
  style.Setters.Add(new Setter(Control.MinHeightProperty,34.0));
  var border=new FrameworkElementFactory(typeof(Border));
  border.SetValue(Border.CornerRadiusProperty,new CornerRadius(5));
  var parent=new RelativeSource(RelativeSourceMode.TemplatedParent);
  void Bind(FrameworkElementFactory element,DependencyProperty property,string source)=>element.SetBinding(property,new Binding(source){RelativeSource=parent});
  Bind(border,Border.BackgroundProperty,"Background");
  Bind(border,Border.BorderBrushProperty,"BorderBrush");
  Bind(border,Border.BorderThicknessProperty,"BorderThickness");
  Bind(border,Border.PaddingProperty,"Padding");
  var header=new FrameworkElementFactory(typeof(ContentPresenter));
  header.SetValue(ContentPresenter.ContentSourceProperty,"Header");
  header.SetValue(ContentPresenter.RecognizesAccessKeyProperty,true);
  header.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
  header.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
  Bind(header,TextElement.ForegroundProperty,"Foreground");
  border.AppendChild(header);
  style.Setters.Add(new Setter(Control.TemplateProperty,new ControlTemplate(typeof(TabItem)){VisualTree=border}));
  var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};
  hover.Setters.Add(new Setter(Control.BorderBrushProperty,new DynamicResourceExtension("Accent")));style.Triggers.Add(hover);
  var selected=new Trigger{Property=TabItem.IsSelectedProperty,Value=true};
  selected.Setters.Add(new Setter(Control.BackgroundProperty,new DynamicResourceExtension("Accent")));
  selected.Setters.Add(new Setter(Control.ForegroundProperty,new DynamicResourceExtension("AccentInk")));
  selected.Setters.Add(new Setter(Control.BorderBrushProperty,new DynamicResourceExtension("Accent")));
  selected.Setters.Add(new Setter(Control.FontWeightProperty,FontWeights.SemiBold));style.Triggers.Add(selected);
  var focused=new Trigger{Property=UIElement.IsKeyboardFocusedProperty,Value=true};
  focused.Setters.Add(new Setter(Control.BorderBrushProperty,new DynamicResourceExtension("Ink")));
  focused.Setters.Add(new Setter(Control.BorderThicknessProperty,new Thickness(2)));style.Triggers.Add(focused);
  return style;
 }
 internal static void Verify(TabControl tabs)
 {
  if(tabs.SelectedItem is not TabItem item)throw new InvalidOperationException("Edition active tab missing");
  if(item.Background is not SolidColorBrush background||item.Foreground is not SolidColorBrush foreground||
     item.FindResource("Accent") is not SolidColorBrush accent||item.FindResource("AccentInk") is not SolidColorBrush ink||
     background.Color!=accent.Color||foreground.Color!=ink.Color)
   throw new InvalidOperationException("Edition active tab semantic contrast");
 }
}

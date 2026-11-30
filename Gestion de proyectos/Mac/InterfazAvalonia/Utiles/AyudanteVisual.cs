using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace InterfazAvalonia.Utiles
{
    /// <summary>Cartel de mensajes (equivalente a MessageBox de WinForms).</summary>
    public static class AyudanteVisual
    {
        public static async Task<bool> CartelConfirmacion(Window dueno, string mensaje, string titulo)
        {
            return await new CartelDialogo(titulo, mensaje, true).ShowDialog<bool>(dueno);
        }

        public static async Task CartelExclamacion(Window dueno, string mensaje, string titulo)
        {
            await new CartelDialogo(titulo, mensaje, false).ShowDialog<bool>(dueno);
        }

        public static async Task CartelInformacion(Window dueno, string mensaje, string titulo)
        {
            await new CartelDialogo(titulo, mensaje, false).ShowDialog<bool>(dueno);
        }
    }

    internal class CartelDialogo : Window
    {
        public CartelDialogo(string titulo, string mensaje, bool pideConfirmacion)
        {
            Title = titulo;
            SizeToContent = SizeToContent.WidthAndHeight;
            MinWidth = 320;
            MaxWidth = 520;
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            var botones = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Spacing = 8
            };
            if (pideConfirmacion)
            {
                var si = new Button { Content = "Sí", MinWidth = 70 };
                si.Click += (s, e) => Close(true);
                var no = new Button { Content = "No", MinWidth = 70 };
                no.Click += (s, e) => Close(false);
                botones.Children.Add(si);
                botones.Children.Add(no);
            }
            else
            {
                var ok = new Button { Content = "Aceptar", MinWidth = 70 };
                ok.Click += (s, e) => Close(true);
                botones.Children.Add(ok);
            }

            Content = new StackPanel
            {
                Margin = new Thickness(20),
                Spacing = 18,
                Children =
                {
                    new TextBlock { Text = mensaje, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                    botones
                }
            };
        }
    }
}

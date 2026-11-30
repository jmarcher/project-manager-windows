using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace InterfazAvalonia.Utiles
{
    /// <summary>Helpers para armar las ventanas en código (reemplazan a los Designer.cs de WinForms).</summary>
    public static class Ui
    {
        public const int ICONO_TAREA_COMPUESTA = 0;
        public const int ICONO_TAREA_SIMPLE = 1;

        private static Bitmap iconoCompuesta;
        private static Bitmap iconoSimple;

        public static Bitmap Icono(int indice)
        {
            if (indice == ICONO_TAREA_COMPUESTA)
                return iconoCompuesta ??= Cargar("TareaCompuesta.png");
            return iconoSimple ??= Cargar("TareaSimple.png");
        }

        private static Bitmap Cargar(string nombre)
        {
            return new Bitmap(AssetLoader.Open(new Uri("avares://InterfazAvalonia/Assets/" + nombre)));
        }

        /// <summary>Contenido de un item con icono + texto.</summary>
        public static Control ConIcono(int indiceIcono, string texto)
        {
            return new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6,
                Children =
                {
                    new Image { Source = Icono(indiceIcono), Width = 16, Height = 16 },
                    new TextBlock { Text = texto, VerticalAlignment = VerticalAlignment.Center }
                }
            };
        }

        public static TextBlock Etiqueta(string texto)
        {
            return new TextBlock { Text = texto, VerticalAlignment = VerticalAlignment.Center };
        }

        public static TextBlock Titulo(string texto)
        {
            return new TextBlock { Text = texto, FontWeight = FontWeight.Bold, FontSize = 15 };
        }

        public static TextBox Texto(bool multilinea = false, bool soloLectura = false)
        {
            var caja = new TextBox { IsReadOnly = soloLectura, MinWidth = 220 };
            if (multilinea)
            {
                caja.AcceptsReturn = true;
                caja.TextWrapping = TextWrapping.Wrap;
                caja.Height = 80;
            }
            return caja;
        }

        public static Button Boton(string texto, Action alHacerClick, double ancho = 0)
        {
            var boton = new Button { Content = texto };
            if (ancho > 0) boton.MinWidth = ancho;
            boton.Click += (s, e) => alHacerClick();
            return boton;
        }

        public static Button BotonAsync(string texto, Func<System.Threading.Tasks.Task> alHacerClick, double ancho = 0)
        {
            var boton = new Button { Content = texto };
            if (ancho > 0) boton.MinWidth = ancho;
            boton.Click += async (s, e) => await alHacerClick();
            return boton;
        }

        public static CalendarDatePicker Fecha(DateTime? valor = null)
        {
            return new CalendarDatePicker { SelectedDate = valor ?? DateTime.Today, MinWidth = 160 };
        }

        /// <summary>Fija la fecha mínima seleccionable (equivale a MinDate de WinForms).</summary>
        public static void FijarFechaMinima(CalendarDatePicker picker, DateTime minima)
        {
            try
            {
                picker.DisplayDateStart = minima.Date;
                if (picker.SelectedDate.HasValue && picker.SelectedDate.Value.Date < minima.Date)
                    picker.SelectedDate = minima.Date;
            }
            catch (ArgumentOutOfRangeException)
            {
            }
        }

        public static void FijarFecha(CalendarDatePicker picker, DateTime valor)
        {
            try
            {
                picker.SelectedDate = valor;
            }
            catch (ArgumentOutOfRangeException)
            {
            }
        }

        public static DateTime FechaDe(CalendarDatePicker picker)
        {
            return picker.SelectedDate ?? DateTime.Today;
        }

        /// <summary>Solo permite escribir dígitos (equivale al KeyPress de WinForms).</summary>
        public static TextBox SoloNumeros(this TextBox caja)
        {
            caja.AddHandler(InputElement.TextInputEvent, (object s, TextInputEventArgs e) =>
            {
                if (!string.IsNullOrEmpty(e.Text) && !e.Text.All(char.IsDigit))
                    e.Handled = true;
            }, RoutingStrategies.Tunnel);
            return caja;
        }

        public static bool TryEntero(TextBox caja, out int valor)
        {
            return int.TryParse(caja.Text, out valor);
        }

        /// <summary>Grilla de dos columnas: etiqueta + control.</summary>
        public static Grid Formulario(params (string etiqueta, Control control)[] filas)
        {
            var grilla = new Grid { ColumnSpacing = 10, RowSpacing = 8 };
            grilla.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            grilla.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            for (int i = 0; i < filas.Length; i++)
            {
                grilla.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                var et = Etiqueta(filas[i].etiqueta);
                et.VerticalAlignment = VerticalAlignment.Top;
                et.Margin = new Thickness(0, 6, 0, 0);
                Grid.SetRow(et, i);
                Grid.SetColumn(et, 0);
                grilla.Children.Add(et);
                filas[i].control.HorizontalAlignment = HorizontalAlignment.Left;
                Grid.SetRow(filas[i].control, i);
                Grid.SetColumn(filas[i].control, 1);
                grilla.Children.Add(filas[i].control);
            }
            return grilla;
        }

        public static StackPanel Horizontal(double espacio = 8, params Control[] hijos)
        {
            var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = espacio };
            foreach (var h in hijos) panel.Children.Add(h);
            return panel;
        }

        public static StackPanel Vertical(double espacio = 8, params Control[] hijos)
        {
            var panel = new StackPanel { Orientation = Orientation.Vertical, Spacing = espacio };
            foreach (var h in hijos) panel.Children.Add(h);
            return panel;
        }

        /// <summary>Color del indicador de avance (misma lógica que la versión WinForms).</summary>
        public static IBrush ColorAvance(int avance)
        {
            if (avance < 10) return Brushes.Red;
            if (avance > 50) return Brushes.Orange;
            if (avance > 80) return Brushes.Green;
            return Brushes.Black;
        }

        public static int CalcularAvance(DateTime fechaInicio, int duracionEstimada)
        {
            return ((DateTime.Now.Subtract(fechaInicio).Days * 100) / duracionEstimada) % 101;
        }

        public static void MostrarAvance(TextBlock etiqueta, DateTime fechaInicio, int duracionEstimada)
        {
            if (duracionEstimada != 0)
            {
                int avance = CalcularAvance(fechaInicio, duracionEstimada);
                etiqueta.Text = "Avance: " + avance + "%";
                etiqueta.Foreground = ColorAvance(avance);
            }
            else
            {
                etiqueta.Text = string.Empty;
            }
        }
    }
}

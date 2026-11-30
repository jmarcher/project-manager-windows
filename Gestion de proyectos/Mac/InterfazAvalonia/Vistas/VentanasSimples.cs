using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Dominio;
using DominioInterfaz;
using InterfazAvalonia.Utiles;
using PersistenciaInterfaz;

namespace InterfazAvalonia.Vistas
{
    /// <summary>Leyenda de colores de la ventana principal.</summary>
    public class VentanaLeyendaDeColores : Window
    {
        public VentanaLeyendaDeColores()
        {
            Title = "Leyenda de colores";
            SizeToContent = SizeToContent.WidthAndHeight;
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Content = new StackPanel
            {
                Margin = new Thickness(20),
                Spacing = 10,
                Children =
                {
                    Fila(Brushes.Red, "Proyectos finalizados"),
                    Fila(Brushes.Green, "Proyectos en curso"),
                    Fila(Brushes.Orange, "Proyectos atrasados"),
                    Ui.Boton("Cerrar", Close, 80)
                }
            };
        }

        private static Control Fila(IBrush color, string texto)
        {
            return Ui.Horizontal(10,
                new Border { Width = 18, Height = 18, Background = color, CornerRadius = new CornerRadius(3) },
                Ui.Etiqueta(texto));
        }
    }

    /// <summary>Muestra el historial (de proyecto o de tarea) en solo lectura.</summary>
    public class VentanaVerHistorial : Window
    {
        public VentanaVerHistorial(string titulo, string historial)
        {
            Title = titulo;
            Width = 480;
            Height = 360;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var texto = new TextBox
            {
                Text = historial,
                IsReadOnly = true,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(12)
            };
            Content = texto;
        }
    }

    /// <summary>Alta de una persona en una tarea.</summary>
    public class VentanaAgregarNuevaPersona : Window
    {
        private readonly IContextoGestorProyectos contexto;
        private readonly ITarea tarea;
        private readonly TextBox textBoxNombre = Ui.Texto();
        private readonly TextBox textBoxRol = Ui.Texto();

        public VentanaAgregarNuevaPersona(ITarea tarea, IContextoGestorProyectos contexto)
        {
            this.contexto = contexto;
            this.tarea = tarea;
            Title = "Agregar persona";
            SizeToContent = SizeToContent.WidthAndHeight;
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Content = new StackPanel
            {
                Margin = new Thickness(20),
                Spacing = 14,
                Children =
                {
                    Ui.Formulario(("Nombre:", textBoxNombre), ("Rol:", textBoxRol)),
                    new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Spacing = 8,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        Children =
                        {
                            Ui.BotonAsync("Guardar", Guardar, 80),
                            Ui.Boton("Cancelar", Close, 80)
                        }
                    }
                }
            };
        }

        private async System.Threading.Tasks.Task Guardar()
        {
            if (string.IsNullOrWhiteSpace(textBoxNombre.Text))
            {
                await AyudanteVisual.CartelExclamacion(this, "El nombre de una persona no puede ser vacío.", "Nombre vacío");
            }
            else if (string.IsNullOrWhiteSpace(textBoxRol.Text))
            {
                await AyudanteVisual.CartelExclamacion(this, "El rol de una persona no puede ser vacío.", "Rol vacío");
            }
            else
            {
                Persona personaAAgregar = new Persona()
                {
                    Nombre = textBoxNombre.Text,
                    Rol = textBoxRol.Text
                };
                tarea.AgregarPersona(personaAAgregar);
                tarea.AgregarModificacion("Se agregó persona " + textBoxNombre.Text);
                contexto.ModificarTarea(tarea);
                Close();
            }
        }
    }

    /// <summary>Selección de una tarea antecesora dentro de la etapa.</summary>
    public class VentanaAsignarAntecesora : Window
    {
        private readonly IEtapa etapa;
        private readonly ITarea tarea;
        private readonly IContextoGestorProyectos contexto;
        private readonly ComboBox comboBoxTareas = new ComboBox { MinWidth = 260 };

        public VentanaAsignarAntecesora(IEtapa etapa, ITarea tarea, IContextoGestorProyectos contexto)
        {
            this.etapa = etapa;
            this.tarea = tarea;
            this.contexto = contexto;
            Title = "Asignar antecesora";
            SizeToContent = SizeToContent.WidthAndHeight;
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            foreach (Tarea tareaActual in etapa.Tareas)
            {
                if (tareaActual.FechaFinalizacion < tarea.FechaInicio && !tarea.Antecesoras.Contains(tareaActual))
                {
                    comboBoxTareas.Items.Add(tareaActual);
                }
            }

            Content = new StackPanel
            {
                Margin = new Thickness(20),
                Spacing = 14,
                Children =
                {
                    Ui.Etiqueta("Seleccione la tarea antecesora:"),
                    comboBoxTareas,
                    new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Spacing = 8,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        Children =
                        {
                            Ui.BotonAsync("Guardar", Guardar, 80),
                            Ui.Boton("Cancelar", Close, 80)
                        }
                    }
                }
            };
            Opened += async (s, e) => await CerrarSiListaVacia();
        }

        private async System.Threading.Tasks.Task CerrarSiListaVacia()
        {
            if (comboBoxTareas.Items.Count == 0)
            {
                await AyudanteVisual.CartelExclamacion(this,
                    "No es fue posible encontrar tareas que cumplan el criterio de poder ser antecesoras de esta tarea.",
                    "No hay tareas.");
                Close();
            }
        }

        private async System.Threading.Tasks.Task Guardar()
        {
            if (comboBoxTareas.SelectedItem != null)
            {
                tarea.AgregarAntecesora((Tarea)comboBoxTareas.SelectedItem);
                contexto.ModificarTarea(tarea);
                Close();
            }
            else
            {
                await AyudanteVisual.CartelExclamacion(this, "No se seleccionó ninguna tarea.", "Problema selección");
            }
        }
    }
}

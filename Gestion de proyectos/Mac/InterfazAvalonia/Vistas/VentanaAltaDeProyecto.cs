using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Dominio;
using InterfazAvalonia.Utiles;
using PersistenciaInterfaz;

namespace InterfazAvalonia.Vistas
{
    /// <summary>Asistente de 3 pasos: proyecto -> etapa -> tarea.</summary>
    public class VentanaAltaDeProyecto : Window
    {
        private readonly IContextoGestorProyectos contexto;
        private int paso = 0;

        // Paso 1: proyecto
        private readonly TextBox textBoxNombreDelNuevoProyecto = Ui.Texto();
        private readonly TextBox richTextBoxObjetivoDelNuevoProyecto = Ui.Texto(multilinea: true);
        private readonly CalendarDatePicker monthCalendarFechaInicioProyecto = Ui.Fecha();
        private readonly TextBox textBoxDuracionEstimadaProyecto = Ui.Texto().SoloNumeros();

        // Paso 2: etapa
        private readonly TextBox textBoxNombreEtapaNuevoProyecto = Ui.Texto();
        private readonly CalendarDatePicker monthCalendarFechaInicioEtapa = Ui.Fecha();
        private readonly TextBox textBoxDurcionEstimadaEtapa = Ui.Texto().SoloNumeros();

        // Paso 3: tarea
        private readonly TextBox textBoxNombreTareaNuevoProyecto = Ui.Texto();
        private readonly TextBox textBoxObjetivoTareaNuevoProyecto = Ui.Texto();
        private readonly TextBox richTextBoxDescripcionTareaNuevoProyecto = Ui.Texto(multilinea: true);
        private readonly CalendarDatePicker monthCalendarFechaInicioTareaNuevoProyecto = Ui.Fecha();
        private readonly CalendarDatePicker monthCalendarFechaFinTareaNuevoProyecto = Ui.Fecha();
        private readonly TextBox textBoxDuracionPendienteNuevoProyecto = Ui.Texto().SoloNumeros();
        private readonly TextBox textBoxDuracionEstimadaTarea = Ui.Texto().SoloNumeros();
        private readonly ComboBox comboBoxPrioridadNuevoProyecto = new ComboBox { MinWidth = 160 };

        private readonly Control[] paneles = new Control[3];
        private readonly Button botonAtras = new Button { Content = "Atras", MinWidth = 90 };
        private readonly Button botonSiguiente = new Button { Content = "Siguiente", MinWidth = 90 };
        private readonly Button botonGuardar = new Button { Content = "Guardar", MinWidth = 90 };

        public VentanaAltaDeProyecto(IContextoGestorProyectos contexto)
        {
            this.contexto = contexto;
            Title = "Ventana de alta de proyecto";
            Width = 560;
            Height = 560;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            comboBoxPrioridadNuevoProyecto.Items.Add("Alta");
            comboBoxPrioridadNuevoProyecto.Items.Add("Media");
            comboBoxPrioridadNuevoProyecto.Items.Add("Baja");
            comboBoxPrioridadNuevoProyecto.SelectedIndex = 0;

            paneles[0] = Ui.Vertical(12,
                Ui.Titulo("Creación de un nuevo proyecto"),
                Ui.Formulario(
                    ("Ingrese un nombre para el proyecto", textBoxNombreDelNuevoProyecto),
                    ("Ingrese un objetivo para el proyecto", richTextBoxObjetivoDelNuevoProyecto),
                    ("Ingrese una fecha de inicio", monthCalendarFechaInicioProyecto),
                    ("Ingrese una duracion estimada", textBoxDuracionEstimadaProyecto)));
            paneles[1] = Ui.Vertical(12,
                Ui.Titulo("Creación de una nueva Etapa"),
                Ui.Formulario(
                    ("Ingrese un nombre para la etapa", textBoxNombreEtapaNuevoProyecto),
                    ("Ingrese una fecha de inicio", monthCalendarFechaInicioEtapa),
                    ("Ingrese la duración estimada", textBoxDurcionEstimadaEtapa)));
            paneles[2] = Ui.Vertical(12,
                Ui.Titulo("Creación de una tarea"),
                Ui.Formulario(
                    ("Ingrese un nombre", textBoxNombreTareaNuevoProyecto),
                    ("Ingrese un objetivo", textBoxObjetivoTareaNuevoProyecto),
                    ("Ingrese una descripción", richTextBoxDescripcionTareaNuevoProyecto),
                    ("Ingrese una fecha de Inicio", monthCalendarFechaInicioTareaNuevoProyecto),
                    ("Ingrese una fecha de finalizacion", monthCalendarFechaFinTareaNuevoProyecto),
                    ("Ingrese la duración pendiente", textBoxDuracionPendienteNuevoProyecto),
                    ("Ingrese duracion estimada", textBoxDuracionEstimadaTarea),
                    ("Seleccione la prioridad", comboBoxPrioridadNuevoProyecto)));

            botonAtras.Click += (s, e) => Atras();
            botonSiguiente.Click += (s, e) => Siguiente();
            botonGuardar.Click += async (s, e) => await Guardar();

            var botones = Ui.Horizontal(8, botonAtras, botonSiguiente, botonGuardar);
            botones.HorizontalAlignment = HorizontalAlignment.Right;
            botones.Margin = new Thickness(16);

            var contenedor = new ContentControl { Margin = new Thickness(20) };
            var panel = new DockPanel();
            DockPanel.SetDock(botones, Dock.Bottom);
            panel.Children.Add(botones);
            panel.Children.Add(new ScrollViewer { Content = contenedor });
            Content = panel;

            monthCalendarFechaInicioProyecto.SelectedDateChanged += (s, e) => LimitarFechaInicioEtapa();
            monthCalendarFechaInicioEtapa.SelectedDateChanged += (s, e) => LimitarFechaTarea();

            MostrarPaso(contenedor);
            this.contenedor = contenedor;
        }

        private ContentControl contenedor;

        private void MostrarPaso(ContentControl destino = null)
        {
            (destino ?? contenedor).Content = paneles[paso];
            botonSiguiente.IsVisible = paso < 2;
            botonGuardar.IsVisible = paso == 2;
        }

        private void Siguiente()
        {
            if (paso == 0) LimitarFechaInicioEtapa();
            if (paso == 1) LimitarFechaTarea();
            paso++;
            MostrarPaso();
        }

        private void Atras()
        {
            if (paso == 0) Close();
            else
            {
                paso--;
                MostrarPaso();
            }
        }

        private void LimitarFechaInicioEtapa()
        {
            Ui.FijarFechaMinima(monthCalendarFechaInicioEtapa, Ui.FechaDe(monthCalendarFechaInicioProyecto));
        }

        private void LimitarFechaTarea()
        {
            DateTime minima = Ui.FechaDe(monthCalendarFechaInicioEtapa);
            Ui.FijarFechaMinima(monthCalendarFechaInicioTareaNuevoProyecto, minima);
            Ui.FijarFechaMinima(monthCalendarFechaFinTareaNuevoProyecto, minima);
        }

        private async Task Guardar()
        {
            try
            {
                if (!Ui.TryEntero(textBoxDuracionPendienteNuevoProyecto, out int duracionPendiente) ||
                    !Ui.TryEntero(textBoxDuracionEstimadaTarea, out int duracionTarea) ||
                    !Ui.TryEntero(textBoxDurcionEstimadaEtapa, out int duracionEtapa) ||
                    !Ui.TryEntero(textBoxDuracionEstimadaProyecto, out int duracionProyecto))
                {
                    await AyudanteVisual.CartelExclamacion(this,
                        "Complete las duraciones con números enteros (no pueden ser superiores a 2.147.483.647).",
                        "Numero grande");
                    return;
                }

                Tarea tareaNuevoProyecto = new TareaSimple(contexto)
                {
                    Nombre = textBoxNombreTareaNuevoProyecto.Text,
                    Objetivo = textBoxObjetivoTareaNuevoProyecto.Text,
                    Descripcion = richTextBoxDescripcionTareaNuevoProyecto.Text,
                    FechaInicio = Ui.FechaDe(monthCalendarFechaInicioTareaNuevoProyecto),
                    FechaFinalizacion = Ui.FechaDe(monthCalendarFechaFinTareaNuevoProyecto),
                    DuracionPendiente = duracionPendiente,
                    DuracionEstimada = duracionTarea
                };
                tareaNuevoProyecto.DefinirPrioridad(comboBoxPrioridadNuevoProyecto.SelectedItem.ToString());
                Etapa etapaNuevoProyecto = new Etapa()
                {
                    Nombre = textBoxNombreEtapaNuevoProyecto.Text,
                    FechaInicio = Ui.FechaDe(monthCalendarFechaInicioEtapa),
                    DuracionEstimada = duracionEtapa
                };
                Proyecto nuevoProyecto = new Proyecto(contexto)
                {
                    Nombre = textBoxNombreDelNuevoProyecto.Text,
                    Objetivo = richTextBoxObjetivoDelNuevoProyecto.Text,
                    FechaInicio = Ui.FechaDe(monthCalendarFechaInicioProyecto),
                    DuracionEstimada = duracionProyecto
                };

                etapaNuevoProyecto.AgregarTarea(tareaNuevoProyecto);
                nuevoProyecto.AgregarEtapa(etapaNuevoProyecto);
                contexto.AgregarProyecto(nuevoProyecto);
                Close();
            }
            catch (Exception ex)
            {
                await AyudanteVisual.CartelExclamacion(this, "No se pudo crear el proyecto:\n" + ex.Message, "Error");
            }
        }
    }
}

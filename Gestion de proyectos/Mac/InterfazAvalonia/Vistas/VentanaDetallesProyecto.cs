using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;
using Dominio;
using DominioInterfaz;
using InterfazAvalonia.Utiles;
using PersistenciaInterfaz;

namespace InterfazAvalonia.Vistas
{
    public class FilaEtapa
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public int DuracionPendiente { get; set; }
        public DateTime Inicio { get; set; }
        public string InicioTexto => Inicio.ToString();
        public DateTime Fin { get; set; }
        public string FinTexto => Fin.ToString();
    }

    public class VentanaDetallesProyecto : Window
    {
        private IProyecto proyecto;
        private readonly int proyectoID;
        private readonly IContextoGestorProyectos Contexto;

        private readonly TextBox textBoxNombre = Ui.Texto();
        private readonly TextBox textBoxObjetivo = Ui.Texto(multilinea: true);
        private readonly CalendarDatePicker dateTimePickerFechaInicio = Ui.Fecha();
        private readonly TextBox textBoxFFin = Ui.Texto(soloLectura: true);
        private readonly TextBlock labelIdentificacion = Ui.Etiqueta("");
        private readonly TextBlock labelDuracionPendiente = Ui.Etiqueta("");
        private readonly TextBlock labelDuracionEstimada = Ui.Etiqueta("");
        private readonly TextBlock labelAvance = Ui.Etiqueta("");
        private readonly DataGrid etapasListView = new DataGrid();
        private readonly Button buttonGuardar = new Button { Content = "_Guardar", IsEnabled = false, MinWidth = 100 };
        private bool cargando;

        public VentanaDetallesProyecto(int proyectoID, IContextoGestorProyectos contexto)
        {
            Contexto = contexto;
            this.proyectoID = proyectoID;
            Width = 720;
            Height = 620;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            ArmarContenido();
            ActualizarListaEtapas();
            AsignarTitulo();
            InicializarCampos();
            Ui.MostrarAvance(labelAvance, proyecto.FechaInicio, proyecto.DuracionEstimada);

            textBoxNombre.TextChanged += (s, e) => HabilitarBotonGuardarSiHayCambios();
            textBoxObjetivo.TextChanged += (s, e) => HabilitarBotonGuardarSiHayCambios();
            dateTimePickerFechaInicio.SelectedDateChanged += (s, e) => HabilitarBotonGuardarSiHayCambios();
        }

        private void ArmarContenido()
        {
            etapasListView.IsReadOnly = true;
            etapasListView.AutoGenerateColumns = false;
            etapasListView.SelectionMode = DataGridSelectionMode.Single;
            etapasListView.GridLinesVisibility = DataGridGridLinesVisibility.All;
            etapasListView.Height = 200;
            etapasListView.Columns.Add(Columna("Id", "Id", 50));
            etapasListView.Columns.Add(Columna("Nombre", "Nombre", 140));
            etapasListView.Columns.Add(Columna("Duracion pendiente (días)", "DuracionPendiente", 170));
            etapasListView.Columns.Add(Columna("Fecha inicio", "InicioTexto", 150, "Inicio"));
            etapasListView.Columns.Add(Columna("Fecha finalización", "FinTexto", 150, "Fin"));
            etapasListView.DoubleTapped += async (s, e) =>
            {
                if (EtapaSeleccionada() != null) await EditarEtapaVentana(EtapaSeleccionada());
            };

            buttonGuardar.Click += async (s, e) => await Guardar();

            var historial = new Button { Content = "Ver historial duraciones" };
            historial.Click += async (s, e) =>
                await new VentanaVerHistorial("Historial del proyecto", proyecto.Historial).ShowDialog(this);

            var formulario = Ui.Formulario(
                ("Identificación:", labelIdentificacion),
                ("Nombre:", textBoxNombre),
                ("Objetivo:", textBoxObjetivo),
                ("Fecha inicio:", dateTimePickerFechaInicio),
                ("Fecha finalización:", textBoxFFin),
                ("Duracion pendiente:", labelDuracionPendiente),
                ("Duracion estimada:", labelDuracionEstimada));

            var botonesEtapas = Ui.Horizontal(8,
                Ui.BotonAsync("Agregar etapa", AgregarEtapa, 120),
                Ui.BotonAsync("Elminar etapa", EliminarEtapa, 120));

            Content = new ScrollViewer
            {
                Content = new StackPanel
                {
                    Margin = new Thickness(16),
                    Spacing = 12,
                    Children =
                    {
                        formulario,
                        labelAvance,
                        historial,
                        Ui.Etiqueta("Etapas:"),
                        etapasListView,
                        botonesEtapas,
                        buttonGuardar
                    }
                }
            };
        }

        private static DataGridTextColumn Columna(string titulo, string propiedad, double ancho, string ordenarPor = null)
        {
            return new DataGridTextColumn
            {
                Header = titulo,
                Binding = new Binding(propiedad),
                Width = new DataGridLength(ancho),
                SortMemberPath = ordenarPor ?? propiedad
            };
        }

        private void InicializarCampos()
        {
            cargando = true;
            textBoxFFin.Text = proyecto.FechaFinalizacion.Date.ToString();
            Ui.FijarFecha(dateTimePickerFechaInicio, proyecto.FechaInicio.Date);
            textBoxObjetivo.Text = proyecto.Objetivo;
            textBoxNombre.Text = proyecto.Nombre;
            labelIdentificacion.Text = proyecto.ProyectoID.ToString();
            labelDuracionPendiente.Text = proyecto.CalcularDuracionPendiente() + " días";
            labelDuracionEstimada.Text = proyecto.DuracionEstimada + " días";
            cargando = false;
        }

        private void AsignarTitulo()
        {
            Title = "Etapas de: " + proyecto.Nombre;
        }

        private void ActualizarListaEtapas()
        {
            proyecto = Contexto.ObtenerProyecto(proyectoID);
            var filas = proyecto.Etapas.Select(etapa => new FilaEtapa
            {
                Id = etapa.EtapaID,
                Nombre = etapa.Nombre,
                DuracionPendiente = etapa.CalcularDuracionPendiente(),
                Inicio = etapa.FechaInicio,
                Fin = etapa.FechaFinalizacion
            }).ToList();
            var vista = new DataGridCollectionView(filas);
            vista.SortDescriptions.Add(DataGridSortDescription.FromPath("Id", ListSortDirection.Ascending));
            etapasListView.ItemsSource = vista;
        }

        private Etapa EtapaSeleccionada()
        {
            if (etapasListView.SelectedItem is not FilaEtapa fila) return null;
            return proyecto.Etapas.Find(x => x.EtapaID == fila.Id);
        }

        private async Task EliminarEtapa()
        {
            if (EtapaSeleccionada() != null &&
                await AyudanteVisual.CartelConfirmacion(this, "¿Seguro desea eliminar esta etapa?", "Eliminar etapa"))
            {
                proyecto.QuitarEtapa(EtapaSeleccionada());
                ActualizarListaEtapas();
                GuardarCambiosProyecto();
            }
        }

        private void GuardarCambiosProyecto()
        {
            Contexto.ModificarProyecto(proyecto);
        }

        private async Task EditarEtapaVentana(IEtapa etapa)
        {
            var ventanaDetalles = new VentanaDetallesEtapa(etapa.EtapaID, Contexto);
            await ventanaDetalles.ShowDialog(this);
            ActualizarListaEtapas();
        }

        private async Task AgregarEtapa()
        {
            Etapa etapa = new Etapa() { FechaInicio = proyecto.FechaInicio };
            proyecto.AgregarEtapa(etapa);
            GuardarCambiosProyecto();
            await EditarEtapaVentana(etapa);
        }

        private bool AlgunCampoCambio()
        {
            return !Ui.FechaDe(dateTimePickerFechaInicio).Date.Equals(proyecto.FechaInicio.Date)
                || !(textBoxObjetivo.Text ?? "").Equals(proyecto.Objetivo)
                || !(textBoxNombre.Text ?? "").Equals(proyecto.Nombre);
        }

        private void HabilitarBotonGuardarSiHayCambios()
        {
            if (cargando) return;
            buttonGuardar.IsEnabled = AlgunCampoCambio();
        }

        private bool FechaDeInicioValida()
        {
            DateTime nueva = Ui.FechaDe(dateTimePickerFechaInicio);
            return proyecto.Etapas.All(etapa => etapa.FechaInicio >= nueva);
        }

        private async Task Guardar()
        {
            if (!FechaDeInicioValida())
            {
                await AyudanteVisual.CartelExclamacion(this,
                    "La fecha de inicio es inválida, un proyecto no puede empezar luego que una de sus etapas.",
                    "Fecha de inicio inválida.");
                InicializarCampos();
            }
            else if (string.IsNullOrWhiteSpace(textBoxNombre.Text))
            {
                await AyudanteVisual.CartelExclamacion(this, "El nombre no puede ser vacío.", "Campo inválido");
            }
            else if (string.IsNullOrWhiteSpace(textBoxObjetivo.Text))
            {
                await AyudanteVisual.CartelExclamacion(this, "El objetivo no puede ser vacío.", "Campo inválido");
            }
            else
            {
                proyecto.Nombre = textBoxNombre.Text;
                proyecto.Objetivo = textBoxObjetivo.Text;
                proyecto.FechaInicio = Ui.FechaDe(dateTimePickerFechaInicio);
                buttonGuardar.IsEnabled = false;
                GuardarCambiosProyecto();
                Close();
            }
        }
    }
}

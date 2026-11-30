using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Dominio;
using DominioInterfaz;
using InterfazAvalonia.Utiles;
using PersistenciaImp;
using PersistenciaInterfaz;

namespace InterfazAvalonia.Vistas
{
    /// <summary>Construye los nodos del árbol de tareas (compartido por etapa y tarea).</summary>
    public static class ArbolTareas
    {
        public static bool EsCompuesta(ITarea tarea)
        {
            return tarea.GetType() == typeof(TareaCompuesta) || tarea.GetType().BaseType == typeof(TareaCompuesta);
        }

        public static TreeViewItem Nodo(ITarea tarea)
        {
            bool compuesta = EsCompuesta(tarea);
            var nodo = new TreeViewItem
            {
                Header = Ui.ConIcono(compuesta ? Ui.ICONO_TAREA_COMPUESTA : Ui.ICONO_TAREA_SIMPLE, tarea.ToString()),
                Tag = tarea
            };
            if (compuesta)
            {
                foreach (ITarea subtarea in ((TareaCompuesta)tarea).Subtareas)
                {
                    nodo.Items.Add(Nodo(subtarea));
                }
            }
            return nodo;
        }

        public static Tarea Seleccionada(TreeView arbol)
        {
            return (arbol.SelectedItem as TreeViewItem)?.Tag as Tarea;
        }
    }

    public class VentanaDetallesEtapa : Window
    {
        private const string MOSTRAR_TAREAS_CAMINO_CRITICO = "Mostrar solo tareas del camino crítico";
        private const string MOSTRAR_TODAS_TAREAS = "Mostrar todas las tareas";

        private readonly IEtapa etapa;
        private readonly IContextoGestorProyectos contexto;
        private bool mostrandoCaminoCritico = false;
        private bool cargando;

        private readonly TextBlock labelIdentifiacion = Ui.Etiqueta("");
        private readonly TextBox textBoxNombre = Ui.Texto();
        private readonly CalendarDatePicker dateTimePickerFechaInicio = Ui.Fecha();
        private readonly TextBox textBoxFechaFin = Ui.Texto(soloLectura: true);
        private readonly TextBlock labelDuracionPendiente = Ui.Etiqueta("");
        private readonly TextBox textBoxDuracionEstimada = Ui.Texto().SoloNumeros();
        private readonly TextBlock labelAvance = Ui.Etiqueta("");
        private readonly TreeView arbolDeTareas = new TreeView { MinHeight = 180 };
        private readonly Button buttonGuardar = new Button { Content = "_Guardar", IsEnabled = false, MinWidth = 100 };
        private readonly Button buttonEliminar = new Button { Content = "_Eliminar tarea", IsEnabled = false };
        private readonly Button buttonAsignarAntecesora = new Button { Content = "_Asignar antecesora", IsEnabled = false };
        private readonly Button buttonMostrarCaminoCritico = new Button { Content = MOSTRAR_TAREAS_CAMINO_CRITICO };

        public VentanaDetallesEtapa(int etapaID, IContextoGestorProyectos contexto)
        {
            this.contexto = contexto;
            etapa = contexto.ObtenerEtapa(etapaID);
            Width = 640;
            Height = 700;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ArmarContenido();
            InicializarComponentes();

            textBoxNombre.TextChanged += (s, e) => HabilitarBotonGuardar();
            dateTimePickerFechaInicio.SelectedDateChanged += (s, e) => HabilitarBotonGuardar();
            textBoxDuracionEstimada.TextChanged += (s, e) => HabilitarBotonGuardar();
            arbolDeTareas.SelectionChanged += (s, e) =>
            {
                if (HayTareaSeleccionada())
                {
                    buttonEliminar.IsEnabled = true;
                    InicializarBotonAsignarAntecesora();
                }
            };
            arbolDeTareas.DoubleTapped += async (s, e) =>
            {
                if (HayTareaSeleccionada()) await EditarTareaVentana(TareaSeleccionada(), false);
            };
        }

        private void ArmarContenido()
        {
            buttonGuardar.Click += (s, e) => Guardar();
            buttonEliminar.Click += async (s, e) => await EliminarTarea();
            buttonAsignarAntecesora.Click += async (s, e) =>
            {
                if (HayTareaSeleccionada())
                    await new VentanaAsignarAntecesora(etapa, TareaSeleccionada(), contexto).ShowDialog(this);
            };
            buttonMostrarCaminoCritico.Click += (s, e) => AlternarCaminoCritico();

            var formulario = Ui.Formulario(
                ("Identificación:", labelIdentifiacion),
                ("Nombre:", textBoxNombre),
                ("Fecha inicio:", dateTimePickerFechaInicio),
                ("Fecha finalización:", textBoxFechaFin),
                ("Duracion pendiente:", labelDuracionPendiente),
                ("Duracion estimada:", textBoxDuracionEstimada));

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
                        arbolDeTareas,
                        Ui.Horizontal(8,
                            Ui.BotonAsync("Agregar _tarea simple", AgregarTareaSimple),
                            Ui.BotonAsync("Agregar tarea compuesta", AgregarTareaCompuesta),
                            buttonEliminar),
                        Ui.Horizontal(8, buttonAsignarAntecesora, buttonMostrarCaminoCritico),
                        buttonGuardar
                    }
                }
            };
        }

        private void InicializarComponentes()
        {
            cargando = true;
            Title = "Detalles de la etapa: " + etapa.Nombre;
            labelIdentifiacion.Text = etapa.EtapaID.ToString();
            textBoxNombre.Text = etapa.Nombre;
            Ui.FijarFecha(dateTimePickerFechaInicio, etapa.FechaInicio);
            textBoxFechaFin.Text = etapa.FechaFinalizacion.ToString();
            labelDuracionPendiente.Text = etapa.CalcularDuracionPendiente() + " días.";
            buttonEliminar.IsEnabled = false;
            if (etapa.DuracionEstimada > 0)
                textBoxDuracionEstimada.IsReadOnly = true;
            textBoxDuracionEstimada.Text = etapa.DuracionEstimada.ToString();
            InicializarBotonAsignarAntecesora();
            ActualizarArbolTareas();
            Ui.MostrarAvance(labelAvance, etapa.FechaInicio, etapa.DuracionEstimada);
            cargando = false;
        }

        private void InicializarBotonAsignarAntecesora()
        {
            buttonAsignarAntecesora.IsEnabled = etapa.Tareas.Count > 1 && HayTareaSeleccionada();
        }

        private void ActualizarArbolTareas()
        {
            arbolDeTareas.Items.Clear();
            List<Tarea> listaARecorrer = mostrandoCaminoCritico ? etapa.ObtenerCaminoCritico() : etapa.Tareas;
            foreach (ITarea tarea in listaARecorrer)
            {
                arbolDeTareas.Items.Add(ArbolTareas.Nodo(tarea));
            }
        }

        private bool HayTareaSeleccionada()
        {
            return arbolDeTareas.SelectedItem != null;
        }

        private Tarea TareaSeleccionada()
        {
            return ArbolTareas.Seleccionada(arbolDeTareas);
        }

        private async Task EliminarTarea()
        {
            if (!HayTareaSeleccionada()) return;
            if (!etapa.Tareas.Contains(TareaSeleccionada()))
            {
                await AyudanteVisual.CartelExclamacion(this,
                    "La tarea seleccionada no es una hija directa de la etapa actual.\n" +
                    "Para eliminar la tarea, deberá ir a la tarea padre y desde ahí eliminarla.", "No tiene permisos");
                return;
            }
            string mensaje = TareaSeleccionada().GetType() == typeof(TareaSimple)
                ? "¿Seguro desea eliminar esta tarea?"
                : "¿Seguro desea eliminar esta tarea compuesta?\nEsto eliminará la tarea con todas sus subtareas.";
            if (await AyudanteVisual.CartelConfirmacion(this, mensaje, "Eliminación"))
            {
                etapa.EliminarTarea(TareaSeleccionada());
                contexto.ModificarEtapa(etapa);
                InicializarComponentes();
            }
        }

        private void HabilitarBotonGuardar()
        {
            if (cargando) return;
            buttonGuardar.IsEnabled = AlgunCampoCambio();
        }

        private bool AlgunCampoCambio()
        {
            return !(textBoxNombre.Text ?? "").Equals(etapa.Nombre)
                || !Ui.FechaDe(dateTimePickerFechaInicio).Date.Equals(etapa.FechaInicio.Date)
                || CambioDuracionEstimada();
        }

        private bool CambioDuracionEstimada()
        {
            return int.TryParse(textBoxDuracionEstimada.Text, out int valor) && valor != etapa.DuracionEstimada;
        }

        private async void Guardar()
        {
            if (!int.TryParse(textBoxDuracionEstimada.Text, out int duracion))
            {
                await AyudanteVisual.CartelExclamacion(this, "La duración estimada debe ser un número entero.", "Campo inválido");
                return;
            }
            etapa.Nombre = textBoxNombre.Text;
            etapa.FechaInicio = Ui.FechaDe(dateTimePickerFechaInicio);
            etapa.DuracionEstimada = duracion;
            contexto.ModificarEtapa(etapa);
            InicializarComponentes();
            buttonGuardar.IsEnabled = false;
            Close();
        }

        private async Task EditarTareaVentana(ITarea tarea, bool esNuevaTarea)
        {
            var ventanaDetalles = new VentanaDetallesTarea(tarea, esNuevaTarea, contexto);
            await ventanaDetalles.ShowDialog(this);
            InicializarComponentes();
        }

        private async Task AgregarTareaSimple()
        {
            TareaSimple tarea = new TareaSimple(new ContextoGestorProyectos());
            etapa.AgregarTarea(tarea);
            contexto.ModificarEtapa(etapa);
            await EditarTareaVentana(tarea, true);
            InicializarComponentes();
        }

        private async Task AgregarTareaCompuesta()
        {
            TareaCompuesta tarea = new TareaCompuesta(new ContextoGestorProyectos());
            etapa.AgregarTarea(tarea);
            contexto.ModificarEtapa(etapa);
            await EditarTareaVentana(tarea, true);
            InicializarComponentes();
        }

        private void AlternarCaminoCritico()
        {
            mostrandoCaminoCritico = !mostrandoCaminoCritico;
            buttonMostrarCaminoCritico.Content = mostrandoCaminoCritico ? MOSTRAR_TODAS_TAREAS : MOSTRAR_TAREAS_CAMINO_CRITICO;
            InicializarComponentes();
        }
    }
}

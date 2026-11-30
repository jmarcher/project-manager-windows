using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Dominio;
using DominioInterfaz;
using InterfazAvalonia.Utiles;
using PersistenciaInterfaz;

namespace InterfazAvalonia.Vistas
{
    public class VentanaDetallesTarea : Window
    {
        private ITarea tarea;
        private readonly bool esNuevaTarea;
        private readonly IContextoGestorProyectos contexto;

        private readonly TextBox textBoxNombre = Ui.Texto();
        private readonly TextBox textBoxObjetivo = Ui.Texto();
        private readonly TextBox textBoxDescripcion = Ui.Texto(multilinea: true);
        private readonly TextBox textBoxDuracionPendiente = Ui.Texto().SoloNumeros();
        private readonly TextBox textBoxDuracionEstimada = Ui.Texto().SoloNumeros();
        private readonly CalendarDatePicker dateTimePickerFechaInicio = Ui.Fecha();
        private readonly CalendarDatePicker dateTimePickerFechaFinalizacion = Ui.Fecha();
        private readonly ComboBox comboBoxPrioridad = new ComboBox { MinWidth = 160 };
        private readonly TextBlock labelAvance = Ui.Etiqueta("");
        private readonly ListBox listViewAntecesoras = new ListBox { MinHeight = 80, MaxHeight = 140 };
        private readonly ListBox listViewPersonas = new ListBox { MinHeight = 80, MaxHeight = 140 };
        private readonly TreeView treeViewSubtareas = new TreeView { MinHeight = 120, MaxHeight = 220 };
        private readonly Button buttonAgregarSubtarea = new Button { Content = "+", MinWidth = 36 };
        private readonly Button buttonEliminarSubtarea = new Button { Content = "-", MinWidth = 36 };
        private readonly Button buttonEliminarAntecesora = new Button { Content = "-", MinWidth = 36, IsEnabled = false };

        public VentanaDetallesTarea(ITarea tarea, bool esNueva, IContextoGestorProyectos contexto)
        {
            this.contexto = contexto;
            this.tarea = contexto.ObtenerTarea(tarea.TareaID);
            this.tarea.Contexto = contexto;
            esNuevaTarea = esNueva;

            Width = 680;
            Height = 760;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            comboBoxPrioridad.Items.Add("Baja");
            comboBoxPrioridad.Items.Add("Media");
            comboBoxPrioridad.Items.Add("Alta");

            ArmarContenido();
            RefrescarPantalla();
        }

        private void ArmarContenido()
        {
            buttonAgregarSubtarea.Click += async (s, e) => await AgregarSubtarea();
            buttonEliminarSubtarea.Click += async (s, e) => await EliminarSubtarea();
            buttonEliminarAntecesora.Click += async (s, e) => await EliminarAntecesora();
            listViewAntecesoras.SelectionChanged += (s, e) => InicializarBotonEliminarAntecesora();
            treeViewSubtareas.DoubleTapped += async (s, e) =>
            {
                if (TareaSeleccionadaArbol() != null) await EditarTareaVentana(TareaSeleccionadaArbol(), false);
            };

            var botonAgregarPersona = Ui.BotonAsync("+", AgregarPersona, 36);
            var botonEliminarPersona = Ui.BotonAsync("-", EliminarPersona, 36);
            var botonGuardar = Ui.BotonAsync("_Guardar", Guardar, 110);
            var botonHistorial = Ui.BotonAsync("Ver historial", async () =>
                await new VentanaVerHistorial("Historial de la tarea", tarea.Historial).ShowDialog(this), 110);

            var formulario = Ui.Formulario(
                ("Nombre:", textBoxNombre),
                ("Objetivo:", textBoxObjetivo),
                ("Descripción:", textBoxDescripcion),
                ("Fecha inicio:", dateTimePickerFechaInicio),
                ("Fecha finalización:", dateTimePickerFechaFinalizacion),
                ("Duracion pendiente:", textBoxDuracionPendiente),
                ("Duracion estimada:", textBoxDuracionEstimada),
                ("Prioridad:", comboBoxPrioridad));

            Content = new ScrollViewer
            {
                Content = new StackPanel
                {
                    Margin = new Thickness(16),
                    Spacing = 10,
                    Children =
                    {
                        formulario,
                        labelAvance,
                        Ui.Horizontal(8, Ui.Etiqueta("Subtareas:"), buttonAgregarSubtarea, buttonEliminarSubtarea),
                        treeViewSubtareas,
                        Ui.Horizontal(8, Ui.Etiqueta("Antecesoras:"), buttonEliminarAntecesora),
                        listViewAntecesoras,
                        Ui.Horizontal(8, Ui.Etiqueta("Personas:"), botonAgregarPersona, botonEliminarPersona),
                        listViewPersonas,
                        Ui.Horizontal(8, botonGuardar, botonHistorial)
                    }
                }
            };
        }

        // ---------- carga de datos ----------

        private void RefrescarPantalla()
        {
            InicializarCampos();
            DeshabilitarControlesParaTareaCompuesta();
            DeshabilitarControlesSiEsTareaEditada();
            InicializarListViewAntecesoras();
            InicializarArbolSubtareas();
            InicializarListViewPersonas();
            Ui.MostrarAvance(labelAvance, tarea.FechaInicio, tarea.DuracionEstimada);
        }

        private void InicializarCampos()
        {
            Title = "Tarea: " + tarea.Nombre + ", fecha inicio: " + tarea.FechaInicio.ToShortDateString();
            textBoxNombre.Text = tarea.Nombre;
            textBoxObjetivo.Text = tarea.Objetivo;
            textBoxDuracionPendiente.Text = tarea.CalcularDuracionPendiente().ToString();
            textBoxDescripcion.Text = tarea.Descripcion;
            Ui.FijarFecha(dateTimePickerFechaInicio, tarea.FechaInicio);
            Ui.FijarFecha(dateTimePickerFechaFinalizacion, tarea.FechaFinalizacion);
            comboBoxPrioridad.SelectedIndex = tarea.Prioridad;
            textBoxDuracionEstimada.Text = tarea.DuracionEstimada.ToString();
            IProyecto padre = tarea.ObtenerProyectoPadre();
            if (padre != null)
            {
                Ui.FijarFechaMinima(dateTimePickerFechaInicio, padre.FechaInicio);
                Ui.FijarFechaMinima(dateTimePickerFechaFinalizacion, padre.FechaInicio);
            }
        }

        private void DeshabilitarControlesParaTareaCompuesta()
        {
            if (ArbolTareas.EsCompuesta(tarea))
            {
                dateTimePickerFechaFinalizacion.IsEnabled = false;
                textBoxDuracionPendiente.IsReadOnly = true;
            }
            else
            {
                buttonAgregarSubtarea.IsEnabled = false;
                buttonEliminarSubtarea.IsEnabled = false;
            }
        }

        private void DeshabilitarControlesSiEsTareaEditada()
        {
            dateTimePickerFechaFinalizacion.IsEnabled = esNuevaTarea;
            dateTimePickerFechaInicio.IsEnabled = esNuevaTarea;
            textBoxDuracionEstimada.IsReadOnly = !esNuevaTarea;
        }

        private void InicializarListViewAntecesoras()
        {
            listViewAntecesoras.Items.Clear();
            foreach (ITarea actual in tarea.Antecesoras)
            {
                listViewAntecesoras.Items.Add(new ListBoxItem
                {
                    Content = Ui.ConIcono(ArbolTareas.EsCompuesta(actual) ? Ui.ICONO_TAREA_COMPUESTA : Ui.ICONO_TAREA_SIMPLE, actual.ToString()),
                    Tag = actual
                });
            }
            InicializarBotonEliminarAntecesora();
        }

        private void InicializarArbolSubtareas()
        {
            treeViewSubtareas.Items.Clear();
            if (ArbolTareas.EsCompuesta(tarea))
            {
                treeViewSubtareas.IsEnabled = true;
                foreach (ITarea actual in ((TareaCompuesta)tarea).Subtareas)
                {
                    treeViewSubtareas.Items.Add(ArbolTareas.Nodo(actual));
                }
            }
            else
            {
                treeViewSubtareas.IsEnabled = false;
            }
        }

        private void InicializarListViewPersonas()
        {
            listViewPersonas.Items.Clear();
            foreach (Persona persona in tarea.Personas)
            {
                listViewPersonas.Items.Add(new ListBoxItem { Content = persona.ToString(), Tag = persona });
            }
        }

        // ---------- guardar ----------

        private string CrearMensaje()
        {
            IProyecto padre = tarea.ObtenerProyectoPadre();
            if (padre == null)
                return "La fecha del proyecto se modificará.";
            return "La fecha del Proyecto se modificara  a: " + padre.FechaFinalizacion +
                   " y su duracion a: " + padre.CalcularDuracionPendiente() + " dias ";
        }

        private async Task Guardar()
        {
            if (!int.TryParse(textBoxDuracionEstimada.Text, out _) || !int.TryParse(textBoxDuracionPendiente.Text, out _))
            {
                await AyudanteVisual.CartelExclamacion(this,
                    "Las duraciones deben ser números enteros.", "Campo inválido");
                return;
            }

            ITarea tareaAnterior = tarea.Clonar();
            bool confirmacion = await AyudanteVisual.CartelConfirmacion(this, CrearMensaje(), "Impacto en la duracion del proyecto");
            if (!confirmacion && esNuevaTarea)
            {
                EliminarTareaActual();
                Close();
            }
            else if (!(confirmacion || esNuevaTarea))
            {
                RefrescarPantalla();
            }
            else if (confirmacion)
            {
                AsignarValoresTarea();
            }
            Close();
        }

        private void AsignarValoresTarea()
        {
            CambiarNombreTarea();
            CambiarObjetivoTarea();
            CambiarPrioridadTarea();
            CambiarDescripcionTarea();
            CambiarFechaDeInicio();
            IProyecto padre = tarea.ObtenerProyectoPadre();
            string modificacion = "La duración pendiente se modificó de " + padre.CalcularDuracionPendiente();
            if (!ArbolTareas.EsCompuesta(tarea))
            {
                TareaSimple tareaSimple = (TareaSimple)tarea;
                CambiarDuracionPendiente(tareaSimple);
                CambiarFechaFinalizacion(tareaSimple);
                tarea = tareaSimple;
            }
            tarea.DuracionEstimada = int.Parse(textBoxDuracionEstimada.Text);
            contexto.ModificarTarea(tarea);
            padre = tarea.ObtenerProyectoPadre();
            modificacion += " a " + padre.CalcularDuracionPendiente();
            padre.AgregarModificacion(modificacion);
            contexto.ModificarProyecto(padre);
        }

        private void CambiarFechaFinalizacion(TareaSimple tareaSimple)
        {
            DateTime nueva = Ui.FechaDe(dateTimePickerFechaFinalizacion);
            if (tareaSimple.FechaFinalizacion.Date != nueva.Date)
            {
                tareaSimple.AgregarModificacion("Cambiada la fecha de finalización de " + tareaSimple.FechaFinalizacion.ToShortDateString()
                    + " a " + nueva.ToShortDateString());
                tareaSimple.FechaFinalizacion = nueva;
            }
        }

        private void CambiarDuracionPendiente(TareaSimple tareaSimple)
        {
            int nueva = int.Parse(textBoxDuracionPendiente.Text);
            if (tareaSimple.DuracionPendiente != nueva)
            {
                tareaSimple.AgregarModificacion("Cambiada la duración de " + tareaSimple.DuracionPendiente
                    + " a " + textBoxDuracionPendiente.Text);
                tareaSimple.DuracionPendiente = nueva;
            }
        }

        private void CambiarFechaDeInicio()
        {
            DateTime nueva = Ui.FechaDe(dateTimePickerFechaInicio);
            if (tarea.FechaInicio.Date != nueva.Date)
            {
                tarea.AgregarModificacion("Cambiada la fecha de inicio de " + tarea.FechaInicio.ToShortDateString()
                    + " a " + nueva.ToShortDateString());
                tarea.FechaInicio = nueva;
            }
        }

        private void CambiarDescripcionTarea()
        {
            string nueva = textBoxDescripcion.Text ?? string.Empty;
            if (!(tarea.Descripcion ?? string.Empty).Equals(nueva))
            {
                tarea.AgregarModificacion("Cambiada la descripcion de ''"
                    + tarea.Descripcion + "'' a ''" + nueva + "''");
                tarea.Descripcion = nueva;
            }
        }

        private void CambiarPrioridadTarea()
        {
            string nueva = comboBoxPrioridad.SelectedItem?.ToString();
            if (nueva != null && !tarea.prioridadAString().Equals(nueva))
            {
                tarea.AgregarModificacion("Prioridad cambiada de " + tarea.prioridadAString() + " a " + nueva);
                tarea.DefinirPrioridad(nueva);
            }
        }

        private void CambiarObjetivoTarea()
        {
            string nuevo = textBoxObjetivo.Text ?? string.Empty;
            if (!(tarea.Objetivo ?? string.Empty).Equals(nuevo))
            {
                tarea.AgregarModificacion("Cambiado el objetivo de ''" + tarea.Objetivo + "'' a ''" + nuevo + "''");
                tarea.Objetivo = nuevo;
            }
        }

        private void CambiarNombreTarea()
        {
            string nuevo = textBoxNombre.Text ?? string.Empty;
            if (!(tarea.Nombre ?? string.Empty).Equals(nuevo))
            {
                tarea.AgregarModificacion("Cambiado nombre de ''" + tarea.Nombre + "'' a ''" + nuevo + "''");
                tarea.Nombre = nuevo;
            }
        }

        private void EliminarTareaActual()
        {
            foreach (IProyecto proyecto in contexto.DevolverProyectos().ToList())
            {
                foreach (IEtapa etapa in proyecto.Etapas)
                {
                    foreach (Tarea tareaRecorrida in etapa.Tareas)
                    {
                        if (tareaRecorrida.Equals(tarea))
                        {
                            etapa.Tareas.Remove(tareaRecorrida);
                            contexto.ModificarEtapa(etapa);
                            break;
                        }
                    }
                }
            }
        }

        // ---------- subtareas ----------

        private Tarea TareaSeleccionadaArbol()
        {
            return ArbolTareas.Seleccionada(treeViewSubtareas);
        }

        private async Task EditarTareaVentana(ITarea tareaAEditar, bool esNueva)
        {
            var ventana = new VentanaDetallesTarea(tareaAEditar, esNueva, contexto);
            await ventana.ShowDialog(this);
            RefrescarPantalla();
        }

        private async Task AgregarSubtarea()
        {
            if (ArbolTareas.EsCompuesta(tarea))
            {
                Tarea tareaNueva = new TareaSimple(contexto);
                ((TareaCompuesta)tarea).Subtareas.Add(tareaNueva);
                tarea.AgregarModificacion("Agregada una subtarea.");
                contexto.ModificarTarea(tarea);
                await new VentanaDetallesTarea(tareaNueva, true, contexto).ShowDialog(this);
                RefrescarPantalla();
            }
            else
            {
                await AyudanteVisual.CartelExclamacion(this,
                    "Esta es una tarea simple no se le pueden agregar subtareas.", "Acción no posible.");
            }
        }

        private async Task EliminarSubtarea()
        {
            Tarea seleccionada = TareaSeleccionadaArbol();
            if (seleccionada == null) return;
            string mensaje = ArbolTareas.EsCompuesta(seleccionada)
                ? "¿Seguro desea eliminar esta subtarea compuesta?\nEsto eliminará todas las subtareas que la componen."
                : "¿Seguro desea eliminar esta subtarea?";
            if (await AyudanteVisual.CartelConfirmacion(this, mensaje, "Eliminación"))
            {
                TareaCompuesta tareaCompuesta = (TareaCompuesta)tarea;
                DateTime fechaFinalizacion = tareaCompuesta.FechaFinalizacion;
                int duracionPendiente = tareaCompuesta.CalcularDuracionPendiente();
                tareaCompuesta.EliminarSubtarea(seleccionada);

                CambiarATareaSimple(tareaCompuesta, fechaFinalizacion, duracionPendiente);
                tareaCompuesta.AgregarModificacion("Eliminada subtarea " + seleccionada);
                contexto.ModificarTarea(tareaCompuesta);
                RefrescarPantalla();
            }
        }

        private void CambiarATareaSimple(TareaCompuesta tareaCompuesta, DateTime fechaFinalizacion, int duracionPendiente)
        {
            if (tareaCompuesta.Subtareas.Count == 0)
            {
                tarea = new TareaSimple(contexto)
                {
                    Nombre = tarea.Nombre,
                    FechaInicio = tareaCompuesta.FechaInicio,
                    FechaFinalizacion = fechaFinalizacion,
                    DuracionPendiente = duracionPendiente,
                    Prioridad = tareaCompuesta.Prioridad,
                    Antecesoras = tareaCompuesta.Antecesoras,
                    Descripcion = tareaCompuesta.Descripcion,
                    Objetivo = tareaCompuesta.Objetivo,
                    Personas = tareaCompuesta.Personas
                };
            }
        }

        // ---------- antecesoras ----------

        private Tarea AntecesoraSeleccionada()
        {
            return (listViewAntecesoras.SelectedItem as ListBoxItem)?.Tag as Tarea;
        }

        private void InicializarBotonEliminarAntecesora()
        {
            buttonEliminarAntecesora.IsEnabled = listViewAntecesoras.Items.Count > 0 && AntecesoraSeleccionada() != null;
        }

        private async Task EliminarAntecesora()
        {
            Tarea seleccionada = AntecesoraSeleccionada();
            if (seleccionada == null) return;
            if (await AyudanteVisual.CartelConfirmacion(this, "¿Seguro desea eliminar esta tarea antecesora?", "Eliminación"))
            {
                foreach (Tarea antecesora in seleccionada.Antecesoras)
                {
                    if (!tarea.Antecesoras.Contains(antecesora))
                    {
                        tarea.Antecesoras.Add(antecesora);
                    }
                }
                tarea.Antecesoras.Remove(seleccionada);
                tarea.AgregarModificacion("Eliminada antecesora " + seleccionada);
                contexto.ModificarTarea(tarea);
                InicializarListViewAntecesoras();
            }
        }

        // ---------- personas ----------

        private async Task AgregarPersona()
        {
            await new VentanaAgregarNuevaPersona(tarea, contexto).ShowDialog(this);
            RefrescarPantalla();
        }

        private async Task EliminarPersona()
        {
            if (listViewPersonas.SelectedItem is ListBoxItem item && item.Tag is Persona persona)
            {
                if (await AyudanteVisual.CartelConfirmacion(this, "¿Seguro desea eliminar esta persona?", "Eliminación"))
                {
                    tarea.Personas.Remove(persona);
                    tarea.AgregarModificacion("Eliminada la persona " + persona);
                    contexto.ModificarTarea(tarea);
                    InicializarListViewPersonas();
                }
            }
        }
    }
}

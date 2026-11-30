using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Dominio;
using DominioInterfaz;
using InterfazAvalonia.Utiles;
using PersistenciaImp;
using PersistenciaInterfaz;

namespace InterfazAvalonia.Vistas
{
    public class FilaProyecto
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Objetivo { get; set; }
        public DateTime Inicio { get; set; }
        public string InicioTexto => Inicio.ToString();
        public string FinTexto { get; set; }
        public DateTime FinOrden { get; set; }
        public int DuracionPendiente { get; set; }
        public IBrush Color { get; set; }
    }

    public class VentanaPrincipal : Window
    {
        private IContextoGestorProyectos Contexto;
        private readonly DataGrid grilla = new DataGrid();

        public VentanaPrincipal()
        {
            Title = "Gestión de proyectos";
            Width = 860;
            Height = 520;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            ConfigurarGrilla();
            Content = ArmarContenido();
            Opened += async (s, e) => await CargarAsync();
        }

        private Control ArmarContenido()
        {
            var menuProyecto = new MenuItem { Header = "_Proyecto" };
            var crear = new MenuItem { Header = "_Crear nuevo" };
            crear.Click += async (s, e) => await AgregarNuevoProyecto();
            menuProyecto.Items.Add(crear);

            var menuAyuda = new MenuItem { Header = "_Ayuda" };
            var leyenda = new MenuItem { Header = "_Leyenda de colores" };
            leyenda.Click += async (s, e) => await new VentanaLeyendaDeColores().ShowDialog(this);
            var acercaDe = new MenuItem { Header = "_Acerca de" };
            acercaDe.Click += async (s, e) => await AyudanteVisual.CartelInformacion(this,
                "Obligatorio 2\nDiseño de aplicaciones 1\nUniversidad ORT\nJoaquín Marcher\nJoaquín Musé", "Acerca de");
            menuAyuda.Items.Add(leyenda);
            menuAyuda.Items.Add(acercaDe);

            var menu = new Menu();
            menu.Items.Add(menuProyecto);
            menu.Items.Add(menuAyuda);

            var botones = Ui.Horizontal(8,
                Ui.BotonAsync("_Crear proyecto", AgregarNuevoProyecto, 130),
                Ui.BotonAsync("_Eliminar proyecto", EliminarProyecto, 130));
            botones.Margin = new Thickness(10);

            var panel = new DockPanel();
            DockPanel.SetDock(menu, Dock.Top);
            DockPanel.SetDock(botones, Dock.Bottom);
            panel.Children.Add(menu);
            panel.Children.Add(botones);
            grilla.Margin = new Thickness(10, 10, 10, 0);
            panel.Children.Add(grilla);
            return panel;
        }

        private void ConfigurarGrilla()
        {
            grilla.IsReadOnly = true;
            grilla.AutoGenerateColumns = false;
            grilla.SelectionMode = DataGridSelectionMode.Single;
            grilla.GridLinesVisibility = DataGridGridLinesVisibility.All;
            grilla.CanUserSortColumns = true;
            grilla.CanUserResizeColumns = true;

            grilla.Columns.Add(Columna("ID", "Id", 70));
            grilla.Columns.Add(Columna("Nombre", "Nombre", 130));
            grilla.Columns.Add(Columna("Objetivo", "Objetivo", 160));
            grilla.Columns.Add(Columna("Fecha inicio", "InicioTexto", 150, "Inicio"));
            grilla.Columns.Add(Columna("Fecha finalizacion", "FinTexto", 150, "FinOrden"));
            grilla.Columns.Add(Columna("Duración pendiente (dias)", "DuracionPendiente", 160));

            grilla.LoadingRow += (s, e) =>
            {
                if (e.Row.DataContext is FilaProyecto fila) e.Row.Foreground = fila.Color;
            };
            grilla.DoubleTapped += async (s, e) => await AbrirDetalles();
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

        private async Task CargarAsync()
        {
            try
            {
                Contexto = new ContextoGestorProyectos();
                ActualizarListaDeProyectos();
            }
            catch (Exception ex)
            {
                await AyudanteVisual.CartelExclamacion(this,
                    "No se pudo conectar con la base de datos.\n" +
                    "Verifique que SQL Server esté corriendo (docker compose up -d).\n\n" + ex.Message,
                    "Error de base de datos");
            }
        }

        private void ActualizarListaDeProyectos()
        {
            var filas = new List<FilaProyecto>();
            foreach (Proyecto proyecto in Contexto.DevolverProyectos().ToList())
            {
                proyecto.Contexto = Contexto;
                filas.Add(CrearFila(proyecto));
            }
            var vista = new DataGridCollectionView(filas);
            vista.SortDescriptions.Add(DataGridSortDescription.FromPath("FinOrden", ListSortDirection.Ascending));
            grilla.ItemsSource = vista;
        }

        private static FilaProyecto CrearFila(Proyecto proyecto)
        {
            var fila = new FilaProyecto
            {
                Id = proyecto.ProyectoID,
                Nombre = proyecto.Nombre,
                Objetivo = proyecto.Objetivo,
                Inicio = proyecto.FechaInicio,
                DuracionPendiente = proyecto.CalcularDuracionPendiente()
            };
            if (proyecto.EstaFinalizado)
            {
                fila.FinTexto = "Proyecto Finalizado";
                fila.FinOrden = DateTime.MinValue.AddDays(1);
                fila.Color = Brushes.Red;
            }
            else if (proyecto.EstaAtrasado)
            {
                fila.FinTexto = "Proyecto Atrasado";
                fila.FinOrden = DateTime.MinValue;
                fila.Color = Brushes.Orange;
            }
            else
            {
                fila.FinTexto = proyecto.FechaFinalizacion.ToString();
                fila.FinOrden = proyecto.FechaFinalizacion;
                fila.Color = Brushes.Green;
            }
            return fila;
        }

        private FilaProyecto Seleccionada => grilla.SelectedItem as FilaProyecto;

        private async Task AbrirDetalles()
        {
            if (Seleccionada == null || Contexto == null) return;
            IProyecto proyecto = Contexto.ObtenerProyecto(Seleccionada.Id);
            var ventana = new VentanaDetallesProyecto(proyecto.ProyectoID, Contexto);
            await ventana.ShowDialog(this);
            ActualizarListaDeProyectos();
        }

        private async Task AgregarNuevoProyecto()
        {
            if (Contexto == null) return;
            await new VentanaAltaDeProyecto(Contexto).ShowDialog(this);
            ActualizarListaDeProyectos();
        }

        private async Task EliminarProyecto()
        {
            if (Seleccionada == null || Contexto == null) return;
            if (await AyudanteVisual.CartelConfirmacion(this,
                "¿Seguro desea eliminar este proyecto?\n" +
                "La siguiente acción, eliminará el pryecto con todas sus etapas y tareas.", "Eliminación de proyecto"))
            {
                Contexto.EliminarProyecto(Seleccionada.Id);
                ActualizarListaDeProyectos();
            }
        }
    }
}

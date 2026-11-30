using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using InterfazAvalonia.Vistas;

namespace InterfazAvalonia
{
    public class App : Application
    {
        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime escritorio)
            {
                escritorio.MainWindow = new VentanaPrincipal();
            }
            base.OnFrameworkInitializationCompleted();
        }
    }
}

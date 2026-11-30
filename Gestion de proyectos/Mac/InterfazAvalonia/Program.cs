using System;
using System.Data.Common;
using System.Data.SqlClient;
using Avalonia;

namespace InterfazAvalonia
{
    static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            // EF6 on .NET (Core) needs the SqlClient provider registered explicitly.
            DbProviderFactories.RegisterFactory("System.Data.SqlClient", SqlClientFactory.Instance);
            AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .LogToTrace()
                .StartWithClassicDesktopLifetime(args);
        }
    }
}

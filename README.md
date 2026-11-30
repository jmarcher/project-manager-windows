# LEAME #
Obligatorio 1 - Diseño de aplicaciones 1 - Universisdad ORT

### Integrantes ###

* Joaquín Marcher - 183794
* Joaquín Musé - 175213

### Run on macOS ###

The original WinForms UI is Windows-only. `Gestion de proyectos/Mac/` has a .NET 8 / Avalonia port
that compiles the same Dominio and Persistencia sources.

    brew install dotnet
    brew install --cask docker
    cd "Gestion de proyectos" && ./run-mac.sh

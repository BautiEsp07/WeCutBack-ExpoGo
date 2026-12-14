using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

// Este proyecto solo inicia los dos servidores; no contiene reglas del negocio.
var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
while (carpeta is not null && !File.Exists(Path.Combine(carpeta.FullName, "WeCutBack.csproj")))
    carpeta = carpeta.Parent;

if (carpeta is null)
{
    Console.Error.WriteLine("No se encontró la carpeta del proyecto We Cut Back.");
    return 1;
}

var modoExpo = Environment.GetEnvironmentVariable("WECUTBACK_EXPO") == "1";
var procesos = new List<Process>();
var detener = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
Console.CancelKeyPress += (_, evento) =>
{
    evento.Cancel = true;
    detener.TrySetResult();
};
AppDomain.CurrentDomain.ProcessExit += (_, _) => DetenerProcesos();

try
{
    foreach (var puerto in new[] { 5100, 5200 })
    {
        var comprobacion = new TcpListener(IPAddress.Loopback, puerto);
        try
        {
            comprobacion.Start();
        }
        catch (SocketException)
        {
            Console.Error.WriteLine($"El puerto {puerto} está ocupado. Detené la instancia anterior antes de ejecutar dotnet run.");
            return 1;
        }
        finally
        {
            comprobacion.Stop();
        }
    }

    Console.WriteLine("Iniciando We Cut Back...");
    Console.WriteLine("Web: http://localhost:5200");
    Console.WriteLine("API: http://localhost:5100");
    if (modoExpo) Console.WriteLine("Modo Expo: web y API accesibles desde la red local. Usar solo en una red de confianza.");
    Console.WriteLine("Presioná Ctrl+C para detener ambos servidores.");

    var api = Iniciar("API", "WeCutBack.Api");
    var web = Iniciar("WEB", "WeCutBack.Web");
    await Task.WhenAny(api.WaitForExitAsync(), web.WaitForExitAsync(), detener.Task);

    if (!detener.Task.IsCompleted)
    {
        var terminado = procesos.FirstOrDefault(p => p.HasExited);
        Console.Error.WriteLine("Uno de los servidores terminó. Se detendrá también el otro.");
        return terminado is null || terminado.ExitCode == 0 ? 1 : terminado.ExitCode;
    }
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine("No se pudo iniciar We Cut Back: " + ex.Message);
    return 1;
}
finally
{
    DetenerProcesos();
    foreach (var proceso in procesos)
        proceso.Dispose();
    procesos.Clear();
}

Process Iniciar(string nombre, string proyecto)
{
    var opciones = new ProcessStartInfo("dotnet")
    {
        WorkingDirectory = carpeta.FullName,
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardOutput = true,
        RedirectStandardError = true
    };
    opciones.ArgumentList.Add("run");
    opciones.ArgumentList.Add("--project");
    opciones.ArgumentList.Add(Path.Combine("src", proyecto, proyecto + ".csproj"));
    opciones.ArgumentList.Add("--launch-profile");
    opciones.ArgumentList.Add(modoExpo ? "expo" : "http");
    var proceso = new Process { StartInfo = opciones };
    proceso.OutputDataReceived += (_, e) => { if (e.Data is not null) Console.WriteLine($"[{nombre}] {e.Data}"); };
    proceso.ErrorDataReceived += (_, e) => { if (e.Data is not null) Console.Error.WriteLine($"[{nombre}] {e.Data}"); };
    proceso.Start();
    procesos.Add(proceso);
    proceso.BeginOutputReadLine();
    proceso.BeginErrorReadLine();
    return proceso;
}

void DetenerProcesos()
{
    foreach (var proceso in procesos)
    {
        try
        {
            if (!proceso.HasExited)
            {
                proceso.Kill(entireProcessTree: true);
                proceso.WaitForExit(5000);
            }
        }
        catch (InvalidOperationException) { }
        catch (System.ComponentModel.Win32Exception) { }
    }
}

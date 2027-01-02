using TidyCLI.Duplicates;

namespace TidyCLI.Cli;

public class ConsoleMenu
{
    private readonly DuplicateDetector _detector;
    private readonly DuplicateCleaner _cleaner;
    private string _directory;

    public ConsoleMenu(DuplicateDetector duplicateDetector, DuplicateCleaner duplicateCleaner, string directory)
    {
        _detector = duplicateDetector;
        _cleaner = duplicateCleaner;
        _directory = directory;
    }

    public void Run()
    {
        bool stop = false;
        while (!stop)
        {
            ClearScreen();
            PrintMenu();
            switch (ReadOption())
            {
                case 1:

                    break;
                case 2:
                    ChangeDirectory();
                    break;
                case 0:
                    stop = true;
                    break;
                default:

                    break;
            }
        }
    }

    private void PrintMenu()
    {
        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.WriteLine(@"
  _______     __      ________    ____
 /_  __(_)___/ /_  __/ ____/ /   /  _/
  / / / / __  / / / / /   / /    / /  
 / / / / /_/ / /_/ / /___/ /____/ /   
/_/ /_/\__,_/\__, /\____/_____/___/   
            /____/");
        Console.ResetColor();

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Blue;
        Console.Write("Carpeta activa: ");
        Console.ResetColor();
        Console.WriteLine(_directory);

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.Write("  [1] ");
        Console.ResetColor();
        Console.WriteLine("Escanear duplicados");

        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.Write("  [2] ");
        Console.ResetColor();
        Console.WriteLine("Cambiar carpeta");

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.Write("  [0] ");
        Console.ResetColor();
        Console.WriteLine("Salir");

        Console.WriteLine();
    }

    private int ReadOption()
    {
        int option = -1;

        Console.Write("Introduce la opción: ");
        string? input = Console.ReadLine()?.Trim();
        if (int.TryParse(input, out int parsed))
        {
            option = parsed;
        }

        return option;
    }

    private void ChangeDirectory()
    {
        Console.Write("Introduce la ruta (Enter para cancelar): ");
        string? directory = Console.ReadLine()?.Trim(' ', '"');
        if (!string.IsNullOrWhiteSpace(directory))
        {
            if (Directory.Exists(directory))
            {
                _directory = Path.GetFullPath(directory);
            }
            else
            {
                Console.WriteLine($"La carpeta no existe o no es válida. [{directory}]");
                Pause();
            }
        }
    }

    private void ClearScreen()
    {
        if (!Console.IsOutputRedirected)
        {
            Console.Clear();
        }
    }

    private void Pause()
    {
        Console.WriteLine("Pulsa cualquier tecla para continuar...");
        Console.ReadKey();
    }
}
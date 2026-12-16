using GnomeSort.Core;

// Ejecutar en Release:  dotnet run -c Release
// Para incluir 100,000 elementos:  dotnet run -c Release -- 100000
int[] sizes = [100, 1_000, 10_000, 50_000];
if (args.Length > 0 && args[0] == "100000") sizes = [..sizes, 100_000];

var rng = new Random(12345); // semilla fija => resultados reproducibles

Console.WriteLine("=== BENCHMARK GNOME SORT (.NET 10) ===\n");

// Calentamiento del JIT
GnomeSorter.Sort(Enumerable.Range(0, 500).Reverse().ToArray());

// ---------- 1) int: tamaños x escenarios x direcciones ----------
foreach (var dir in new[] { SortDirection.Ascending, SortDirection.Descending })
{
    Console.WriteLine($"--- int | Orden {dir} ---");
    Console.WriteLine($"{"Escenario",-12}{"N",10}{"Tiempo (ms)",16}{"Ticks",14}{"Comparaciones",18}{"Intercambios",18}{"Ok",5}{"Array.Sort(ms)",16}");

    foreach (int n in sizes)
    {
        foreach (var scenario in new[] { "Aleatorio", "Ordenado", "Invertido" })
        {
            int[] data = Generate(n, scenario, dir);
            int[] reference = (int[])data.Clone();

            var refSw = System.Diagnostics.Stopwatch.StartNew();
            Array.Sort(reference);                       // solo como referencia/validación
            if (dir == SortDirection.Descending) Array.Reverse(reference);
            refSw.Stop();

            var r = GnomeSorter.Sort(data, dir);
            bool ok = data.SequenceEqual(reference);

            Console.WriteLine($"{scenario,-12}{n,10:N0}{r.ElapsedMs,16:F3}{r.ElapsedTicks,14:N0}{r.Comparisons,18:N0}{r.Swaps,18:N0}{(ok ? "SI" : "NO"),5}{refSw.Elapsed.TotalMilliseconds,16:F3}");
        }
        Console.WriteLine();
    }
}

// ---------- 2) Todos los tipos (aleatorio, N = 5,000) ----------
Console.WriteLine("--- Tipos de dato | N = 5,000 | Aleatorio | Ascendente ---");
Console.WriteLine($"{"Tipo",-10}{"Tiempo (ms)",16}{"Comparaciones",18}{"Intercambios",18}{"Ok",5}");
const int N = 5000;
Report("int",     Enumerable.Range(0, N).Select(_ => rng.Next()).ToArray());
Report("double",  Enumerable.Range(0, N).Select(_ => rng.NextDouble() * 1000).ToArray());
Report("decimal", Enumerable.Range(0, N).Select(_ => (decimal)Math.Round(rng.NextDouble() * 1000, 2)).ToArray());
Report("char",    Enumerable.Range(0, N).Select(_ => (char)('a' + rng.Next(26))).ToArray());
Report("string",  Enumerable.Range(0, N).Select(_ => RandomWord(rng)).ToArray());

void Report<T>(string name, T[] arr)
{
    var r = GnomeSorter.Sort(arr);
    Console.WriteLine($"{name,-10}{r.ElapsedMs,16:F3}{r.Comparisons,18:N0}{r.Swaps,18:N0}{(GnomeSorter.IsSorted(arr) ? "SI" : "NO"),5}");
}

int[] Generate(int n, string scenario, SortDirection dir)
{
    var a = new int[n];
    switch (scenario)
    {
        case "Aleatorio": for (int i = 0; i < n; i++) a[i] = rng.Next(); break;
        // "Ordenado" = ya en el orden pedido (mejor caso); "Invertido" = opuesto (peor caso)
        case "Ordenado":  for (int i = 0; i < n; i++) a[i] = dir == SortDirection.Ascending ? i : n - i; break;
        case "Invertido": for (int i = 0; i < n; i++) a[i] = dir == SortDirection.Ascending ? n - i : i; break;
    }
    return a;
}

static string RandomWord(Random r)
{
    int len = r.Next(3, 9);
    return string.Create(len, r, (span, rnd) => { for (int i = 0; i < span.Length; i++) span[i] = (char)('a' + rnd.Next(26)); });
}

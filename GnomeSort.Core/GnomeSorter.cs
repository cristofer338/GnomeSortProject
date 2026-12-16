using System.Diagnostics;

namespace GnomeSort.Core;

public enum SortDirection { Ascending, Descending }

/// <summary>Métricas de una ejecución del algoritmo.</summary>
public sealed record SortResult(long Comparisons, long Swaps, long ElapsedTicks)
{
    public double ElapsedMs => ElapsedTicks * 1000.0 / Stopwatch.Frequency;
}

public static class GnomeSorter
{
    /// <summary>
    /// Gnome Sort genérico (in-place, estable, iterativo).
    /// Funciona con cualquier T mediante Comparison&lt;T&gt; (por defecto usa IComparable&lt;T&gt;).
    /// </summary>
    public static SortResult Sort<T>(T[] array,
                                     SortDirection direction = SortDirection.Ascending,
                                     Comparison<T>? comparison = null)
    {
        ArgumentNullException.ThrowIfNull(array);
        comparison ??= DefaultComparison<T>();

        bool desc = direction == SortDirection.Descending;
        long comparisons = 0, swaps = 0;

        var sw = Stopwatch.StartNew();
        int pos = 0;
        while (pos < array.Length)
        {
            if (pos == 0) { pos++; continue; }       // inicio: avanzar sin comparar

            comparisons++;
            // ¿El par (pos-1, pos) ya está en el orden correcto? (<= conserva estabilidad)
            bool inOrder = desc
                ? comparison(array[pos], array[pos - 1]) <= 0
                : comparison(array[pos - 1], array[pos]) <= 0;

            if (inOrder)
            {
                pos++;                                // en orden: el gnomo avanza
            }
            else
            {
                (array[pos - 1], array[pos]) = (array[pos], array[pos - 1]); // intercambio
                swaps++;
                pos--;                                // el gnomo retrocede
            }
        }
        sw.Stop();
        return new SortResult(comparisons, swaps, sw.ElapsedTicks);
    }

    public static bool IsSorted<T>(T[] array, SortDirection direction = SortDirection.Ascending,
                                   Comparison<T>? comparison = null)
    {
        comparison ??= DefaultComparison<T>();
        for (int i = 1; i < array.Length; i++)
        {
            int c = comparison(array[i - 1], array[i]);
            if (direction == SortDirection.Ascending ? c > 0 : c < 0) return false;
        }
        return true;
    }

    // Strings: comparación ordinal (determinista, independiente de la cultura).
    private static Comparison<T> DefaultComparison<T>() =>
        typeof(T) == typeof(string)
            ? (Comparison<T>)(object)new Comparison<string>((a, b) => string.CompareOrdinal(a, b))
            : Comparer<T>.Default.Compare;
}

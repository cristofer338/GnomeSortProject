using System.Globalization;
using GnomeSort.Core;

namespace GnomeSort.WinForms;

public sealed class MainForm : Form
{
    private readonly ComboBox cmbType = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 90 };
    private readonly ComboBox cmbDir = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
    private readonly NumericUpDown numCount = new() { Minimum = 1, Maximum = 5000, Value = 20, Width = 70 };
    private readonly Button btnGenerate = new() { Text = "Generar aleatorio", AutoSize = true };
    private readonly Button btnLoad = new() { Text = "Cargar archivo...", AutoSize = true };
    private readonly Button btnSort = new() { Text = "ORDENAR", AutoSize = true, BackColor = Color.SteelBlue, ForeColor = Color.White };
    private readonly TextBox txtInput = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Font = new Font("Consolas", 11) };
    private readonly TextBox txtOutput = new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Font = new Font("Consolas", 11) };
    private readonly Label lblStats = new() { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 11, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
    private readonly Random rng = new();

    public MainForm()
    {
        Text = "Gnome Sort - Estructura de Datos | TecNM Campus Monclova";
        Size = new Size(1000, 650);
        StartPosition = FormStartPosition.CenterScreen;

        cmbType.Items.AddRange(["int", "double", "decimal", "char", "string"]);
        cmbType.SelectedIndex = 0;
        cmbDir.Items.AddRange(["Ascendente", "Descendente"]);
        cmbDir.SelectedIndex = 0;

        var top = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(6) };
        top.Controls.AddRange([
            new Label { Text = "Tipo:", AutoSize = true, Margin = new Padding(3, 8, 3, 0) }, cmbType,
            new Label { Text = "Orden:", AutoSize = true, Margin = new Padding(10, 8, 3, 0) }, cmbDir,
            new Label { Text = "Cantidad:", AutoSize = true, Margin = new Padding(10, 8, 3, 0) }, numCount,
            btnGenerate, btnLoad, btnSort ]);

        var heads = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        heads.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        heads.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        heads.Controls.Add(new Label { Text = "Lista ORIGINAL (separada por espacios/comas)", AutoSize = true }, 0, 0);
        heads.Controls.Add(new Label { Text = "Lista ORDENADA", AutoSize = true }, 1, 0);

        var lists = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        lists.Controls.Add(txtInput, 0, 0);
        lists.Controls.Add(txtOutput, 1, 0);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        root.Controls.Add(top, 0, 0);
        root.Controls.Add(heads, 0, 1);
        root.Controls.Add(lists, 0, 2);
        root.Controls.Add(lblStats, 0, 3);
        Controls.Add(root);

        btnGenerate.Click += (_, _) => Generate();
        btnLoad.Click += (_, _) => LoadFile();
        btnSort.Click += async (_, _) => await SortAsync();
        cmbType.SelectedIndexChanged += (_, _) => Generate();
        Generate();
    }

    private string Type => (string)cmbType.SelectedItem!;

    private void Generate()
    {
        int n = (int)numCount.Value;
        var items = Enumerable.Range(0, n).Select(_ => Type switch
        {
            "int" => rng.Next(0, 10000).ToString(),
            "double" => Math.Round(rng.NextDouble() * 1000, 2).ToString(CultureInfo.InvariantCulture),
            "decimal" => Math.Round(rng.NextDouble() * 1000, 2).ToString(CultureInfo.InvariantCulture),
            "char" => ((char)('a' + rng.Next(26))).ToString(),
            _ => string.Concat(Enumerable.Range(0, rng.Next(3, 9)).Select(_ => (char)('a' + rng.Next(26))))
        });
        txtInput.Text = string.Join(" ", items);
        txtOutput.Clear();
        lblStats.Text = "";
    }

    private void LoadFile()
    {
        using var dlg = new OpenFileDialog { Filter = "Texto|*.txt;*.csv|Todos|*.*" };
        if (dlg.ShowDialog() == DialogResult.OK) txtInput.Text = File.ReadAllText(dlg.FileName);
    }

    private async Task SortAsync()
    {
        var dir = cmbDir.SelectedIndex == 0 ? SortDirection.Ascending : SortDirection.Descending;
        string[] tokens = Type == "char"
            ? txtInput.Text.Where(c => !char.IsWhiteSpace(c) && c != ',' && c != ';').Select(c => c.ToString()).ToArray()
            : txtInput.Text.Split([' ', ',', ';', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries);

        if (tokens.Length == 0) { MessageBox.Show("Ingresa o genera datos primero."); return; }

        try
        {
            btnSort.Enabled = false;
            var (r, output) = Type switch
            {
                "int" => await RunAsync(tokens, s => int.Parse(s, CultureInfo.InvariantCulture), dir),
                "double" => await RunAsync(tokens, s => double.Parse(s, CultureInfo.InvariantCulture), dir),
                "decimal" => await RunAsync(tokens, s => decimal.Parse(s, CultureInfo.InvariantCulture), dir),
                "char" => await RunAsync(tokens, s => s[0], dir),
                _ => await RunAsync(tokens, s => s, dir)
            };
            txtOutput.Text = string.Join(" ", output);
            lblStats.Text = $"  N={tokens.Length:N0}  |  Comparaciones: {r.Comparisons:N0}  |  Intercambios: {r.Swaps:N0}  |  Tiempo: {r.ElapsedMs:F4} ms ({r.ElapsedTicks:N0} ticks)";
        }
        catch (FormatException)
        {
            MessageBox.Show($"Hay valores que no son válidos para el tipo {Type}.", "Error de formato");
        }
        finally { btnSort.Enabled = true; }
    }

    private static async Task<(SortResult, string[])> RunAsync<T>(string[] tokens, Func<string, T> parse, SortDirection dir)
    {
        T[] arr = tokens.Select(parse).ToArray();
        var result = await Task.Run(() => GnomeSorter.Sort(arr, dir));
        return (result, arr.Select(x => Convert.ToString(x, CultureInfo.InvariantCulture)!).ToArray());
    }
}

using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ClosedXML.Excel;
using Microsoft.Win32;

namespace SimplexCalculator
{
    public partial class MainWindow : Window
    {
        private int _numVars = 3;
        private int _numCons = 3;

        private TextBox[,] _aBoxes;
        private ComboBox[] _signBoxes;
        private TextBox[] _bBoxes;
        private TextBox[] _cBoxes;
        private TextBox _freeCBox;
        private ComboBox _extrBox;

        private double[] _lastSolutionX;
        private double? _lastSolutionF;

        public MainWindow()
        {
            InitializeComponent();
            for (int i = 1; i <= 10; i++)
            {
                CbVars.Items.Add(i);
                CbConstraints.Items.Add(i);
            }
            CbVars.SelectedItem = 3;
            CbConstraints.SelectedItem = 3;
            BuildTables(3, 3);
        }

        private void BtnBuild_Click(object sender, RoutedEventArgs e)
        {
            int v = (int)CbVars.SelectedItem;
            int c = (int)CbConstraints.SelectedItem;
            BuildTables(v, c);
        }

        private void BuildTables(int numVars, int numCons)
        {
            _numVars = numVars;
            _numCons = numCons;
            _lastSolutionX = null;
            _lastSolutionF = null;
            ResultBorder.Visibility = Visibility.Collapsed;

            ConstraintsGrid.Children.Clear();
            ConstraintsGrid.RowDefinitions.Clear();
            ConstraintsGrid.ColumnDefinitions.Clear();

            for (int j = 0; j < numVars; j++)
                ConstraintsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(75) });
            ConstraintsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(55) });
            ConstraintsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(85) });

            for (int i = 0; i <= numCons; i++)
                ConstraintsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            for (int j = 0; j < numVars; j++)
            {
                var lbl = new TextBlock
                {
                    Text = $"x{j + 1}",
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 4)
                };
                Grid.SetRow(lbl, 0);
                Grid.SetColumn(lbl, j);
                ConstraintsGrid.Children.Add(lbl);
            }

            var bHdr = new TextBlock
            {
                Text = "B",
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 4)
            };
            Grid.SetRow(bHdr, 0);
            Grid.SetColumn(bHdr, numVars + 1);
            ConstraintsGrid.Children.Add(bHdr);

            _aBoxes = new TextBox[numCons, numVars];
            _signBoxes = new ComboBox[numCons];
            _bBoxes = new TextBox[numCons];

            for (int i = 0; i < numCons; i++)
            {
                for (int j = 0; j < numVars; j++)
                {
                    var tb = CreateNumBox();
                    Grid.SetRow(tb, i + 1);
                    Grid.SetColumn(tb, j);
                    ConstraintsGrid.Children.Add(tb);
                    _aBoxes[i, j] = tb;
                }

                var cbSign = new ComboBox
                {
                    Height = 32,
                    Margin = new Thickness(2),
                    HorizontalContentAlignment = HorizontalAlignment.Center,
                    VerticalContentAlignment = VerticalAlignment.Center
                };
                cbSign.Items.Add("≤");
                cbSign.Items.Add("≥");
                cbSign.Items.Add("=");
                cbSign.SelectedIndex = 0;
                Grid.SetRow(cbSign, i + 1);
                Grid.SetColumn(cbSign, numVars);
                ConstraintsGrid.Children.Add(cbSign);
                _signBoxes[i] = cbSign;

                var tbB = CreateNumBox();
                Grid.SetRow(tbB, i + 1);
                Grid.SetColumn(tbB, numVars + 1);
                ConstraintsGrid.Children.Add(tbB);
                _bBoxes[i] = tbB;
            }

            ObjectiveGrid.Children.Clear();
            ObjectiveGrid.RowDefinitions.Clear();
            ObjectiveGrid.ColumnDefinitions.Clear();

            for (int j = 0; j < numVars; j++)
                ObjectiveGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(75) });
            ObjectiveGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(75) });
            ObjectiveGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(75) });

            ObjectiveGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            ObjectiveGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            _cBoxes = new TextBox[numVars];
            for (int j = 0; j < numVars; j++)
            {
                var lbl = new TextBlock
                {
                    Text = $"x{j + 1}",
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 4)
                };
                Grid.SetRow(lbl, 0);
                Grid.SetColumn(lbl, j);
                ObjectiveGrid.Children.Add(lbl);

                var tb = CreateNumBox();
                Grid.SetRow(tb, 1);
                Grid.SetColumn(tb, j);
                ObjectiveGrid.Children.Add(tb);
                _cBoxes[j] = tb;
            }

            var lblC = new TextBlock { Text = "C", HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 4) };
            Grid.SetRow(lblC, 0);
            Grid.SetColumn(lblC, numVars);
            ObjectiveGrid.Children.Add(lblC);

            _freeCBox = CreateNumBox();
            Grid.SetRow(_freeCBox, 1);
            Grid.SetColumn(_freeCBox, numVars);
            ObjectiveGrid.Children.Add(_freeCBox);

            var lblExtr = new TextBlock { Text = "extr", HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 4) };
            Grid.SetRow(lblExtr, 0);
            Grid.SetColumn(lblExtr, numVars + 1);
            ObjectiveGrid.Children.Add(lblExtr);

            _extrBox = new ComboBox
            {
                Height = 32,
                Margin = new Thickness(2),
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _extrBox.Items.Add("max");
            _extrBox.Items.Add("min");
            _extrBox.SelectedIndex = 0;
            Grid.SetRow(_extrBox, 1);
            Grid.SetColumn(_extrBox, numVars + 1);
            ObjectiveGrid.Children.Add(_extrBox);

            MatrixPanel.Visibility = Visibility.Visible;
        }

        private TextBox CreateNumBox()
        {
            return new TextBox
            {
                Text = "0",
                Height = 32,
                Margin = new Thickness(2),
                FontSize = 14,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                BorderBrush = new SolidColorBrush(Color.FromRgb(160, 160, 160))
            };
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            if (_aBoxes == null) return;
            for (int i = 0; i < _numCons; i++)
            {
                for (int j = 0; j < _numVars; j++)
                    _aBoxes[i, j].Text = "0";
                _signBoxes[i].SelectedIndex = 0;
                _bBoxes[i].Text = "0";
            }
            for (int j = 0; j < _numVars; j++)
                _cBoxes[j].Text = "0";
            _freeCBox.Text = "0";
            _extrBox.SelectedIndex = 0;

            _lastSolutionX = null;
            _lastSolutionF = null;
            ResultBorder.Visibility = Visibility.Collapsed;
        }

        private double ParseDouble(string text)
        {
            text = text.Trim().Replace(',', '.');
            if (string.IsNullOrEmpty(text)) return 0;
            if (!double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out double val))
                throw new FormatException($"Некорректное число: '{text}'");
            return val;
        }

        private void BtnSolve_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                double[,] A = new double[_numCons, _numVars];
                double[] B = new double[_numCons];
                string[] signs = new string[_numCons];
                double[] C = new double[_numVars];

                for (int i = 0; i < _numCons; i++)
                {
                    for (int j = 0; j < _numVars; j++)
                        A[i, j] = ParseDouble(_aBoxes[i, j].Text);
                    signs[i] = _signBoxes[i].SelectedItem.ToString();
                    B[i] = ParseDouble(_bBoxes[i].Text);
                }

                for (int j = 0; j < _numVars; j++)
                    C[j] = ParseDouble(_cBoxes[j].Text);

                double freeC = ParseDouble(_freeCBox.Text);
                bool isMax = _extrBox.SelectedItem.ToString() == "max";

                var result = SimplexSolver.Solve(C, freeC, A, signs, B, isMax);

                if (!result.IsOptimal)
                {
                    MessageBox.Show(result.Message, "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    ResultBorder.Visibility = Visibility.Collapsed;
                    return;
                }
                _lastSolutionX = result.Variables;
                _lastSolutionF = result.ObjectiveValue;
                var varsFormatted = result.Variables
                .Select((val, idx) => $"x{idx + 1} = {Math.Round(val, 4)}");
                TxtResultVars.Text = "Оптимальный план:   " + string.Join(";   ", varsFormatted);
                TxtResultObj.Text = $"Целевая функция F(x) ({(isMax ? "max" : "min")}) = {Math.Round(result.ObjectiveValue, 4)}";
                ResultBorder.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при расчете: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void BtnImportExcel_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Файлы Excel (*.xlsx;*.xls;*.xlsm;*.csv)|*.xlsx;*.xls;*.xlsm;*.csv|Все файлы (*.*)|*.*",
                Title = "Выберите файл Excel с условиями задачи"
            };

            if (dlg.ShowDialog() != true) return;
            try
            {
                using (var wb = new XLWorkbook(dlg.FileName))
                {
                    var ws = wb.Worksheet(1);
                    int varsCount = 0;
                    while (varsCount < 10)
                    {
                        string header = ws.Cell(2, 2 + varsCount).GetString().Trim();
                        if (string.IsNullOrEmpty(header)) break;
                        varsCount++;
                    }
                    if (varsCount == 0)
                        throw new Exception("Не найдены заголовки переменных (x1, x2...) во 2-й строке.");
                    int consCount = 0;
                    while (consCount < 10)
                    {
                        var cellVal = ws.Cell(6 + consCount, 2);
                        var cellRes = ws.Cell(6 + consCount, 2 + varsCount + 1);
                        if (cellVal.IsEmpty() && cellRes.IsEmpty()) break;
                        consCount++;
                    }
                    if (consCount == 0)
                        throw new Exception("Не найдены строки ограничений начиная с 6-й строки.");
                    CbVars.SelectedItem = varsCount;
                    CbConstraints.SelectedItem = consCount;
                    BuildTables(varsCount, consCount);
                    for (int j = 0; j < varsCount; j++)
                        _cBoxes[j].Text = ws.Cell(4, 2 + j).GetDouble().ToString(CultureInfo.InvariantCulture);
                    var freeCell = ws.Cell(5, 2 + varsCount);
                    _freeCBox.Text = freeCell.TryGetValue(out double fVal)
                    ? fVal.ToString(CultureInfo.InvariantCulture)
                    : "0";
                    for (int i = 0; i < consCount; i++)
                    {
                        for (int j = 0; j < varsCount; j++)
                            _aBoxes[i, j].Text = ws.Cell(6 + i, 2 + j).GetDouble().ToString(CultureInfo.InvariantCulture);
                        _bBoxes[i].Text = ws.Cell(6 + i, 2 + varsCount + 1).GetDouble().ToString(CultureInfo.InvariantCulture);
                        _signBoxes[i].SelectedIndex = 0;
                    }
                }
                MessageBox.Show("Данные успешно загружены из Excel!", "Импорт", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка импорта Excel: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void BtnExportExcel_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "Файлы Excel (.xlsx)|.xlsx",
                FileName = "Simplex_Result.xlsx"
            };
            if (dlg.ShowDialog() != true) return;
            try
            {
                using (var wb = new XLWorkbook())
                {
                    var ws = wb.Worksheets.Add("Решение");
                    int sumCol = 2 + _numVars;
                    int resCol = 2 + _numVars + 1;
                    ws.Cell(1, 2).Value = "Переменные";
                    for (int j = 0; j < _numVars; j++)
                    {
                        ws.Cell(2, 2 + j).Value = $"x{j + 1}";
                        ws.Cell(3, 2 + j).Value = _lastSolutionX != null ? Math.Round(_lastSolutionX[j], 4) : 0;
                    }
                    ws.Cell(4, 1).Value = "Целевая функция";
                    for (int j = 0; j < _numVars; j++)
                        ws.Cell(4, 2 + j).Value = ParseDouble(_cBoxes[j].Text);
                    double freeC = ParseDouble(_freeCBox.Text);
                    ws.Cell(5, sumCol).Value = freeC;
                    ws.Cell(5, resCol).Value = "Ресурсы";
                    string startColLetter = ws.Column(2).ColumnLetter();
                    string endColLetter = ws.Column(1 + _numVars).ColumnLetter();
                    string sumColLetter = ws.Column(sumCol).ColumnLetter();
                    ws.Cell(4, sumCol).FormulaA1 = $"=SUMPRODUCT({startColLetter}3:{endColLetter}3,{startColLetter}4:{endColLetter}4)+{sumColLetter}5";
                    ws.Cell(6, 1).Value = "Ограничения";
                    for (int i = 0; i < _numCons; i++)
                    {
                        int row = 6 + i;
                        for (int j = 0; j < _numVars; j++)
                            ws.Cell(row, 2 + j).Value = ParseDouble(_aBoxes[i, j].Text);
                        ws.Cell(row, sumCol).FormulaA1 = $"=SUMPRODUCT(${startColLetter}$3:${endColLetter}$3,{startColLetter}{row}:{endColLetter}{row})";
                        ws.Cell(row, resCol).Value = ParseDouble(_bBoxes[i].Text);
                    }
                    ws.Columns().AdjustToContents();
                    wb.SaveAs(dlg.FileName);
                }
                MessageBox.Show("Файл успешно сохранен!", "Экспорт", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка экспорта Excel: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
using System;
using System.Collections.Generic;

namespace SimplexCalculator
{
    public class SimplexResult
    {
        public bool IsOptimal { get; set; }
        public string Message { get; set; } = string.Empty;
        public double[] Variables { get; set; } = Array.Empty<double>();
        public double ObjectiveValue { get; set; }
    }

    public static class SimplexSolver
    {
        private const double BigM = 1e7;
        private const double Eps = 1e-7;

        public static SimplexResult Solve(
            double[] cInput,
            double freeC,
            double[,] aInput,
            string[] signsInput,
            double[] bInput,
            bool isMax)
        {
            int n = cInput.Length;
            int m = bInput.Length;

            double[,] A = new double[m, n];
            double[] B = new double[m];
            string[] signs = new string[m];

            for (int i = 0; i < m; i++)
            {
                double mult = bInput[i] < 0 ? -1.0 : 1.0;
                B[i] = bInput[i] * mult;
                for (int j = 0; j < n; j++)
                    A[i, j] = aInput[i, j] * mult;

                if (mult < 0)
                    signs[i] = signsInput[i] == "≤" ? "≥" : (signsInput[i] == "≥" ? "≤" : "=");
                else
                    signs[i] = signsInput[i];
            }

            int extraVars = 0;
            foreach (var s in signs)
            {
                if (s == "≤" || s == "=") extraVars += 1;
                else if (s == "≥") extraVars += 2;
            }

            int totalVars = n + extraVars;
            double[,] table = new double[m + 1, totalVars + 1];
            double[] objCoeffs = new double[totalVars];
            int[] basis = new int[m];
            var artificialIndices = new HashSet<int>();

            for (int j = 0; j < n; j++)
                objCoeffs[j] = isMax ? cInput[j] : -cInput[j];

            int colPtr = n;
            for (int i = 0; i < m; i++)
            {
                for (int j = 0; j < n; j++)
                    table[i, j] = A[i, j];
                table[i, totalVars] = B[i];

                if (signs[i] == "≤")
                {
                    table[i, colPtr] = 1.0;
                    basis[i] = colPtr;
                    colPtr++;
                }
                else if (signs[i] == "=")
                {
                    table[i, colPtr] = 1.0;
                    objCoeffs[colPtr] = -BigM;
                    basis[i] = colPtr;
                    artificialIndices.Add(colPtr);
                    colPtr++;
                }
                else if (signs[i] == "≥")
                {
                    table[i, colPtr] = -1.0; 
                    colPtr++;
                    table[i, colPtr] = 1.0;  
                    objCoeffs[colPtr] = -BigM;
                    basis[i] = colPtr;
                    artificialIndices.Add(colPtr);
                    colPtr++;
                }
            }

            for (int j = 0; j <= totalVars; j++)
            {
                double sum = 0;
                for (int i = 0; i < m; i++)
                    sum += objCoeffs[basis[i]] * table[i, j];

                double cj = j < totalVars ? objCoeffs[j] : 0;
                table[m, j] = sum - cj;
            }

            int maxIter = 1000;
            while (maxIter-- > 0)
            {
                int pivotCol = -1;
                double minVal = -Eps;
                for (int j = 0; j < totalVars; j++)
                {
                    if (table[m, j] < minVal)
                    {
                        minVal = table[m, j];
                        pivotCol = j;
                    }
                }

                if (pivotCol == -1)
                    break;

                int pivotRow = -1;
                double minRatio = double.PositiveInfinity;
                for (int i = 0; i < m; i++)
                {
                    if (table[i, pivotCol] > Eps)
                    {
                        double ratio = table[i, totalVars] / table[i, pivotCol];
                        if (ratio < minRatio - Eps)
                        {
                            minRatio = ratio;
                            pivotRow = i;
                        }
                    }
                }

                if (pivotRow == -1)
                {
                    return new SimplexResult
                    {
                        IsOptimal = false,
                        Message = "Целевая функция не ограничена. Оптимального решения не существует."
                    };
                }

                double pivotElem = table[pivotRow, pivotCol];
                basis[pivotRow] = pivotCol;

                for (int j = 0; j <= totalVars; j++)
                    table[pivotRow, j] /= pivotElem;

                for (int i = 0; i <= m; i++)
                {
                    if (i == pivotRow) continue;
                    double factor = table[i, pivotCol];
                    for (int j = 0; j <= totalVars; j++)
                        table[i, j] -= factor * table[pivotRow, j];
                }
            }

            for (int i = 0; i < m; i++)
            {
                if (artificialIndices.Contains(basis[i]) && table[i, totalVars] > Eps)
                {
                    return new SimplexResult
                    {
                        IsOptimal = false,
                        Message = "Система ограничений несовместна (решений нет)."
                    };
                }
            }

            double[] xResult = new double[n];
            for (int i = 0; i < m; i++)
            {
                if (basis[i] < n)
                    xResult[basis[i]] = table[i, totalVars];
            }

            double optVal = isMax ? table[m, totalVars] : -table[m, totalVars];
            optVal += freeC;

            return new SimplexResult
            {
                IsOptimal = true,
                Variables = xResult,
                ObjectiveValue = optVal
            };
        }
    }
}
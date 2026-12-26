#if NETFRAMEWORK
global using System;
global using System.Collections.Generic;
global using System.Drawing;
global using System.IO;
global using System.Linq;
global using System.Threading.Tasks;
global using System.Windows.Forms;

namespace LiteCross;

/// <summary>
/// В .NET Framework нет Math.Clamp — добавляем совместимый враппер.
/// Внутри namespace LiteCross имя Math ссылается на этот класс,
/// а вызовы Max/Min/Round и т.д. переадресуются в System.Math.
/// </summary>
internal static class Math
{
    public static int Clamp(int value, int min, int max) => value < min ? min : (value > max ? max : value);
    public static float Clamp(float value, float min, float max) => value < min ? min : (value > max ? max : value);
    public static double Clamp(double value, double min, double max) => value < min ? min : (value > max ? max : value);

    public static int Max(int a, int b) => global::System.Math.Max(a, b);
    public static float Max(float a, float b) => global::System.Math.Max(a, b);
    public static double Max(double a, double b) => global::System.Math.Max(a, b);

    public static int Min(int a, int b) => global::System.Math.Min(a, b);
    public static float Min(float a, float b) => global::System.Math.Min(a, b);
    public static double Min(double a, double b) => global::System.Math.Min(a, b);

    public static int Abs(int a) => global::System.Math.Abs(a);
    public static float Abs(float a) => global::System.Math.Abs(a);
    public static double Abs(double a) => global::System.Math.Abs(a);

    public static double Pow(double x, double y) => global::System.Math.Pow(x, y);
    public static double Round(double x) => global::System.Math.Round(x);
    public static double Round(double x, int digits) => global::System.Math.Round(x, digits);
    public static double Round(double x, MidpointRounding mode) => global::System.Math.Round(x, mode);
    public static double Ceiling(double x) => global::System.Math.Ceiling(x);
    public static float Ceiling(float x) => (float)global::System.Math.Ceiling(x);
    public static double Floor(double x) => global::System.Math.Floor(x);
    public static float Floor(float x) => (float)global::System.Math.Floor(x);
    public static int Sign(int x) => global::System.Math.Sign(x);
    public static int Sign(float x) => global::System.Math.Sign(x);
    public static int Sign(double x) => global::System.Math.Sign(x);
    public static double Sqrt(double x) => global::System.Math.Sqrt(x);
    public static double Cos(double x) => global::System.Math.Cos(x);
    public static double Sin(double x) => global::System.Math.Sin(x);
    public static double Atan2(double y, double x) => global::System.Math.Atan2(y, x);
    public const double PI = global::System.Math.PI;
}
#endif

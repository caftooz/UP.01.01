using System;
using WSUniversalLib;

internal static class Program
{
    private static void Main()
    {
        var calc = new Calculation();
        Check("Пример задания", 5552, calc.GetQuantityForOrder(3, 1, 15, 200f, 10f));
        Check("Категория 1, поставщик 1", 116, calc.GetQuantityForOrder(1, 1, 1, 100f, 0f));
        Check("Категория 2, поставщик 2", 141, calc.GetQuantityForOrder(2, 2, 1, 100f, 0f));
        Check("Категория 3, поставщик 2", 206, calc.GetQuantityForOrder(3, 2, 1, 100f, 0f));
        Check("Дробная цена", 12, calc.GetQuantityForOrder(1, 2, 1, 9.99f, 0f));
        Check("Скидка 100%", 0, calc.GetQuantityForOrder(1, 1, 1, 99f, 100f));
        Check("Некорректная категория", -1, calc.GetQuantityForOrder(4, 1, 1, 100f, 0f));
        Check("Некорректный поставщик", -1, calc.GetQuantityForOrder(1, 0, 1, 100f, 0f));
        Check("Нулевое количество", -1, calc.GetQuantityForOrder(1, 1, 0, 100f, 0f));
        Check("Отрицательное количество", -1, calc.GetQuantityForOrder(1, 1, -1, 100f, 0f));
        Check("Нулевая цена", -1, calc.GetQuantityForOrder(1, 1, 1, 0f, 0f));
        Check("Отрицательная цена", -1, calc.GetQuantityForOrder(1, 1, 1, -1f, 0f));
        Check("Отрицательная скидка", -1, calc.GetQuantityForOrder(1, 1, 1, 100f, -1f));
        Check("Скидка свыше 100%", -1, calc.GetQuantityForOrder(1, 1, 1, 100f, 101f));
        Check("NaN", -1, calc.GetQuantityForOrder(1, 1, 1, float.NaN, 0f));
        Check("Бесконечность", -1, calc.GetQuantityForOrder(1, 1, 1, 100f, float.PositiveInfinity));
        Check("Переполнение", -1, calc.GetQuantityForOrder(3, 1, int.MaxValue, float.MaxValue, 0f));
        Console.WriteLine("Все проверки пройдены.");
    }

    private static void Check(string title, int expected, int actual)
    {
        if (expected != actual)
            throw new Exception(title + ": ожидалось " + expected + ", получено " + actual);
        Console.WriteLine(title + ": OK");
    }
}

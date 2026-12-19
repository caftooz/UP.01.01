using System;

namespace WSUniversalLib
{
    public class Calculation
    {
        /// <summary>
        /// Возвращает количество условных единиц закупки, округлённое вверх.
        /// Скидка передаётся в процентах: 10 означает 10%.
        /// </summary>
        public int GetQuantityForOrder(int categoryId, int supplierId, int count, float price, float discount)
        {
            decimal categoryCoefficient;
            switch (categoryId)
            {
                case 1: categoryCoefficient = 1.15m; break;
                case 2: categoryCoefficient = 1.4m; break;
                case 3: categoryCoefficient = 2.05m; break;
                default: return -1;
            }

            decimal loss;
            switch (supplierId)
            {
                case 1: loss = 0.003m; break;
                case 2: loss = 0.0012m; break;
                default: return -1;
            }

            if (count <= 0 || price <= 0 || float.IsNaN(price) || float.IsInfinity(price) ||
                discount < 0 || discount > 100 || float.IsNaN(discount) || float.IsInfinity(discount))
                return -1;

            try
            {
                if (discount == 100)
                    return 0;
                decimal baseQuantity = count * (decimal)price * (1m - (decimal)discount / 100m) * categoryCoefficient;
                // Страховой запас учитывается делением на долю товара без транспортных потерь.
                decimal quantity = Math.Ceiling(baseQuantity / (1m - loss));
                if (quantity > int.MaxValue)
                    return -1;
                // Очень малые положительные float могут округлиться к нулю при преобразовании в decimal.
                return quantity == 0 ? 1 : (int)quantity;
            }
            catch (OverflowException)
            {
                return -1;
            }
        }
    }
}

using System;

namespace PurchaseLibrary
{
    public static class PurchaseCalculator
    {
        public static decimal DiscountedPrice(decimal price, decimal discount)
        {
            if (price < 0 || discount < 0 || discount > 100)
            {
                throw new ArgumentOutOfRangeException("price/discount");
            }
            return Math.Round(price * (100 - discount) / 100, 2, MidpointRounding.AwayFromZero);
        }

        public static int CalculateOrderVolume(int required, decimal defectPercent)
        {
            if (required <= 0 || defectPercent < 0 || defectPercent >= 100)
            {
                return -1;
            }
            decimal count = Math.Ceiling(required / (1 - defectPercent / 100));
            return count > int.MaxValue ? -1 : (int)count;
        }

        public static decimal CalculatePurchaseCost(int required, decimal price, decimal discount, decimal defectPercent)
        {
            int volume = CalculateOrderVolume(required, defectPercent);
            if (volume < 0 || price < 0 || discount < 0 || discount > 100)
            {
                return -1;
            }
            return volume * DiscountedPrice(price, discount);
        }
    }
}

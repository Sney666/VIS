using System;

namespace RezervaceMistnosti
{
    public abstract class DiscountPolicy
    {
        public abstract Money ApplyDiscount(Money originalPrice);
    }

    public class NoDiscount : DiscountPolicy
    {
        public override Money ApplyDiscount(Money originalPrice)
        {
            return originalPrice;
        }
    }

    public class PercentageDiscount : DiscountPolicy
    {
        public decimal Percentage { get; }

        public PercentageDiscount(decimal percentage)
        {
            if (percentage < 0 || percentage > 100)
                throw new ArgumentException("Procento slevy musí být v rozmezí 0 až 100.");

            Percentage = percentage;
        }

        public override Money ApplyDiscount(Money originalPrice)
        {
            decimal multiplier = (100m - Percentage) / 100m;
            return originalPrice.Multiply(multiplier);
        }
    }
}
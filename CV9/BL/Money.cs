using System;

namespace RezervaceMistnosti
{
    public sealed class Money : IEquatable<Money>
    {
        public decimal Amount { get; }
        public string Currency { get; }

        public Money(decimal amount, string currency = "CZK")
        {
            if (amount < 0)
                throw new ArgumentException("Peněžní částka nesmí být záporná.");
            if (string.IsNullOrWhiteSpace(currency))
                throw new ArgumentException("Měna musí být platně uvedena.");

            Amount = Math.Round(amount, 2);
            Currency = currency.ToUpperInvariant();
        }

        public Money Add(Money other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            if (Currency != other.Currency)
                throw new InvalidOperationException("Nelze sčítat částky v různých měnách.");

            return new Money(Amount + other.Amount, Currency);
        }

        public Money Multiply(decimal factor)
        {
            if (factor < 0)
                throw new ArgumentException("Násobitel nesmí být záporný.");

            return new Money(Amount * factor, Currency);
        }

        public bool Equals(Money? other)
        {
            if (ReferenceEquals(null, other)) return false;
            if (ReferenceEquals(this, other)) return true;
            return Amount == other.Amount && Currency == other.Currency;
        }

        public override bool Equals(object? obj) => Equals(obj as Money);

        public override int GetHashCode() => HashCode.Combine(Amount, Currency);

        public static bool operator ==(Money left, Money right) => Equals(left, right);
        public static bool operator !=(Money left, Money right) => !Equals(left, right);

        public override string ToString() => $"{Amount:0.00} {Currency}";
    }
}
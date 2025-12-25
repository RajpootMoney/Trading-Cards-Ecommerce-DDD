using TradingCardCommerce.Domain.Common;

namespace TradingCardCommerce.Domain.ValueObjects;

/// <summary>
/// Card Condition Value Object - represents the condition/quality of a trading card.
/// This is a Value Object because condition is defined by its attributes (grade, description)
/// and doesn't have its own identity.
/// </summary>
public class CardCondition : ValueObject
{
    /// <summary>
    /// Condition grade (e.g., "Mint", "Near Mint", "Excellent", "Good", "Poor").
    /// </summary>
    public string Grade { get; private set; }

    /// <summary>
    /// Description of the condition.
    /// </summary>
    public string Description { get; private set; }

    private CardCondition(string grade, string description)
    {
        if (string.IsNullOrWhiteSpace(grade))
            throw new ArgumentException("Grade cannot be empty", nameof(grade));

        Grade = grade;
        Description = description ?? string.Empty;
    }

    /// <summary>
    /// Factory method to create a CardCondition.
    /// </summary>
    public static CardCondition Create(string grade, string description = "")
    {
        return new CardCondition(grade, description);
    }

    /// <summary>
    /// Predefined condition values following industry standards.
    /// These are common conditions for trading cards.
    /// </summary>
    public static class StandardConditions
    {
        public static CardCondition Mint => Create("Mint", "Perfect condition, no flaws");
        public static CardCondition NearMint => Create("Near Mint", "Near perfect, minor wear");
        public static CardCondition Excellent => Create("Excellent", "Excellent condition, slight wear");
        public static CardCondition Good => Create("Good", "Good condition, visible wear");
        public static CardCondition Poor => Create("Poor", "Poor condition, significant wear");
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Grade;
        yield return Description;
    }

    public override string ToString()
    {
        return Grade;
    }
}


using System.ComponentModel.DataAnnotations;

namespace EDI_Integration_Prototype.Attributes
{
    public class ValidTierAttribute : ValidationAttribute
    {
        private static readonly string[] ValidTiers = { "EE", "EE+Spouse", "EE+Children", "EE+Family"};

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is string tier)
            {
                if (ValidTiers.Contains(tier))
                    return ValidationResult.Success;

                return new ValidationResult($"Invalid Tier. Allowed values: {string.Join(", ", ValidTiers)}");
            }

            return new ValidationResult("Tier must be a string.");
        }
    }
}

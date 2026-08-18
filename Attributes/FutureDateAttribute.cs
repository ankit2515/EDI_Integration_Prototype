//gives access to ValidationAttribute and ValidationResult, which are the building blocks for custom validation in ASP.NET Core models
using System.ComponentModel.DataAnnotations;

namespace EDI_Integration_Prototype.Attributes
{
    //inherits from ValidationAttribute, meaning it can be applied to model properties (like DateTime EffectiveDate) and will run validation logic automatically during model binding
    public class FutureDateAttribute :ValidationAttribute
    {
        //Overrides the IsValid method, which is the core validation hook
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            //object?.value :-- the actual property value being validated (eg. the date entered by user
            //validationContext :-- provide context about the object that is being validated (like the containing model i.e. DateTime EffectiveDate in model)
            
            if (value is DateTime date) //checks if incoming value is a 'DateTime'
            {
                if(date.Date < DateTime.UtcNow.Date)
                {
                    return new ValidationResult("Effective date must be today or a future date.");
                }
                return ValidationResult.Success;
            }
            return new ValidationResult("Invalid date format.");
        }
    }
}

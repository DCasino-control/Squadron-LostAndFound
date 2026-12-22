namespace LostAndFound.Models
{
    /// <summary>Shared input rules used by every model class.</summary>
    internal static class Validation
    {
        /// <summary>Trims the text and makes sure it is not empty or too long.</summary>
        public static string Text(string value, string fieldName, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new BusinessRuleException(fieldName + " is required.", fieldName);

            string trimmed = value.Trim();
            if (trimmed.Length > maxLength)
                throw new BusinessRuleException(
                    fieldName + " must not be longer than " + maxLength + " characters.", fieldName);

            return trimmed;
        }
    }
}

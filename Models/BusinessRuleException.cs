using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LostAndFound.Models
{
    /// <summary>
    /// Thrown when input or an operation breaks a rule of the system
    /// (empty required field, claim not verified, item already returned, ...).
    /// The UI shows its message to the user as a friendly warning and uses
    /// FieldName to put the cursor back on the field that caused it.
    /// </summary>
    public class BusinessRuleException : Exception
    {
        public BusinessRuleException(string message) : this(message, null) { }

        public BusinessRuleException(string message, string fieldName) : base(message)
        {
            FieldName = fieldName;
        }

        /// <summary>The field that broke the rule, or null when it is not about one field.</summary>
        public string FieldName { get; private set; }
    }
}
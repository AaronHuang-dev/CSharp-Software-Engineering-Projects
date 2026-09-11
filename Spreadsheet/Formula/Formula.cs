// <summary>
//   <para>
//     This code is provided to start your assignment.  It was written
//     by Profs Joe, Danny, Jim, and Travis.  You should keep this attribution
//     at the top of your code where you have your header comment, along
//     with any other required information.
//   </para>
//   <para>
//     You should remove/add/adjust comments in your file as appropriate
//     to represent your work and any changes you make.
//   </para>
// </summary>
// <authors> Wei an Huang </authors>
// <date> 2026-09-09 </date>

namespace Formula;

using System.Globalization;
using System.Text.RegularExpressions;

/// <summary>
///   <para>
///     This class represents formulas written in standard infix notation using standard precedence
///     rules.  The allowed symbols are non-negative numbers written using double-precision
///     floating-point syntax; variables that consist of one or more letters followed by
///     one or more numbers; parentheses; and the four operator symbols +, -, *, and /.
///   </para>
///   <para>
///     Spaces are significant only insofar that they delimit tokens.  For example, "xy" is
///     a single variable, "x y" consists of two variables "x" and y; "x23" is a single variable;
///     and "x 23" consists of a variable "x" and a number "23".  Otherwise, spaces are to be removed.
///   </para>
///   <para>
///     For Assignment Two, you are to implement the following functionality:
///   </para>
///   <list type="bullet">
///     <item>
///        Formula Constructor which checks the syntax of a formula.
///     </item>
///     <item>
///        Get Variables
///     </item>
///     <item>
///        ToString
///     </item>
///   </list>
/// </summary>
public class Formula
{
    /// <summary>
    ///   All variables are letters followed by numbers.  This pattern
    ///   represents valid variable name strings.
    /// </summary>
    private const string VariableRegExPattern = @"[a-zA-Z]+\d+";

    /// <summary>
    ///   The canonical (normalized) string form of this formula, computed once in the
    ///   constructor so that <see cref="ToString"/> can run in O(1) time.
    /// </summary>
    private readonly string canonicalForm;

    /// <summary>
    ///   The set of normalized (uppercase) variable names referenced by this formula,
    ///   computed once in the constructor so that <see cref="GetVariables"/> does not
    ///   need to re-tokenize the formula.
    /// </summary>
    private readonly HashSet<string> variables = new();

    static void Main(string[] args)
    {
        
    }
    
    /// <summary>
    ///   Initializes a new instance of the <see cref="Formula"/> class.
    ///   <para>
    ///     Creates a Formula from a string that consists of an infix expression written as
    ///     described in the class comment.  If the expression is syntactically incorrect,
    ///     throws a FormulaFormatException with an explanatory Message.  See the assignment
    ///     specifications for the syntax rules you are to implement.
    ///   </para>
    ///   <para>
    ///     Non-Exhaustive Example Errors:
    ///   </para>
    ///   <list type="bullet">
    ///     <item>
    ///        Invalid variable name, e.g., x, x1x  (Note: x1 is valid, but would be normalized to X1)
    ///     </item>
    ///     <item>
    ///        Empty formula, e.g., string.Empty
    ///     </item>
    ///     <item>
    ///        Mismatched Parentheses, e.g., "(("
    ///     </item>
    ///     <item>
    ///        Invalid Following Rule, e.g., "2x+5"
    ///     </item>
    ///   </list>
    /// </summary>
    /// <param name="formula"> The string representation of the formula to be created.</param>
    public Formula( string formula )
    {
        List<string> tokens = GetTokens( formula );

        // --- One Token Rule ---
        // There must be at least one token.
        if ( tokens.Count == 0 )
        {
            throw new FormulaFormatException( "A formula must contain at least one token." );
        }

        List<string> normalizedTokens = [];
        int parenthesisDepth = 0;
        string? previousToken = null;

        for ( int i = 0; i < tokens.Count; i++ )
        {
            string token = tokens[i];

            // --- Valid Token Rule + normalization ---
            // Every token must be a '(', a ')', an operator, a variable, or a number.
            // Anything else (e.g., "$") is not a legal token in this language.
            string normalizedToken;
            if ( token == "(" )
            {
                parenthesisDepth++;
                normalizedToken = token;
            }
            else if ( token == ")" )
            {
                parenthesisDepth--;

                // --- Closing Parenthesis Rule ---
                // At no point should the running count of ')' exceed the running count of '('.
                if ( parenthesisDepth < 0 )
                {
                    throw new FormulaFormatException(
                        "A closing parenthesis appears without a matching opening parenthesis before it." );
                }

                normalizedToken = token;
            }
            else if ( IsOperator( token ) )
            {
                normalizedToken = token;
            }
            else if ( IsVar( token ) )
            {
                normalizedToken = token.ToUpperInvariant();
                variables.Add( normalizedToken );
            }
            else if ( double.TryParse( token, NumberStyles.Float, CultureInfo.InvariantCulture, out double value ) )
            {
                normalizedToken = value.ToString( CultureInfo.InvariantCulture );
            }
            else
            {
                throw new FormulaFormatException( $"\"{token}\" is not a valid token in a formula." );
            }

            if ( i == 0 )
            {
                // --- First Token Rule ---
                // The first token must be a number, a variable, or an opening parenthesis.
                if ( token == ")" || IsOperator( token ) )
                {
                    throw new FormulaFormatException(
                        "A formula must start with a number, a variable, or an opening parenthesis." );
                }
            }
            else
            {
                bool previousOpensOrIsOperator = previousToken == "(" || IsOperator( previousToken! );
                bool currentIsNumberVariableOrOpen = token == "(" || IsVar( token )
                    || double.TryParse( token, NumberStyles.Float, CultureInfo.InvariantCulture, out _ );

                // --- Parenthesis/Operator Following Rule ---
                // Anything that immediately follows '(' or an operator must be a number, a
                // variable, or an opening parenthesis.
                if ( previousOpensOrIsOperator && !currentIsNumberVariableOrOpen )
                {
                    throw new FormulaFormatException(
                        "A number, variable, or opening parenthesis must follow an opening parenthesis or an operator." );
                }

                bool previousIsNumberVariableOrClose = previousToken == ")" || IsVar( previousToken! )
                    || double.TryParse( previousToken, NumberStyles.Float, CultureInfo.InvariantCulture, out _ );
                bool currentIsOperatorOrClose = token == ")" || IsOperator( token );

                // --- Extra Following Rule ---
                // Anything that immediately follows a number, a variable, or a closing
                // parenthesis must be an operator or a closing parenthesis.
                if ( previousIsNumberVariableOrClose && !currentIsOperatorOrClose )
                {
                    throw new FormulaFormatException(
                        "An operator or closing parenthesis must follow a number, variable, or closing parenthesis." );
                }
            }

            normalizedTokens.Add( normalizedToken );
            previousToken = token;
        }

        // --- Last Token Rule ---
        // The last token must be a number, a variable, or a closing parenthesis.
        string lastToken = tokens[^1];
        if ( lastToken == "(" || IsOperator( lastToken ) )
        {
            throw new FormulaFormatException(
                "A formula must end with a number, a variable, or a closing parenthesis." );
        }

        // --- Balanced Parentheses Rule ---
        // The total number of opening and closing parentheses must be equal.
        if ( parenthesisDepth != 0 )
        {
            throw new FormulaFormatException( "A formula's parentheses must be balanced." );
        }

        this.canonicalForm = string.Concat( normalizedTokens );
    }

    /// <summary>
    ///   <para>
    ///     Returns a set of all the variables in the formula.
    ///   </para>
    ///   <remarks>
    ///     Important: no variable may appear more than once in the returned set, even
    ///     if it is used more than once in the Formula.
    ///     Variables should be returned in canonical form, having all letters converted
    ///     to uppercase.
    ///   </remarks>
    ///   <list type="bullet">
    ///     <item>new("x1+y1*z1").GetVariables() should return a set containing "X1", "Y1", and "Z1".</item>
    ///     <item>new("x1+X1"   ).GetVariables() should return a set containing "X1".</item>
    ///   </list>
    /// </summary>
    /// <returns> the set of variables (string names) representing the variables referenced by the formula. </returns>
    public ISet<string> GetVariables( )
    {
        // Return a defensive copy so callers cannot mutate this Formula's internal state.
        return new HashSet<string>( this.variables );
    }

    /// <summary>
    ///   <para>
    ///     Returns a string representation of a canonical form of the formula.
    ///   </para>
    ///   <para>
    ///     The string will contain no spaces.
    ///   </para>
    ///   <para>
    ///     If the string is passed to the Formula constructor, the new Formula f
    ///     will be such that this.ToString() == f.ToString().
    ///   </para>
    ///   <para>
    ///     All the variable and number tokens in the string will be normalized.
    ///     For numbers, this means that the original string token is converted to
    ///     a number using double.Parse or double.TryParse, then converted back to a
    ///     string using double.ToString.
    ///     For variables, this means all letters are uppercased.
    ///   </para>
    ///   <para>
    ///       For example:
    ///   </para>
    ///   <code>
    ///       new("x1 + Y1").ToString() should return "X1+Y1"
    ///       new("x1 + 5.0000").ToString() should return "X1+5".
    ///   </code>
    ///   <para>
    ///     This method should execute in O(1) time.
    ///   </para>
    /// </summary>
    /// <returns>
    ///   A canonical version (string) of the formula. All "equal" formulas
    ///   should have the same value here.
    /// </returns>
    public override string ToString( )
    {
        // Computed once in the constructor, so this is O(1).
        return this.canonicalForm;
    }

    /// <summary>
    ///   Reports whether "token" is one of the four arithmetic operators.
    /// </summary>
    /// <param name="token"> A token that may be an operator. </param>
    /// <returns> true if the token is +, -, *, or /. </returns>
    private static bool IsOperator( string token )
    {
        return token is "+" or "-" or "*" or "/";
    }

    /// <summary>
    ///   Reports whether "token" is a variable.  It must be one or more letters
    ///   followed by one or more numbers.
    /// </summary>
    /// <param name="token"> A token that may be a variable. </param>
    /// <returns> true if the string matches the requirements, e.g., A1 or a1. </returns>
    private static bool IsVar( string token )
    {
        // notice the use of ^ and $ to denote that the entire string being matched is just the variable
        string standaloneVarPattern = $"^{VariableRegExPattern}$";
        return Regex.IsMatch( token, standaloneVarPattern );
    }

    /// <summary>
    ///   <para>
    ///     Given an expression, enumerates the tokens that compose it.
    ///   </para>
    ///   <para>
    ///     Tokens returned are:
    ///   </para>
    ///   <list type="bullet">
    ///     <item>left paren</item>
    ///     <item>right paren</item>
    ///     <item>one of the four operator symbols</item>
    ///     <item>a string consisting of one or more letters followed by one or more numbers</item>
    ///     <item>a double literal</item>
    ///     <item>and anything that doesn't match one of the above patterns</item>
    ///   </list>
    ///   <para>
    ///     There are no empty tokens; white space is ignored (except to separate other tokens).
    ///   </para>
    /// </summary>
    /// <param name="formula"> A string representing an infix formula such as 1*B1/3.0. </param>
    /// <returns> The ordered list of tokens in the formula. </returns>
    private static List<string> GetTokens( string formula )
    {
        List<string> results = [];

        string lpPattern = @"\(";
        string rpPattern = @"\)";
        string opPattern = @"[\+\-*/]";
        string doublePattern = @"(?: \d+\.\d* | \d*\.\d+ | \d+ ) (?: [eE][\+-]?\d+)?";
        string spacePattern = @"\s+";

        // Overall pattern
        string pattern = string.Format(
                                        "({0}) | ({1}) | ({2}) | ({3}) | ({4}) | ({5})",
                                        lpPattern,
                                        rpPattern,
                                        opPattern,
                                        VariableRegExPattern,
                                        doublePattern,
                                        spacePattern);

        // Enumerate matching tokens that don't consist solely of white space.
        foreach ( string s in Regex.Split( formula, pattern, RegexOptions.IgnorePatternWhitespace ) )
        {
            if ( !Regex.IsMatch( s, @"^\s*$", RegexOptions.Singleline ) )
            {
                results.Add(s);
            }
        }

        return results;
    }
}


/// <summary>
///   Used to report syntax errors in the argument to the Formula constructor.
/// </summary>
public class FormulaFormatException : Exception
{
    /// <summary>
    ///   Initializes a new instance of the <see cref="FormulaFormatException"/> class.
    ///   <para>
    ///      Constructs a FormulaFormatException containing the explanatory message.
    ///   </para>
    /// </summary>
    /// <param name="message"> A developer defined message describing why the exception occured.</param>
    public FormulaFormatException( string message )
        : base( message )
    {
        // All this does is call the base constructor. No extra code needed.
    }
}

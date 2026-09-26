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
// <date> 2026-09-08 </date>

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
///        FormulaTests Constructor which checks the syntax of a formula.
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
        //Console.WriteLine("Hello, World!");
    }
    
    /// <summary>
    ///   Initializes a new instance of the <see cref="Formula_1"/> class.
    ///   <para>
    ///     Creates a FormulaTests from a string that consists of an infix expression written as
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
    ///     if it is used more than once in the FormulaTests.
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
        // Return a defensive copy so callers cannot mutate this FormulaTests's internal state.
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
    ///     If the string is passed to the FormulaTests constructor, the new FormulaTests f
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

    // ======================================================================
    // --- PS4: added below. Skeleton pasted in from NewFormulaMethods-1.cs;
    //     the bodies still need to be implemented (see PS4 handout). ---
    // ======================================================================

    /// <summary>
    ///   <para>
    ///     Reports whether f1 == f2, using the notion of equality from the <see cref="Equals"/> method.
    ///   </para>
    /// </summary>
    /// <param name="f1"> The first of two formula objects. </param>
    /// <param name="f2"> The second of two formula objects. </param>
    /// <returns> true if the two formulas are the same.</returns>
    public static bool operator ==( Formula f1, Formula f2 )
    {
        if ( ReferenceEquals( f1, f2 ) )
        {
            return true;
        }

        if ( f1 is null || f2 is null )
        {
            return false;
        }

        return f1.Equals( f2 );
    }

    /// <summary>
    ///   <para>
    ///     Reports whether f1 != f2, using the notion of equality from the <see cref="Equals"/> method.
    ///   </para>
    /// </summary>
    /// <param name="f1"> The first of two formula objects. </param>
    /// <param name="f2"> The second of two formula objects. </param>
    /// <returns> true if the two formulas are not equal to each other.</returns>
    public static bool operator !=( Formula f1, Formula f2 )
    {
        return !( f1 == f2 );
    }

    /// <summary>
    ///   <para>
    ///     Determines if two formula objects represent the same formula.
    ///   </para>
    ///   <para>
    ///     By definition, if the parameter is null or does not reference
    ///     a Formula Object then return false.
    ///   </para>
    ///   <para>
    ///     Two Formulas are considered equal if their canonical string representations
    ///     (as defined by ToString) are equal.
    ///   </para>
    /// </summary>
    /// <param name="obj"> The other object.</param>
    /// <returns>
    ///   True if the two objects represent the same formula.
    /// </returns>
    public override bool Equals( object? obj )
    {
        if ( obj is not Formula other )
        {
            return false;
        }

        return this.canonicalForm == other.canonicalForm;
    }

    /// <summary>
    ///   <para>
    ///     Evaluates this Formula, using the lookup delegate to determine the values of
    ///     variables.
    ///   </para>
    ///   <remarks>
    ///     When the lookup method is called, it will always be passed a normalized (capitalized)
    ///     variable name.  The lookup method will throw an ArgumentException if there is
    ///     not a definition for that variable token.
    ///   </remarks>
    ///   <para>
    ///     If no undefined variables or divisions by zero are encountered when evaluating
    ///     this Formula, the numeric value of the formula is returned.  Otherwise, a
    ///     FormulaError is returned (with a meaningful explanation as the Reason property).
    ///   </para>
    ///   <para>
    ///     This method should never throw an exception.
    ///   </para>
    /// </summary>
    /// <param name="lookup">
    ///   <para>
    ///     Given a variable symbol as its parameter, lookup returns the variable's value
    ///     (if it has one) or throws an ArgumentException (otherwise).  This method will expect
    ///     variable names to be normalized.
    ///   </para>
    /// </param>
    /// <returns> Either a double or a FormulaError, based on evaluating the formula.</returns>
    public object Evaluate( Lookup lookup )
    {
        Stack<double> valueStack = new();
        Stack<string> operatorStack = new();

        foreach ( string token in GetTokens( this.canonicalForm ) )
        {
            if ( double.TryParse( token, NumberStyles.Float, CultureInfo.InvariantCulture, out double numberValue ) )
            {
                if ( ApplyPendingMultiplyOrDivide( numberValue, valueStack, operatorStack ) is FormulaError error )
                {
                    return error;
                }
            }
            else if ( IsVar( token ) )
            {
                double variableValue;
                try
                {
                    variableValue = lookup( token );
                }
                catch ( ArgumentException )
                {
                    return new FormulaError( $"The variable \"{token}\" has no value." );
                }

                if ( ApplyPendingMultiplyOrDivide( variableValue, valueStack, operatorStack ) is FormulaError error )
                {
                    return error;
                }
            }
            else if ( token is "+" or "-" )
            {
                if ( operatorStack.Count > 0 && operatorStack.Peek() is "+" or "-" )
                {
                    ApplyTopOperator( valueStack, operatorStack );
                }

                operatorStack.Push( token );
            }
            else if ( token is "*" or "/" )
            {
                operatorStack.Push( token );
            }
            else if ( token == "(" )
            {
                operatorStack.Push( token );
            }
            else if ( token == ")" )
            {
                if ( operatorStack.Count > 0 && operatorStack.Peek() is "+" or "-" )
                {
                    ApplyTopOperator( valueStack, operatorStack );
                }

                // The "(" that matches this ")" is now on top; discard it.
                operatorStack.Pop();

                if ( operatorStack.Count > 0 && operatorStack.Peek() is "*" or "/" )
                {
                    double right = valueStack.Pop();
                    double left = valueStack.Pop();
                    string op = operatorStack.Pop();

                    if ( op == "/" && right == 0 )
                    {
                        return new FormulaError( "Division by zero." );
                    }

                    valueStack.Push( op == "*" ? left * right : left / right );
                }
            }
        }

        if ( operatorStack.Count == 0 )
        {
            // Exactly one value should be left.
            return valueStack.Pop();
        }

        // Exactly one +/- and two values are left; apply the operator.
        ApplyTopOperator( valueStack, operatorStack );
        return valueStack.Pop();
    }

    /// <summary>
    ///   Implements the shared "t is a number" / "t is a variable" row of the Evaluate
    ///   algorithm: if * or / is on top of the operator stack, pop a value and an operator
    ///   and apply it to (popped value, newValue); otherwise just push newValue.
    /// </summary>
    /// <param name="newValue"> The number (or looked-up variable value) just read. </param>
    /// <param name="valueStack"> The value stack, mutated in place. </param>
    /// <param name="operatorStack"> The operator stack, mutated in place. </param>
    /// <returns> A FormulaError if division by zero occurs; otherwise null. </returns>
    private static FormulaError? ApplyPendingMultiplyOrDivide(
        double newValue, Stack<double> valueStack, Stack<string> operatorStack )
    {
        if ( operatorStack.Count > 0 && operatorStack.Peek() is "*" or "/" )
        {
            double left = valueStack.Pop();
            string op = operatorStack.Pop();

            if ( op == "/" && newValue == 0 )
            {
                return new FormulaError( "Division by zero." );
            }

            valueStack.Push( op == "*" ? left * newValue : left / newValue );
        }
        else
        {
            valueStack.Push( newValue );
        }

        return null;
    }

    /// <summary>
    ///   Pops two values and one (+ or -) operator, applies the operator, and pushes the result.
    /// </summary>
    private static void ApplyTopOperator( Stack<double> valueStack, Stack<string> operatorStack )
    {
        double right = valueStack.Pop();
        double left = valueStack.Pop();
        string op = operatorStack.Pop();
        valueStack.Push( op == "+" ? left + right : left - right );
    }

    /// <summary>
    ///   <para>
    ///     Returns a hash code for this Formula.  If f1.Equals(f2), then it must be the
    ///     case that f1.GetHashCode() == f2.GetHashCode().  Ideally, the probability that two
    ///     randomly-generated unequal Formulas have the same hash code should be miniscule.
    ///   </para>
    /// </summary>
    /// <returns> The hashcode for the object. </returns>
    public override int GetHashCode( )
    {
        return this.canonicalForm.GetHashCode();
    }
}


/// <summary>
///   Used to report syntax errors in the argument to the FormulaTests constructor.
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

/// <summary>
/// Used as a possible return value of the Formula.Evaluate method.
/// </summary>
public class FormulaError
{
    /// <summary>
    ///   Initializes a new instance of the <see cref="FormulaError"/> class.
    ///   <para>
    ///     Constructs a FormulaError containing the explanatory reason.
    ///   </para>
    /// </summary>
    /// <param name="message"> Contains a message for why the error occurred.</param>
    public FormulaError( string message )
    {
        Reason = message;
    }

    /// <summary>
    ///  Gets the reason why this FormulaError was created.
    /// </summary>
    public string Reason { get; private set; }
}

/// <summary>
///   Any method meeting this type signature can be used for
///   looking up the value of a variable.
/// </summary>
/// <exception cref="ArgumentException">
///   If a variable name is provided that is not recognized by the implementing method,
///   then the method should throw an ArgumentException.
/// </exception>
/// <param name="variableName">
///   The name of the variable (e.g., "A1") to lookup.
/// </param>
/// <returns> The value of the given variable (if one exists). </returns>
public delegate double Lookup( string variableName );

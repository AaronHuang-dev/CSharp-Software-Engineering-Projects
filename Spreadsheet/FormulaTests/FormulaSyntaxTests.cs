// <copyright file="FormulaSyntaxTests.cs" company="UofU-CS3500">
//   Copyright 2024 UofU-CS3500. All rights reserved.
// </copyright>
// <authors> Wei an Huang </authors>
// <date> 2026-09-01 </date>

namespace FormulaTests;

using Formula; // Change this using statement to use different formula implementations.


/// <summary>
///   <para>
///     Tests for the FormulaTests constructor, which is responsible for checking that a
///     formula string obeys every syntax rule in the assignment specification. A
///     valid formula should construct without throwing; an invalid formula should
///     throw exactly <see cref="FormulaFormatException"/> and nothing else.
///   </para>
///   <para>
///     This is a curated subset of 20 tests: for each of the eight syntax rules,
///     plus a general/combined category, this file keeps the two or three test
///     cases an ordinary person would most naturally think of first (one VALID
///     case and one INVALID case at minimum per rule).
///   </para>
/// </summary>
[TestClass]
public class FormulaSyntaxTests {
    // ======================================================================
    // --- Tests for One Token Rule ---
    // "There must be at least one token."
    // ======================================================================

    /// <summary>
    ///   An empty string contains zero tokens, so construction must fail.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestNoTokens_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula(string.Empty));
    }

    /// <summary>
    ///   A string of only whitespace also contains zero tokens once split, so
    ///   construction must fail.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestWhitespaceOnly_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("     "));
    }

    /// <summary>
    ///   A single valid token (a number) satisfies the One Token Rule and every
    ///   other rule, so it should be accepted.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestSingleNumberToken_Valid()
    {
        _ = new Formula("5");
    }

    // ======================================================================
    // --- Tests for Valid Token Rule ---
    // "The only tokens in the expression are (, ), +, -, *, /, variables, and
    // numbers."
    // ======================================================================

    /// <summary>
    ///   A dollar sign is not a legal character for any token type, so it produces
    ///   an invalid token.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestInvalidTokenDollarSign_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("5 + $2"));
    }

    /// <summary>
    ///   A variable with letters, then digits, then more letters (e.g., "a1a") is
    ///   not a legal variable, since all letters must precede all digits.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestLettersDigitsLetters_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("a1a + 5"));
    }

    /// <summary>
    ///   Scientific notation with a lowercase 'e' is a valid number token.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestScientificNotationLowercaseE_Valid()
    {
        _ = new Formula("2e5 + 1");
    }

    // ======================================================================
    // --- Tests for Closing Parenthesis Rule ---
    // "At no point should the number of closing parentheses seen so far be
    // greater than the number of opening parentheses seen so far."
    // ======================================================================

    /// <summary>
    ///   A closing parenthesis before any opening parenthesis immediately
    ///   violates the rule.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestClosingParenBeforeOpening_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula(")5 + 5("));
    }

    /// <summary>
    ///   Even though the parentheses are balanced in total count, seeing the
    ///   extra closing parenthesis in the middle of the expression (before its
    ///   matching opener) violates the running-count rule.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestClosingParenExceedsRunningCount_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("(5 + 5))(5 - 2"));
    }

    // ======================================================================
    // --- Tests for Balanced Parentheses Rule ---
    // "The total number of opening parentheses must equal the total number of
    // closing parentheses."
    // ======================================================================

    /// <summary>
    ///   An opening parenthesis with no matching close is unbalanced.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestUnbalancedMissingClose_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("(5 + 5"));
    }

    /// <summary>
    ///   Nested, fully balanced parentheses are valid.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestNestedBalancedParens_Valid()
    {
        _ = new Formula("((1 + 2) * 3)");
    }

    // ======================================================================
    // --- Tests for First Token Rule ---
    // "The first token of an expression must be a number, a variable, or an
    // opening parenthesis."
    // ======================================================================

    /// <summary>
    ///   A well-formed formula that starts with a number is accepted.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestFirstTokenNumber_Valid()
    {
        _ = new Formula("1+1");
    }

    /// <summary>
    ///   A formula cannot start with an operator.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestFirstTokenOperator_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("+5 + 5"));
    }

    // ======================================================================
    // --- Tests for Last Token Rule ---
    // "The last token of an expression must be a number, a variable, or a
    // closing parenthesis."
    // ======================================================================

    /// <summary>
    ///   A well-formed formula that ends with a number is accepted.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestLastTokenNumber_Valid()
    {
        _ = new Formula("1 + 1");
    }

    /// <summary>
    ///   A formula cannot end with an operator.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestLastTokenOperator_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("5 + 5+"));
    }

    // ======================================================================
    // --- Tests for Parenthesis/Operator Following Rule ---
    // "Any token that immediately follows an opening parenthesis or an
    // operator must be either a number, a variable, or an opening
    // parenthesis."
    // ======================================================================

    /// <summary>
    ///   A number may follow an opening parenthesis.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestNumberFollowsOpenParen_Valid()
    {
        _ = new Formula("(5 + 1)");
    }

    /// <summary>
    ///   An operator cannot immediately follow another operator.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestOperatorFollowsOperator_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("5 + + 5"));
    }

    // ======================================================================
    // --- Tests for Extra Following Rule ---
    // "Any token that immediately follows a number, a variable, or a closing
    // parenthesis must be either an operator or a closing parenthesis."
    // ======================================================================

    /// <summary>
    ///   An operator may follow a number.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestOperatorFollowsNumber_Valid()
    {
        _ = new Formula("5 + 1");
    }

    /// <summary>
    ///   Two adjacent variable tokens with nothing between them (e.g., the
    ///   string "x1y2" tokenizes as the variable "x1" followed immediately by
    ///   the variable "y2") violate the Extra Following Rule.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestTwoVariablesInARow_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("x1y2 + 1"));
    }

    // ======================================================================
    // --- General / combined tests ---
    // ======================================================================

    /// <summary>
    ///   A longer, fully well-formed expression combining several operators,
    ///   parentheses, numbers, and variables should be accepted.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestComplexValidExpression_Valid()
    {
        _ = new Formula("(x1 + 4.5e2) * (y23 - 3) / 2");
    }

    /// <summary>
    ///   The FormulaTests constructor must never throw any exception type other
    ///   than FormulaFormatException, even for wildly malformed input.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestOnlyFormulaFormatExceptionIsThrown_Invalid()
    {
        Assert.ThrowsExactly<FormulaFormatException>(() => _ = new Formula("&^%$#@"));
    }


    // ----------------------------------------------------------------
    // Equals(object?)
    // ----------------------------------------------------------------

    /// <summary>
    ///   Two formulas that normalize to the same canonical form (different
    ///   spacing, different variable case) must be Equals, even though the
    ///   original input strings were different.
    /// </summary>
    [TestMethod]
    [TestCategory("Equals")]
    public void Equals_FormulasWithEquivalentCanonicalForm_ReturnsTrue()
    {
        Formula f1 = new Formula("2 + A1");
        Formula f2 = new Formula("2+a1");

        Assert.IsTrue(f1.Equals(f2));
    }


    // ----------------------------------------------------------------
    // operator ==
    // ----------------------------------------------------------------

    /// <summary>
    ///   Two different-looking but canonically equal formulas must compare
    ///   equal with ==.
    /// </summary>
    [TestMethod]
    [TestCategory("EqualityOperator")]
    public void EqualityOperator_EqualFormulas_ReturnsTrue()
    {
        Formula f1 = new Formula("(2+3)*4");
        Formula f2 = new Formula("(2 + 3) * 4");

        Assert.IsTrue(f1 == f2);
    }

    /// <summary>
    ///   == must handle null operands safely instead of throwing a
    ///   NullReferenceException: two nulls are equal, and a null compared
    ///   against a real Formula (in either order) is not equal.
    /// </summary>
    [TestMethod]
    [TestCategory("EqualityOperator")]
    public void EqualityOperator_NullOperands_HandledSafely()
    {
        // null! tells the compiler "yes, I know this is null on purpose" so
        // the intentional null test doesn't trip TreatWarningsAsErrors.
        Formula f1 = null!;
        Formula f2 = null!;
        Formula f3 = new Formula("A1");

        Assert.IsTrue(f1 == f2);
        Assert.IsFalse(f3 == f1);
        Assert.IsFalse(f1 == f3);
    }

    // ----------------------------------------------------------------
    // operator !=
    // ----------------------------------------------------------------

    /// <summary>
    ///   Formulas with different canonical forms must compare not-equal.
    /// </summary>
    [TestMethod]
    [TestCategory("InequalityOperator")]
    public void InequalityOperator_DifferentFormulas_ReturnsTrue()
    {
        Formula f1 = new Formula("A1+1");
        Formula f2 = new Formula("A1+2");

        Assert.IsTrue(f1 != f2);
    }

    /// <summary>
    ///   != must stay consistent with == (it just negates it): canonically
    ///   equal formulas must NOT be reported as not-equal.
    /// </summary>
    [TestMethod]
    [TestCategory("InequalityOperator")]
    public void InequalityOperator_EqualFormulas_ReturnsFalse()
    {
        Formula f1 = new Formula("3*(A1+2)");
        Formula f2 = new Formula("3 * ( A1 + 2 )");

        Assert.IsFalse(f1 != f2);
    }

    // ----------------------------------------------------------------
    // GetHashCode()
    // ----------------------------------------------------------------

    /// <summary>
    ///   Formulas that are Equals must produce the same hash code - this is
    ///   the contract GetHashCode is required to uphold.
    /// </summary>
    [TestMethod]
    [TestCategory("GetHashCode")]
    public void GetHashCode_EqualFormulas_ReturnSameHashCode()
    {
        Formula f1 = new Formula("2+A1");
        Formula f2 = new Formula("2 + a1");

        Assert.AreEqual(f1.GetHashCode(), f2.GetHashCode());
    }

    // ----------------------------------------------------------------
    // Evaluate(Lookup)
    // ----------------------------------------------------------------

    /// <summary>
    ///   Evaluate must respect standard operator precedence (* / before + -)
    ///   and parentheses, both with and without variables.
    /// </summary>
    [TestMethod]
    [TestCategory("Evaluate")]
    public void Evaluate_ArithmeticWithPrecedenceAndParentheses_ReturnsCorrectValues()
    {
        Formula f1 = new Formula("(2+3)/2+2");
        object result1 = f1.Evaluate(v => 0); // no variables in this formula

        Assert.AreEqual(4.5, (double)result1, 1e-9);

        Formula f2 = new Formula("(2+A6)*5+2");
        Dictionary<string, double> values = new() { { "A6", 7 } };
        object result2 = f2.Evaluate(v => values[v]);

        Assert.AreEqual(47.0, (double)result2, 1e-9);
    }

    /// <summary>
    ///   Evaluate must never throw: division by zero and an undefined
    ///   variable (lookup throws ArgumentException) both come back as a
    ///   FormulaError return value instead.
    /// </summary>
    [TestMethod]
    [TestCategory("Evaluate")]
    public void Evaluate_ErrorCases_ReturnFormulaError()
    {
        Formula divByZero = new Formula("8/(A1-A1)");
        object divResult = divByZero.Evaluate(v => v == "A1" ? 5 : throw new ArgumentException());

        Assert.IsInstanceOfType(divResult, typeof(FormulaError));

        Formula undefinedVar = new Formula("A9+2");
        object varResult = undefinedVar.Evaluate(v => throw new ArgumentException($"unknown variable {v}"));

        Assert.IsInstanceOfType(varResult, typeof(FormulaError));
    }
}
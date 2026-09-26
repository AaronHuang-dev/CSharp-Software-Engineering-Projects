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
}

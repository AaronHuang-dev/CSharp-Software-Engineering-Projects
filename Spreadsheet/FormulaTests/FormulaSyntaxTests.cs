// <copyright file="FormulaSyntaxTests.cs" company="UofU-CS3500">
//   Copyright 2024 UofU-CS3500. All rights reserved.
// </copyright>
// <authors> Wei an Huang </authors>
// <date> 2026-09-01 </date>

namespace FormulaTests;

using Formula; // Change this using statement to use different formula implementations.


// Tests the Formula constructor against the syntax rules in the specification.
// Valid formulas should construct successfully, while invalid formulas should
// throw a FormulaFormatException.
//
// The tests cover all eight syntax rules, along with several general cases.
[TestClass]
public class FormulaSyntaxTests {
    
    // ==================== One Token Rule ====================
    
    [TestMethod]
    public void FormulaConstructor_TestNoTokens_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula(string.Empty));
    }

    //   A string of only whitespace also contains zero tokens once split, so
    //   construction must fail.
    [TestMethod]
    public void FormulaConstructor_TestWhitespaceOnly_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("     "));
    }
    
    [TestMethod]
    public void FormulaConstructor_TestSingleNumberToken_Valid()
    {
        _ = new Formula("5");
    }

    // ==================== Valid Token Rule ====================

    [TestMethod]
    public void FormulaConstructor_TestInvalidTokenDollarSign_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("5 + $2"));
    }

    //   A variable with letters, then digits, then more letters (e.g., "a1a") is
    //   not a legal variable, since all letters must precede all digits.
    [TestMethod]
    public void FormulaConstructor_TestLettersDigitsLetters_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("a1a + 5"));
    }

    //   Scientific notation with a lowercase 'e' is a valid number token.
    [TestMethod]
    public void FormulaConstructor_TestScientificNotationLowercaseE_Valid()
    {
        _ = new Formula("2e5 + 1");
    }

    // ==================== Closing Parenthesis Rule ====================

    //   A closing parenthesis before any opening parenthesis immediately
    //   violates the rule.
    [TestMethod]
    public void FormulaConstructor_TestClosingParenBeforeOpening_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula(")5 + 5("));
    }

    //   Even though the parentheses are balanced in total count, seeing the
    //   extra closing parenthesis in the middle of the expression (before its
    //   matching opener) violates the running-count rule.
    [TestMethod]
    public void FormulaConstructor_TestClosingParenExceedsRunningCount_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("(5 + 5))(5 - 2"));
    }

    // ==================== Balanced Parentheses Rule ====================
    
    [TestMethod]
    public void FormulaConstructor_TestUnbalancedMissingClose_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("(5 + 5"));
    }
    
    [TestMethod]
    public void FormulaConstructor_TestNestedBalancedParens_Valid()
    {
        _ = new Formula("((1 + 2) * 3)");
    }

    // ==================== First Token Rule ====================
    
    [TestMethod]
    public void FormulaConstructor_TestFirstTokenNumber_Valid()
    {
        _ = new Formula("1+1");
    }
    
    [TestMethod]
    public void FormulaConstructor_TestFirstTokenOperator_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("+5 + 5"));
    }

    // ==================== Last Token Rule ====================
    
    [TestMethod]
    public void FormulaConstructor_TestLastTokenNumber_Valid()
    {
        _ = new Formula("1 + 1");
    }

    [TestMethod]
    public void FormulaConstructor_TestLastTokenOperator_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("5 + 5+"));
    }

    // ==================== Parenthesis/Operator Following Rule ====================

    /// <summary>
    ///   A number may follow an opening parenthesis.
    /// </summary>
    [TestMethod]
    public void FormulaConstructor_TestNumberFollowsOpenParen_Valid()
    {
        _ = new Formula("(5 + 1)");
    }

    [TestMethod]
    public void FormulaConstructor_TestOperatorFollowsOperator_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("5 + + 5"));
    }
    
    // ==================== Extra Following Rule ====================
    
    [TestMethod]
    public void FormulaConstructor_TestOperatorFollowsNumber_Valid()
    {
        _ = new Formula("5 + 1");
    }
    
    ///   Two adjacent variable tokens with nothing between them (e.g., the
    ///   string "x1y2" tokenizes as the variable "x1" followed immediately by
    ///   the variable "y2") violate the Extra Following Rule.
    [TestMethod]
    public void FormulaConstructor_TestTwoVariablesInARow_Invalid()
    {
        Assert.Throws<FormulaFormatException>(() => _ = new Formula("x1y2 + 1"));
    }
    
    // ==================== General / Combined Tests ====================

    ///   A longer, fully well-formed expression combining several operators,
    ///   parentheses, numbers, and variables should be accepted.
    [TestMethod]
    public void FormulaConstructor_TestComplexValidExpression_Valid()
    {
        _ = new Formula("(x1 + 4.5e2) * (y23 - 3) / 2");
    }

    ///   The FormulaTests constructor must never throw any exception type other
    ///   than FormulaFormatException, even for wildly malformed input.
    [TestMethod]
    public void FormulaConstructor_TestOnlyFormulaFormatExceptionIsThrown_Invalid()
    {
        Assert.ThrowsExactly<FormulaFormatException>(() => _ = new Formula("&^%$#@"));
    }
}
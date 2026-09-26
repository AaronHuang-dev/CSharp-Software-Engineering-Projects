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
public class FormulaSyntaxTests
{
    // ======================================================================
    // --- Tests for One Token Rule ---
    // ======================================================================

    [TestMethod]
    public void FormulaConstructor_TestNoTokens_Invalid()
    {
        Assert.Throws<FormulaFormatException>(
            () => _ = new Formula(string.Empty));
    }

    [TestMethod]
    public void FormulaConstructor_TestWhitespaceOnly_Invalid()
    {
        Assert.Throws<FormulaFormatException>(
            () => _ = new Formula("     "));
    }

    [TestMethod]
    public void FormulaConstructor_TestSingleNumberToken_Valid()
    {
        _ = new Formula("5");
    }


    // ======================================================================
    // --- Tests for Valid Token Rule ---
    // ======================================================================

    [TestMethod]
    public void FormulaConstructor_TestInvalidTokenDollarSign_Invalid()
    {
        Assert.Throws<FormulaFormatException>(
            () => _ = new Formula("5 + $2"));
    }

    [TestMethod]
    public void FormulaConstructor_TestLettersDigitsLetters_Invalid()
    {
        Assert.Throws<FormulaFormatException>(
            () => _ = new Formula("a1a + 5"));
    }

    [TestMethod]
    public void FormulaConstructor_TestScientificNotationLowercaseE_Valid()
    {
        _ = new Formula("2e5 + 1");
    }


    // ======================================================================
    // --- Tests for Closing Parenthesis Rule ---
    // ======================================================================

    [TestMethod]
    public void FormulaConstructor_TestClosingParenBeforeOpening_Invalid()
    {
        Assert.Throws<FormulaFormatException>(
            () => _ = new Formula(")5 + 5("));
    }

    [TestMethod]
    public void FormulaConstructor_TestClosingParenExceedsRunningCount_Invalid()
    {
        Assert.Throws<FormulaFormatException>(
            () => _ = new Formula("(5 + 5))(5 - 2"));
    }


    // ======================================================================
    // --- Tests for Balanced Parentheses Rule ---
    // ======================================================================

    [TestMethod]
    public void FormulaConstructor_TestUnbalancedMissingClose_Invalid()
    {
        Assert.Throws<FormulaFormatException>(
            () => _ = new Formula("(5 + 5"));
    }

    [TestMethod]
    public void FormulaConstructor_TestNestedBalancedParens_Valid()
    {
        _ = new Formula("((1 + 2) * 3)");
    }


    // ======================================================================
    // --- Tests for First Token Rule ---
    // ======================================================================

    [TestMethod]
    public void FormulaConstructor_TestFirstTokenNumber_Valid()
    {
        _ = new Formula("1+1");
    }

    [TestMethod]
    public void FormulaConstructor_TestFirstTokenOperator_Invalid()
    {
        Assert.Throws<FormulaFormatException>(
            () => _ = new Formula("+5 + 5"));
    }


    // ======================================================================
    // --- Tests for Last Token Rule ---
    // ======================================================================

    [TestMethod]
    public void FormulaConstructor_TestLastTokenNumber_Valid()
    {
        _ = new Formula("1 + 1");
    }

    [TestMethod]
    public void FormulaConstructor_TestLastTokenOperator_Invalid()
    {
        Assert.Throws<FormulaFormatException>(
            () => _ = new Formula("5 + 5+"));
    }


    // ======================================================================
    // --- Tests for Parenthesis/Operator Following Rule ---
    // ======================================================================

    [TestMethod]
    public void FormulaConstructor_TestNumberFollowsOpenParen_Valid()
    {
        _ = new Formula("(5 + 1)");
    }

    [TestMethod]
    public void FormulaConstructor_TestOperatorFollowsOperator_Invalid()
    {
        Assert.Throws<FormulaFormatException>(
            () => _ = new Formula("5 + + 5"));
    }


    // ======================================================================
    // --- Tests for Extra Following Rule ---
    // ======================================================================

    [TestMethod]
    public void FormulaConstructor_TestOperatorFollowsNumber_Valid()
    {
        _ = new Formula("5 + 1");
    }

    [TestMethod]
    public void FormulaConstructor_TestTwoVariablesInARow_Invalid()
    {
        Assert.Throws<FormulaFormatException>(
            () => _ = new Formula("x1y2 + 1"));
    }


    // ======================================================================
    // --- General / combined tests ---
    // ======================================================================

    [TestMethod]
    public void FormulaConstructor_TestComplexValidExpression_Valid()
    {
        _ = new Formula("(x1 + 4.5e2) * (y23 - 3) / 2");
    }

    [TestMethod]
    public void FormulaConstructor_TestOnlyFormulaFormatExceptionIsThrown_Invalid()
    {
        Assert.ThrowsExactly<FormulaFormatException>(
            () => _ = new Formula("&^%$#@"));
    }


    // ======================================================================
    // --- Additional Constructor Coverage ---
    // ======================================================================

    [TestMethod]
    public void FormulaConstructor_FirstTokenVariable_Valid()
    {
        _ = new Formula("x1+2");
    }

    [TestMethod]
    public void FormulaConstructor_LastTokenOpenParen_Invalid()
    {
        Assert.Throws<FormulaFormatException>(
            () => _ = new Formula("5+("));
    }

    [TestMethod]
    public void FormulaConstructor_EmptyParentheses_Invalid()
    {
        Assert.Throws<FormulaFormatException>(
            () => _ = new Formula("()"));
    }

    [TestMethod]
    public void FormulaConstructor_CloseParenFollowedByNumber_Invalid()
    {
        Assert.Throws<FormulaFormatException>(
            () => _ = new Formula("(5)8"));
    }

    [TestMethod]
    public void FormulaConstructor_NumberFollowedByOpenParen_Invalid()
    {
        Assert.Throws<FormulaFormatException>(
            () => _ = new Formula("5(2)"));
    }

    [TestMethod]
    public void FormulaConstructor_DecimalNumber_Valid()
    {
        _ = new Formula(".5+1.25");
    }

    [TestMethod]
    public void FormulaConstructor_ScientificNotationUppercaseE_Valid()
    {
        _ = new Formula("1E3+2");
    }

    [TestMethod]
    public void FormulaConstructor_MultipleBalancedGroups_Valid()
    {
        _ = new Formula("(1+2)+(3+4)");
    }

    [TestMethod]
    public void FormulaConstructor_DeepParentheses_Valid()
    {
        _ = new Formula("(((5)))");
    }


    // ----------------------------------------------------------------
    // GetVariables()
    // ----------------------------------------------------------------

    [TestMethod]
    [TestCategory("GetVariables")]
    public void GetVariables_NormalizesAndRemovesDuplicates_ReturnsExpectedVariables()
    {
        Formula f = new Formula("x1+X1+y2");

        ISet<string> variables = f.GetVariables();

        Assert.IsTrue(
            variables.SetEquals(new[] { "X1", "Y2" }));
    }

    [TestMethod]
    [TestCategory("GetVariables")]
    public void GetVariables_ReturnsDefensiveCopy()
    {
        Formula f = new Formula("A1+B2");

        ISet<string> variables = f.GetVariables();
        variables.Clear();

        ISet<string> variablesAgain = f.GetVariables();

        Assert.IsTrue(
            variablesAgain.SetEquals(new[] { "A1", "B2" }));
    }

    [TestMethod]
    [TestCategory("GetVariables")]
    public void GetVariables_NoVariables_ReturnsEmptySet()
    {
        Formula f = new Formula("2+3*4");

        ISet<string> variables = f.GetVariables();

        Assert.IsEmpty(variables);
    }

    [TestMethod]
    [TestCategory("GetVariables")]
    public void GetVariables_MultipleVariables_ReturnsAll()
    {
        Formula f = new Formula("a1+b2+c3");

        ISet<string> variables = f.GetVariables();

        Assert.IsTrue(
            variables.SetEquals(new[] { "A1", "B2", "C3" }));
    }

    [TestMethod]
    [TestCategory("GetVariables")]
    public void GetVariables_CaseDuplicates_ReturnsUniqueVariables()
    {
        Formula f = new Formula("x1+X1+y2+Y2");

        ISet<string> variables = f.GetVariables();

        Assert.IsTrue(
            variables.SetEquals(new[] { "X1", "Y2" }));
    }


    // ----------------------------------------------------------------
    // ToString()
    // ----------------------------------------------------------------

    [TestMethod]
    [TestCategory("ToString")]
    public void ToString_NormalizesFormula_ReturnsCanonicalForm()
    {
        Formula f = new Formula(" 2.000 + a1 ");

        Assert.AreEqual("2+A1", f.ToString());
    }

    [TestMethod]
    [TestCategory("ToString")]
    public void ToString_RemovesWhitespace()
    {
        Formula f = new Formula("  A1   +   B2  ");

        Assert.AreEqual("A1+B2", f.ToString());
    }

    [TestMethod]
    [TestCategory("ToString")]
    public void ToString_NormalizesDecimalNumbers()
    {
        Formula f = new Formula("2.000+3.5000");

        Assert.AreEqual("2+3.5", f.ToString());
    }

    [TestMethod]
    [TestCategory("ToString")]
    public void ToString_NormalizesVariableCase()
    {
        Formula f = new Formula("x1+y2");

        Assert.AreEqual("X1+Y2", f.ToString());
    }

    [TestMethod]
    [TestCategory("ToString")]
    public void ToString_NormalizesScientificNotation()
    {
        Formula f = new Formula("1e2+x1");

        Assert.AreEqual("100+X1", f.ToString());
    }


    // ----------------------------------------------------------------
    // Equals(object?)
    // ----------------------------------------------------------------

    [TestMethod]
    [TestCategory("Equals")]
    public void Equals_FormulasWithEquivalentCanonicalForm_ReturnsTrue()
    {
        Formula f1 = new Formula("2 + A1");
        Formula f2 = new Formula("2+a1");

        Assert.IsTrue(f1.Equals(f2));
    }

    [TestMethod]
    [TestCategory("Equals")]
    public void Equals_NullAndNonFormula_ReturnsFalse()
    {
        Formula f = new Formula("2+A1");

        Assert.IsFalse(f!.Equals(null));

        object notAFormula = "2+A1";

        Assert.IsFalse(f!.Equals(notAFormula));
    }

    [TestMethod]
    [TestCategory("Equals")]
    public void Equals_DifferentFormulas_ReturnsFalse()
    {
        Formula f1 = new Formula("2+A1");
        Formula f2 = new Formula("3+A1");

        Assert.IsFalse(f1.Equals(f2));
    }

    [TestMethod]
    [TestCategory("Equals")]
    public void Equals_NumberNormalization_ReturnsTrue()
    {
        Formula f1 = new Formula("2.000+A1");
        Formula f2 = new Formula("2+A1");

        Assert.IsTrue(f1.Equals(f2));
    }


    // ----------------------------------------------------------------
    // operator ==
    // ----------------------------------------------------------------

    [TestMethod]
    [TestCategory("EqualityOperator")]
    public void EqualityOperator_EqualFormulas_ReturnsTrue()
    {
        Formula f1 = new Formula("(2+3)*4");
        Formula f2 = new Formula("(2 + 3) * 4");

        Assert.IsTrue(f1 == f2);
    }

    [TestMethod]
    [TestCategory("EqualityOperator")]
    public void EqualityOperator_NullOperands_HandledSafely()
    {
        Formula f1 = null!;
        Formula f2 = null!;
        Formula f3 = new Formula("A1");

        Assert.IsTrue(f1 == f2);
        Assert.IsFalse(f3 == f1);
        Assert.IsFalse(f1 == f3);
    }

    [TestMethod]
    [TestCategory("EqualityOperator")]
    public void EqualityOperator_SameObject_ReturnsTrue()
    {
        Formula f = new Formula("2+A1");
        Formula sameFormula = f;

        Assert.IsTrue(f == sameFormula);
    }

    [TestMethod]
    [TestCategory("EqualityOperator")]
    public void EqualityOperator_DifferentFormulas_ReturnsFalse()
    {
        Formula f1 = new Formula("A1+1");
        Formula f2 = new Formula("A1+2");

        Assert.IsFalse(f1 == f2);
    }


    // ----------------------------------------------------------------
    // operator !=
    // ----------------------------------------------------------------

    [TestMethod]
    [TestCategory("InequalityOperator")]
    public void InequalityOperator_DifferentFormulas_ReturnsTrue()
    {
        Formula f1 = new Formula("A1+1");
        Formula f2 = new Formula("A1+2");

        Assert.IsTrue(f1 != f2);
    }

    [TestMethod]
    [TestCategory("InequalityOperator")]
    public void InequalityOperator_EqualFormulas_ReturnsFalse()
    {
        Formula f1 = new Formula("3*(A1+2)");
        Formula f2 = new Formula("3 * ( A1 + 2 )");

        Assert.IsFalse(f1 != f2);
    }

    [TestMethod]
    [TestCategory("InequalityOperator")]
    public void InequalityOperator_NullAndFormula_ReturnsTrue()
    {
        Formula nullFormula = null!;
        Formula realFormula = new Formula("A1");

        Assert.IsTrue(nullFormula != realFormula);
    }


    // ----------------------------------------------------------------
    // GetHashCode()
    // ----------------------------------------------------------------

    [TestMethod]
    [TestCategory("GetHashCode")]
    public void GetHashCode_EqualFormulas_ReturnSameHashCode()
    {
        Formula f1 = new Formula("2+A1");
        Formula f2 = new Formula("2 + a1");

        Assert.AreEqual(
            f1.GetHashCode(),
            f2.GetHashCode());
    }

    [TestMethod]
    [TestCategory("GetHashCode")]
    public void GetHashCode_NumberNormalizedFormulas_ReturnSameHashCode()
    {
        Formula f1 = new Formula("2.000+A1");
        Formula f2 = new Formula("2+A1");

        Assert.AreEqual(
            f1.GetHashCode(),
            f2.GetHashCode());
    }


    // ----------------------------------------------------------------
    // Evaluate(Lookup)
    // ----------------------------------------------------------------

    [TestMethod]
    [TestCategory("Evaluate")]
    public void Evaluate_ArithmeticWithPrecedenceAndParentheses_ReturnsCorrectValues()
    {
        Formula f1 = new Formula("(2+3)/2+2");

        object result1 = f1.Evaluate(_ => 0);

        Assert.AreEqual(
            4.5,
            (double)result1,
            1e-9);

        Formula f2 = new Formula("(2+A6)*5+2");

        Dictionary<string, double> values =
            new()
            {
                { "A6", 7 }
            };

        object result2 =
            f2.Evaluate(v => values[v]);

        Assert.AreEqual(
            47.0,
            (double)result2,
            1e-9);
    }

    [TestMethod]
    [TestCategory("Evaluate")]
    public void Evaluate_ErrorCases_ReturnFormulaError()
    {
        Formula divByZero =
            new Formula("8/(A1-A1)");

        object divResult =
            divByZero.Evaluate(v =>
                v == "A1"
                    ? 5
                    : throw new ArgumentException());

        Assert.IsInstanceOfType(
            divResult,
            typeof(FormulaError));

        Formula undefinedVar =
            new Formula("A9+2");

        object varResult =
            undefinedVar.Evaluate(v =>
                throw new ArgumentException(
                    $"unknown variable {v}"));

        Assert.IsInstanceOfType(
            varResult,
            typeof(FormulaError));
    }

    [TestMethod]
    [TestCategory("Evaluate")]
    public void Evaluate_DirectDivisionByZero_ReturnsFormulaError()
    {
        Formula f = new Formula("8/0");

        object result =
            f.Evaluate(_ => 0);

        Assert.IsInstanceOfType(
            result,
            typeof(FormulaError));
    }

    [TestMethod]
    [TestCategory("Evaluate")]
    public void Evaluate_VariableDivisionByZero_ReturnsFormulaError()
    {
        Formula f = new Formula("8/A1");

        object result =
            f.Evaluate(_ => 0);

        Assert.IsInstanceOfType(
            result,
            typeof(FormulaError));
    }

    [TestMethod]
    [TestCategory("Evaluate")]
    public void Evaluate_SingleNumber_ReturnsNumber()
    {
        Formula f = new Formula("5");

        object result =
            f.Evaluate(_ => 0);

        Assert.AreEqual(
            5.0,
            (double)result,
            1e-9);
    }

    [TestMethod]
    [TestCategory("Evaluate")]
    public void Evaluate_ConsecutiveAddition_ReturnsCorrectValue()
    {
        Formula f = new Formula("2+3+4");

        object result =
            f.Evaluate(_ => 0);

        Assert.AreEqual(
            9.0,
            (double)result,
            1e-9);
    }

    [TestMethod]
    [TestCategory("Evaluate")]
    public void Evaluate_MultiplyAndDivideByParenthesizedExpression_ReturnsCorrectValues()
    {
        Formula multiply =
            new Formula("2*(3+4)");

        object multiplyResult =
            multiply.Evaluate(_ => 0);

        Assert.AreEqual(
            14.0,
            (double)multiplyResult,
            1e-9);

        Formula divide =
            new Formula("8/(3+1)");

        object divideResult =
            divide.Evaluate(_ => 0);

        Assert.AreEqual(
            2.0,
            (double)divideResult,
            1e-9);
    }

    [TestMethod]
    [TestCategory("Evaluate")]
    public void Evaluate_DirectMultiplication_ReturnsCorrectValue()
    {
        Formula f =
            new Formula("4*5");

        object result =
            f.Evaluate(_ => 0);

        Assert.AreEqual(
            20.0,
            (double)result,
            1e-9);
    }

    [TestMethod]
    [TestCategory("Evaluate")]
    public void Evaluate_DirectDivision_ReturnsCorrectValue()
    {
        Formula f =
            new Formula("8/2");

        object result =
            f.Evaluate(_ => 0);

        Assert.AreEqual(
            4.0,
            (double)result,
            1e-9);
    }

    [TestMethod]
    [TestCategory("Evaluate")]
    public void Evaluate_Subtraction_ReturnsCorrectValue()
    {
        Formula f =
            new Formula("10-3");

        object result =
            f.Evaluate(_ => 0);

        Assert.AreEqual(
            7.0,
            (double)result,
            1e-9);
    }

    [TestMethod]
    [TestCategory("Evaluate")]
    public void Evaluate_LookupReceivesNormalizedVariable()
    {
        Formula f =
            new Formula("a1+2");

        object result =
            f.Evaluate(v =>
            {
                Assert.AreEqual("A1", v);
                return 5;
            });

        Assert.AreEqual(
            7.0,
            (double)result,
            1e-9);
    }

    [TestMethod]
    [TestCategory("Evaluate")]
    public void Evaluate_VariableMultiplication_ReturnsCorrectValue()
    {
        Formula f =
            new Formula("2*A1");

        object result =
            f.Evaluate(v =>
                v == "A1"
                    ? 3
                    : throw new ArgumentException());

        Assert.AreEqual(
            6.0,
            (double)result,
            1e-9);
    }

    [TestMethod]
    [TestCategory("Evaluate")]
    public void Evaluate_OnlyParentheses_ReturnsCorrectValue()
    {
        Formula f =
            new Formula("((5))");

        object result =
            f.Evaluate(_ => 0);

        Assert.AreEqual(
            5.0,
            (double)result,
            1e-9);
    }

    [TestMethod]
    [TestCategory("Evaluate")]
    public void Evaluate_MixedOperators_ReturnsCorrectValue()
    {
        Formula f =
            new Formula("2+3*4-5/5");

        object result =
            f.Evaluate(_ => 0);

        Assert.AreEqual(
            13.0,
            (double)result,
            1e-9);
    }

    [TestMethod]
    [TestCategory("Evaluate")]
    public void Evaluate_SubtractParenthesizedExpression_ReturnsCorrectValue()
    {
        Formula f =
            new Formula("10-(3+2)");

        object result =
            f.Evaluate(_ => 0);

        Assert.AreEqual(
            5.0,
            (double)result,
            1e-9);
    }

    [TestMethod]
    [TestCategory("Evaluate")]
    public void Evaluate_MultipleVariables_ReturnsCorrectValue()
    {
        Formula f =
            new Formula("A1+B2*C3");

        Dictionary<string, double> values =
            new()
            {
                { "A1", 2 },
                { "B2", 3 },
                { "C3", 4 }
            };

        object result =
            f.Evaluate(v => values[v]);

        Assert.AreEqual(
            14.0,
            (double)result,
            1e-9);
    }


    // ----------------------------------------------------------------
    // FormulaError
    // ----------------------------------------------------------------

    [TestMethod]
    [TestCategory("FormulaError")]
    public void FormulaError_Reason_ReturnsMessage()
    {
        Formula f =
            new Formula("1/0");

        object result =
            f.Evaluate(_ => 0);

        Assert.IsInstanceOfType(
            result,
            typeof(FormulaError));

        FormulaError error =
            (FormulaError)result;

        Assert.AreEqual(
            "Division by zero.",
            error.Reason);
    }

    [TestMethod]
    [TestCategory("FormulaError")]
    public void FormulaError_UndefinedVariableReason_ContainsVariableName()
    {
        Formula f =
            new Formula("A9+1");

        object result =
            f.Evaluate(_ =>
                throw new ArgumentException());

        Assert.IsInstanceOfType(
            result,
            typeof(FormulaError));

        FormulaError error =
            (FormulaError)result;

        StringAssert.Contains(
            error.Reason,
            "A9");
    }
}
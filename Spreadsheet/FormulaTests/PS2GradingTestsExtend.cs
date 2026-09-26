// <copyright file="PS2GradingTestsExtend.cs" company="UofU-CS3500">
//   Copyright 2024 UofU-CS3500. All rights reserved.
// </copyright>
// <authors> Wei an Huang </authors>
// <date> 2026-09-25 </date>

namespace GradingTestsExtend;

using Formula; // Change this using statement to use different formula implementations.

/// <summary>
///   <para>
///     Unit tests for the five PS4 additions to <see cref="Formula"/> that are
///     NOT covered by the official <c>PS2GradingTests.cs</c> (which only tests
///     the PS2-era constructor, <c>GetVariables</c>, and <c>ToString</c>):
///     <see cref="Formula.Equals(object?)"/>, <c>operator ==</c>, <c>operator !=</c>,
///     <see cref="Formula.GetHashCode"/>, and <see cref="Formula.Evaluate(Lookup)"/>.
///   </para>
///   <para>
///     Ten tests, two per method, chosen to cover the behavior that most easily
///     goes wrong: comparing by canonical form (not the original string),
///     safely handling <see langword="null"/> operands without throwing,
///     operator precedence and parentheses, and the two error paths
///     (division by zero, undefined variable) that return a
///     <see cref="FormulaError"/> instead of throwing.
///   </para>
/// </summary>
[TestClass]
public class PS2GradingTestsExtend
{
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

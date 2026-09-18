// <copyright file="DependencyGraphTests.cs" company="UofU-CS3500">
//   Copyright 2024 UofU-CS3500. All rights reserved.
// </copyright>
// <authors> Wei an Huang </authors>
// <date> 2026-09-18 </date>

namespace DependencyGraphTests;

using DependencyGraph;

// Tests the DependencyGraph class, including adding, removing,
// replacing, and retrieving dependency relationships.
[TestClass]
public class DependencyGraphTests
{
    // ==================== Empty Graph ====================
    
    [TestMethod]
    public void Size_NewGraph_IsZero()
    {
        DependencyGraph dg = new();
        Assert.AreEqual(0, dg.Size);
    }
    
    [TestMethod]
    public void HasDependents_UnknownNode_ReturnsFalse()
    {
        DependencyGraph dg = new();
        Assert.IsFalse(dg.HasDependents("a"));
    }
    
    [TestMethod]
    public void HasDependees_UnknownNode_ReturnsFalse()
    {
        DependencyGraph dg = new();
        Assert.IsFalse(dg.HasDependees("a"));
    }
    
    [TestMethod]
    public void GetDependents_UnknownNode_ReturnsEmpty()
    {
        DependencyGraph dg = new();
        List<string> result = new(dg.GetDependents("a"));
        Assert.IsEmpty(result);
    }

    [TestMethod]
    public void GetDependees_UnknownNode_ReturnsEmpty()
    {
        DependencyGraph dg = new();
        List<string> result = new(dg.GetDependees("a"));
        Assert.IsEmpty(result);
    }

    // ==================== AddDependency ====================
    
    [TestMethod]
    public void AddDependency_SinglePair_UpdatesBothDirections()
    {
        DependencyGraph dg = new();
        dg.AddDependency("a", "b");

        Assert.AreEqual(1, dg.Size);
        Assert.IsTrue(dg.HasDependents("a"));
        Assert.IsTrue(dg.HasDependees("b"));
        Assert.IsFalse(dg.HasDependees("a"));
        Assert.IsFalse(dg.HasDependents("b"));

        CollectionAssert.AreEquivalent(new List<string> { "b" }, new List<string>(dg.GetDependents("a")));
        CollectionAssert.AreEquivalent(new List<string> { "a" }, new List<string>(dg.GetDependees("b")));
    }
    
    [TestMethod]
    public void AddDependency_DuplicatePair_DoesNotIncreaseSize()
    {
        DependencyGraph dg = new();
        dg.AddDependency("a", "b");
        dg.AddDependency("a", "b");

        Assert.AreEqual(1, dg.Size);
        CollectionAssert.AreEquivalent(new List<string> { "b" }, new List<string>(dg.GetDependents("a")));
    }
    
    [TestMethod]
    public void AddDependency_SelfDependency_IsAllowed()
    {
        DependencyGraph dg = new();
        dg.AddDependency("d", "d");

        Assert.AreEqual(1, dg.Size);
        Assert.IsTrue(dg.HasDependents("d"));
        Assert.IsTrue(dg.HasDependees("d"));
        CollectionAssert.AreEquivalent(new List<string> { "d" }, new List<string>(dg.GetDependents("d")));
        CollectionAssert.AreEquivalent(new List<string> { "d" }, new List<string>(dg.GetDependees("d")));
    }
    
    [TestMethod]
    public void AddDependency_MultiplePairs_TracksFanOutAndFanIn()
    {
        DependencyGraph dg = new();

        dg.AddDependency("a", "b");
        dg.AddDependency("a", "c");

        dg.AddDependency("b", "d");
        dg.AddDependency("c", "d");

        Assert.AreEqual(4, dg.Size);
        CollectionAssert.AreEquivalent(new List<string> { "b", "c" }, new List<string>(dg.GetDependents("a")));
        CollectionAssert.AreEquivalent(new List<string> { "b", "c" }, new List<string>(dg.GetDependees("d")));
    }

    [TestMethod]
    public void AddDependency_SpreadsheetExample_MatchesDiagram()
    {
        DependencyGraph dg = new();

        // A1 = A2 + A3  -> A1 depends on A2 and A3
        dg.AddDependency("A2", "A1");
        dg.AddDependency("A3", "A1");

        // A2 = A3 * A4  -> A2 depends on A3 and A4
        dg.AddDependency("A3", "A2");
        dg.AddDependency("A4", "A2");

        Assert.AreEqual(4, dg.Size);

        CollectionAssert.AreEquivalent(new List<string> { "A2", "A3" }, new List<string>(dg.GetDependees("A1")));
        CollectionAssert.AreEquivalent(new List<string> { "A3", "A4" }, new List<string>(dg.GetDependees("A2")));
        CollectionAssert.AreEquivalent(new List<string> { "A1", "A2" }, new List<string>(dg.GetDependents("A3")));
        CollectionAssert.AreEquivalent(new List<string> { "A2" }, new List<string>(dg.GetDependents("A4")));

        Assert.IsFalse(dg.HasDependees("A3"));
        Assert.IsFalse(dg.HasDependees("A4"));
        Assert.IsFalse(dg.HasDependents("A1"));
    }

    // ==================== RemoveDependency ====================
    
    [TestMethod]
    public void RemoveDependency_ExistingPair_RemovesFromBothDirections()
    {
        DependencyGraph dg = new();
        dg.AddDependency("a", "b");
        dg.RemoveDependency("a", "b");

        Assert.AreEqual(0, dg.Size);
        Assert.IsFalse(dg.HasDependents("a"));
        Assert.IsFalse(dg.HasDependees("b"));
        Assert.IsEmpty(new List<string>(dg.GetDependents("a")));
        Assert.IsEmpty(new List<string>(dg.GetDependees("b")));
    }
    
    [TestMethod]
    public void RemoveDependency_NonExistentPair_IsNoOp()
    {
        DependencyGraph dg = new();
        dg.AddDependency("a", "b");

        dg.RemoveDependency("x", "y");

        Assert.AreEqual(1, dg.Size);
        CollectionAssert.AreEquivalent(new List<string> { "b" }, new List<string>(dg.GetDependents("a")));
    }
    
    [TestMethod]
    public void RemoveDependency_OnEmptyGraph_IsNoOp()
    {
        DependencyGraph dg = new();
        dg.RemoveDependency("a", "b");
        Assert.AreEqual(0, dg.Size);
    }
    
    [TestMethod]
    public void RemoveDependency_OneOfMany_LeavesOthersIntact()
    {
        DependencyGraph dg = new();
        dg.AddDependency("a", "b");
        dg.AddDependency("a", "c");

        dg.RemoveDependency("a", "b");

        Assert.AreEqual(1, dg.Size);
        CollectionAssert.AreEquivalent(new List<string> { "c" }, new List<string>(dg.GetDependents("a")));
        Assert.IsTrue(dg.HasDependents("a"));
        Assert.IsFalse(dg.HasDependees("b"));
        Assert.IsTrue(dg.HasDependees("c"));
    }

    // ==================== ReplaceDependents ====================
    
    [TestMethod]
    public void ReplaceDependents_SwapsOldForNew()
    {
        DependencyGraph dg = new();
        dg.AddDependency("a", "b");
        dg.AddDependency("a", "c");

        dg.ReplaceDependents("a", new List<string> { "x", "y" });

        CollectionAssert.AreEquivalent(new List<string> { "x", "y" }, new List<string>(dg.GetDependents("a")));

        Assert.IsFalse(dg.HasDependees("b"));
        Assert.IsFalse(dg.HasDependees("c"));

        CollectionAssert.AreEquivalent(new List<string> { "a" }, new List<string>(dg.GetDependees("x")));
        CollectionAssert.AreEquivalent(new List<string> { "a" }, new List<string>(dg.GetDependees("y")));

        Assert.AreEqual(2, dg.Size);
    }

    [TestMethod]
    public void ReplaceDependents_WithEmptyCollection_RemovesAll()
    {
        DependencyGraph dg = new();
        dg.AddDependency("a", "b");
        dg.AddDependency("a", "c");

        dg.ReplaceDependents("a", new List<string>());

        Assert.AreEqual(0, dg.Size);
        Assert.IsFalse(dg.HasDependents("a"));
        Assert.IsFalse(dg.HasDependees("b"));
        Assert.IsFalse(dg.HasDependees("c"));
    }
    
    [TestMethod]
    public void ReplaceDependents_OnNodeWithNoPriorDependents_AddsNew()
    {
        DependencyGraph dg = new();

        dg.ReplaceDependents("a", new List<string> { "b", "c" });

        Assert.AreEqual(2, dg.Size);
        CollectionAssert.AreEquivalent(new List<string> { "b", "c" }, new List<string>(dg.GetDependents("a")));
    }
    
    [TestMethod]
    public void ReplaceDependents_WithSameSetItReturned_IsStable()
    {
        DependencyGraph dg = new();
        dg.AddDependency("a", "b");
        dg.AddDependency("a", "c");

        IEnumerable<string> current = dg.GetDependents("a");
        dg.ReplaceDependents("a", current);

        Assert.AreEqual(2, dg.Size);
        CollectionAssert.AreEquivalent(new List<string> { "b", "c" }, new List<string>(dg.GetDependents("a")));
    }

    // ==================== ReplaceDependees ====================
    
    [TestMethod]
    public void ReplaceDependees_SwapsOldForNew()
    {
        DependencyGraph dg = new();
        dg.AddDependency("b", "a");
        dg.AddDependency("c", "a");

        dg.ReplaceDependees("a", new List<string> { "x", "y" });

        CollectionAssert.AreEquivalent(new List<string> { "x", "y" }, new List<string>(dg.GetDependees("a")));

        Assert.IsFalse(dg.HasDependents("b"));
        Assert.IsFalse(dg.HasDependents("c"));

        CollectionAssert.AreEquivalent(new List<string> { "a" }, new List<string>(dg.GetDependents("x")));
        CollectionAssert.AreEquivalent(new List<string> { "a" }, new List<string>(dg.GetDependents("y")));

        Assert.AreEqual(2, dg.Size);
    }
    
    [TestMethod]
    public void ReplaceDependees_WithEmptyCollection_RemovesAll()
    {
        DependencyGraph dg = new();
        dg.AddDependency("b", "a");
        dg.AddDependency("c", "a");

        dg.ReplaceDependees("a", new List<string>());

        Assert.AreEqual(0, dg.Size);
        Assert.IsFalse(dg.HasDependees("a"));
        Assert.IsFalse(dg.HasDependents("b"));
        Assert.IsFalse(dg.HasDependents("c"));
    }
    
    [TestMethod]
    public void ReplaceDependees_OnNodeWithNoPriorDependees_AddsNew()
    {
        DependencyGraph dg = new();

        dg.ReplaceDependees("a", new List<string> { "b", "c" });

        Assert.AreEqual(2, dg.Size);
        CollectionAssert.AreEquivalent(new List<string> { "b", "c" }, new List<string>(dg.GetDependees("a")));
    }

    // ==================== Returned Collections ====================
    
    [TestMethod]
    public void GetDependents_ReturnedCollectionIsIndependentCopy()
    {
        DependencyGraph dg = new();
        dg.AddDependency("a", "b");

        HashSet<string> snapshot = new(dg.GetDependents("a"));
        snapshot.Add("z");
        snapshot.Remove("b");

        CollectionAssert.AreEquivalent(new List<string> { "b" }, new List<string>(dg.GetDependents("a")));
    }

    [TestMethod]
    public void GetDependees_ReturnedCollectionIsIndependentCopy()
    {
        DependencyGraph dg = new();
        dg.AddDependency("a", "b");

        HashSet<string> snapshot = new(dg.GetDependees("b"));
        snapshot.Add("z");
        snapshot.Remove("a");

        CollectionAssert.AreEquivalent(new List<string> { "a" }, new List<string>(dg.GetDependees("b")));
    }

    // ==================== Stress Test ====================
    
    [TestMethod]
    [Timeout( 2000, CooperativeCancellation = true)]  // 2 second run time limit
    public void StressTest()
    {
        DependencyGraph dg = new();

        // A bunch of strings to use
        const int size = 200;
        string[] letters = new string[size];
        for ( int i = 0; i < size; i++ )
        {
            letters[i] = string.Empty + ( (char) ( 'a' + i ) );
        }

        // The correct answers
        HashSet<string>[] dependents = new HashSet<string>[size];
        HashSet<string>[] dependees = new HashSet<string>[size];
        for ( int i = 0; i < size; i++ )
        {
            dependents[i] = [];
            dependees[i] = [];
        }

        // Add a bunch of dependencies
        for ( int i = 0; i < size; i++ )
        {
            for ( int j = i + 1; j < size; j++ )
            {
                dg.AddDependency( letters[i], letters[j] );
                dependents[i].Add( letters[j] );
                dependees[j].Add( letters[i] );
            }
        }

        // Remove a bunch of dependencies
        for ( int i = 0; i < size; i++ )
        {
            for ( int j = i + 4; j < size; j += 4 )
            {
                dg.RemoveDependency( letters[i], letters[j] );
                dependents[i].Remove( letters[j] );
                dependees[j].Remove( letters[i] );
            }
        }

        // Add some back
        for ( int i = 0; i < size; i++ )
        {
            for ( int j = i + 1; j < size; j += 2 )
            {
                dg.AddDependency( letters[i], letters[j] );
                dependents[i].Add( letters[j] );
                dependees[j].Add( letters[i] );
            }
        }

        // Remove some more
        for ( int i = 0; i < size; i += 2 )
        {
            for ( int j = i + 3; j < size; j += 3 )
            {
                dg.RemoveDependency( letters[i], letters[j] );
                dependents[i].Remove( letters[j] );
                dependees[j].Remove( letters[i] );
            }
        }

        // Make sure everything is right
        for ( int i = 0; i < size; i++ )
        {
            Assert.IsTrue( dependents[i].SetEquals( new HashSet<string>( dg.GetDependents( letters[i] ) ) ) );
            Assert.IsTrue( dependees[i].SetEquals( new HashSet<string>( dg.GetDependees( letters[i] ) ) ) );
        }
    }
}

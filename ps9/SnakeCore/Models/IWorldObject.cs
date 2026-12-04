// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
namespace SnakeCore.Models;

/// <summary>A typed server object identified within its own object category.</summary>
public interface IWorldObject
{
    /// <summary>Identifier assigned by the server within this object category.</summary>
    int ID { get; }
}

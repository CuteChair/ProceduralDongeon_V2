using UnityEngine;

[CreateAssetMenu(fileName = "GenerationTypeData", menuName = "Scriptable Objects/GenerationTypeData")]
public class GenerationTypeData : ScriptableObject
{
    //Room counts
    public int MinRoomCount;
    public int MaxRoomCount;


    //Dead Ends
    public int MaxAllowedDeadEnds;
    public int MinAllowedDeadEnds;


    //Intersections
    public int MaxAllowedIntersections;
    public int MinAllowedIntersections;


    //Hallways
    public int MaxAllowedHallways;
    public int MinAllowedHallways;
}

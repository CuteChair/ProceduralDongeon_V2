using UnityEngine;

public class HallwayRules : MonoBehaviour
{
    /*
     * Scripts that handles the different hallway rules
     * and stores data about them.
     * 
     * these rules apply to all roomTypes that are matching the hallway category 
     * without necesserly being hallways directly
     * 
     * ex : intersections count as hallways
     */

    [SerializeField]
    private int _succeedingHallwaysLimit;

    [SerializeField]
    private int _maximumHallwayAllowed;

    [SerializeField]
    private int _currentHallwayCount;

    public bool CanPlaceHallwayHere(RoomInstance anchorRoom, RoomInstance candidateRoom)
    {
        if (HasReachedMaxHallway()) //Cannot place an hallway, return false automatically
        {
            return false;
        }

        if (anchorRoom.RoomCategory != RoomCategories.HALLWAY || anchorRoom.RoomCategory != RoomCategories.INTERSECTION) //Can directly try to place an Hallway if the anchorRoom isnt part of the hallway / intersection family
        {
            return true;
        }

        switch (candidateRoom.RoomCategory)
        {
            case RoomCategories.HALLWAY:

                return CheckingHallwayLink(anchorRoom, candidateRoom);

            case RoomCategories.INTERSECTION:

                break;
        }

        return true;
    }
    private bool CheckingHallwayLink(RoomInstance anchorRoom, RoomInstance candidateRoom)
    {
        //the goal is to check the current anchor room's connection link.
        //if it goes over the limit amount, then an hallway cannot be placed there.
        //else the hallway can be placed and we add the achorRoom connectionLink amount to the candidate's.

        if (anchorRoom.ConnectionLink >= _succeedingHallwaysLimit) //Cannot place hallway if max succeeding is reached
        {
            return false;
        }

        AddToChainLinkCount(anchorRoom, candidateRoom);

        return true;
    }

    private bool CheckingIntersectionLink(RoomInstance anchorRoom, RoomInstance candidateRoom)
    {
        if (anchorRoom.RoomCategory != RoomCategories.INTERSECTION)

        return true;
    }

    private void AddToChainLinkCount(RoomInstance anchorRoom, RoomInstance candidateRoom)
    {
        candidateRoom.ConnectionLink += anchorRoom.ConnectionLink;
    }
    private bool HasReachedMaxHallway()
    {
        if (_currentHallwayCount >= _maximumHallwayAllowed)
        {
            return true;
        }

        return false;
    }
}

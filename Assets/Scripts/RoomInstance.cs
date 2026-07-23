using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class RoomInstance : MonoBehaviour
{

    /// <summary>
    /// Script that contains data about rooms : 
    /// 
    /// - Which TileConnectors this room possesses
    /// - The current orientation of the room
    /// 
    /// This script should be used to get intel rather then do stuff
    /// </summary>

    public Direction DefaultDirection;

    public Direction CurrentDirection;

    public RoomType TypeOfRoom;
    public List<RoomCategoriesTags> SerializedTagsList = new List<RoomCategoriesTags>();

    public HashSet<RoomCategoriesTags> RoomTags;
    
    public List<DoorTileInstance> AvailableTileConnectorsArray = new List<DoorTileInstance>();

    public bool IsRoomOverlaping = false;

    public int ConnectionLink = 1; //set to 1 as default since the room itself counts towards the connections



    private void Awake()
    {
        CurrentDirection = DefaultDirection;

        RoomTags = new HashSet<RoomCategoriesTags>(SerializedTagsList);
    }

    private void OnEnable()
    {
        GeneratingProcess.OnChangedDirection += AdjustRoomPosition;
    }

    private void OnDisable()
    {
        GeneratingProcess.OnChangedDirection -= AdjustRoomPosition;
    }

    private void AdjustRoomPosition(RoomInstance thisRoom, float rotationToConvert)
    {
        if (thisRoom != this)
        {
            return;
        }

        switch (rotationToConvert)
        {
            case 0f: CurrentDirection = Direction.NORTH; break; 
            case 90f: CurrentDirection = Direction.EAST; break; 
            case 180f: CurrentDirection = Direction.SOUTH; break; 
            case 270f: CurrentDirection = Direction.WEST; break; 
        }

        print($"Adjusted {this.gameObject.name} Direction to : {CurrentDirection}");

    }


    //private void UpdateRoomsAvailableAnchorTiles(RoomInstance thisRoom, DoorTileInstance thisTile)
    //{
    //    if (thisRoom != this)
    //    {
    //        return ;
    //    }

    //    AvailableTileConnectorsArray.Remove(thisTile);
    //}

    public bool IsRoomStillAvailable()
    {
        if (AvailableTileConnectorsArray.Count == 0)
        {
            return false;
        }

        return true;
    }

    private void OnTriggerStay(Collider other)
    {
        IsRoomOverlaping = true;
    }

    private void OnTriggerExit(Collider other)
    {
        IsRoomOverlaping = false;
    }

    //public void OnDebugPressed(InputAction.CallbackContext ctx)
    //{
    //    if (ctx.canceled)
    //    {
    //        Direction tempDir = (Direction)(((int)CurrentDirection + 1) % 4);
    //        CurrentDirection = tempDir;

    //        print("New Room Direction : " + CurrentDirection);

    //        foreach (GameObject tileConnector in TileConnectorsArray)
    //        {
    //            if (tileConnector.TryGetComponent<DoorTileInstance>(out DoorTileInstance doorTileData))
    //            {
    //                print($"{tileConnector.name}'s direction : {DirectionHelper.GetTileDirectionBasedOnRoomDirection(doorTileData.DefaultDirection, CurrentDirection)}");
    //            }
    //        }

    //        float currYRot = transform.localRotation.eulerAngles.y;

    //        print("Current y rotation : " + currYRot);

    //        float rotAmount = (currYRot + 90f) % 360;

    //        print("New rotation value : " + rotAmount);

    //        transform.rotation = Quaternion.Euler(0, rotAmount, 0); 

    //    }
    //}

}

public static class RoomInstancePlacementHelper
{

    public static Vector3 OffSetPosition(Vector3 currentPos, Vector3 diff)
    {
        Vector3 offSetPos = currentPos + diff;

        return offSetPos;
    }
    public static Vector3 DifferenceBetweenRoomOriginAndAnchorPoint(Vector3 origin, Vector3 anchorPoint)
    {
        Vector3 diff = origin - anchorPoint;

        return diff;
    }
}

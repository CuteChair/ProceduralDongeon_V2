
using System.Collections;
using UnityEngine;
using System.Collections.Generic;
using System;
public class GeneratingProcess : MonoBehaviour
{
    public static event Action<RoomInstance, float> OnChangedDirection;


    [SerializeField]
    private GameObject[] _availableStartingRooms;

    [SerializeField]
    private GameObject[] _availableRooms;

    [SerializeField]
    private List<RoomInstance> _generatedRoomRefs = new List<RoomInstance>();
    public GenerationPocessState CurrentGenerationState { get; private set; }


    private RoomInstance        _currentAnchorRoom;
    private DoorTileInstance    _currentAnchorTile;
    private RoomInstance        _currentCandidateRoomInstance;
    private GameObject          _currentCandidateRoomObject;

    private Vector3             _finalConnectionPoint;

    

    private void Awake()
    {
        StartCoroutine(GeneratingCoroutine(2f));
    }
    private void GenerateStartingRoom()
    {
        CurrentGenerationState = GenerationPocessState.GENERATING_STARTING_ROOM;
       
        if (_generatedRoomRefs.Count == 0)
        {
            float rotationAmout = DirectionHelper.GetRandomQuaternionEuler();

            GameObject newRoom = Instantiate(_availableStartingRooms[0], Vector3.zero, Quaternion.Euler(0f, rotationAmout, 0f));

            

            if (newRoom.TryGetComponent<RoomInstance>(out RoomInstance roomInstanceRef))
            {
                OnChangedDirection?.Invoke(roomInstanceRef, rotationAmout);

                _generatedRoomRefs.Add(roomInstanceRef);     
            }    
        }
    }

    private void FindNewAnchorPoint()
    {
        CurrentGenerationState = GenerationPocessState.FINDING_NEXT_ANCHOR_POINT;

        RoomInstance newRoomInstance = _generatedRoomRefs[RandomnessHelper.GetRandomFromList(0, _generatedRoomRefs.Count)];

        DoorTileInstance[] newCandidatesTiles = newRoomInstance.TileConnectorsArray;

        DoorTileInstance selectedTileRef = newCandidatesTiles[RandomnessHelper.GetRandomFromList(0, newCandidatesTiles.Length)];

        print($"Selected Tile Script Reference : {selectedTileRef}");

        print($"Selected Tile Object Reference : {selectedTileRef.gameObject.name}");

        _currentAnchorRoom = newRoomInstance;
        _currentAnchorTile = selectedTileRef;

        
    }

    private void FindNextRoomCandidate()
    {
        CurrentGenerationState = GenerationPocessState.SELECTING_NEXT_ROOM_CANDIDATE;

        GameObject newRoom = _availableRooms[RandomnessHelper.GetRandomFromList(0, _availableRooms.Length)];

        if (newRoom.TryGetComponent<RoomInstance>(out RoomInstance roomInstanceRef))
        {
            _currentCandidateRoomObject = newRoom;
            _currentCandidateRoomInstance = roomInstanceRef;
            
            print("Next candidate room : " + newRoom.name);
        }

    }

    private void GenerateTestRoom()
    {
        CurrentGenerationState = GenerationPocessState.TRYING_PLACEMENT;

        //1) Create room at anchorPoint

        GameObject newRoom = Instantiate(_currentCandidateRoomObject, _currentAnchorTile.ConnectionTileSnapPoint.position, Quaternion.identity);

        //2) Check if the candidate room has a matching anchor tile

        Direction directionToMatch = DirectionHelper.GetOppositeDirection(DirectionHelper.GetTileDirectionBasedOnRoomDirection(_currentAnchorTile.DefaultDirection, _currentAnchorRoom.CurrentDirection));

        print("Direction to match = : " + directionToMatch);


        LookForMatchingAnchorTileDirection(directionToMatch);
    }

    private void LookForMatchingAnchorTileDirection(Direction directionToMatch)
    {
        bool found = false;

        DoorTileInstance[] tileInstancesRef = _currentCandidateRoomInstance.TileConnectorsArray;

        DoorTileInstance selectedTileInstance = null;

       for (int i = 0; i < tileInstancesRef.Length; i++)
        {

            Direction directionToCompare = DirectionHelper.GetTileDirectionBasedOnRoomDirection(
                tileInstancesRef[i].DefaultDirection, _currentCandidateRoomInstance.CurrentDirection);

            if (directionToCompare == directionToMatch)
            {
                found = true;  

                selectedTileInstance = tileInstancesRef[i];

                break;
            }
        }

       if (!found)
        {

            print("No matching direction");

            return;
        }


        print("Found matching tile : " + selectedTileInstance);


    }

    private IEnumerator GeneratingCoroutine(float stepIntervals)
    {

        GenerateStartingRoom();

        yield return new WaitForSeconds(stepIntervals);

        FindNewAnchorPoint();

        yield return new WaitForSeconds(stepIntervals);

        FindNextRoomCandidate();

        yield return new WaitForSeconds(stepIntervals);

        GenerateTestRoom();
    }
}
public enum GenerationPocessState
{
    GENERATING_STARTING_ROOM,               //Happens only once 

    //--------------------------------------------------------

    FINDING_NEXT_ANCHOR_POINT,              //Finding next connexion point 
    SELECTING_NEXT_ROOM_CANDIDATE,          //Selecting new room to place at connexion point
    //MAPPING_NEW_ROOM_PLACEMENT,           //Mental map of rooms, verifying if room can theorically be placed there
    TRYING_PLACEMENT,
    PLACING_ROOM,                           //Physically creating new room

    //---------------------------------------------------------

    GENERATION_COMPLETE,
    GENERATION_FAILED
}
public static class RandomnessHelper
{
    public static int GetRandomFromList(int min, int max)
    {
        int selected = UnityEngine.Random.Range(min, max);

        return selected;
    }
}

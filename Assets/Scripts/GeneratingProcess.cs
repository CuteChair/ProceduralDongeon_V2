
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



    /// <summary>
    /// Fields for two rooms (A & B)
    /// 
    /// - A -> The room from where the connection is made
    /// 
    /// - B -> The room that tries to coonect with A
    /// </summary>
            

    //(A) The script reference to the room from where the connexion will be made
    private RoomInstance        _currentAnchorRoom; 

    //(A) The script reference to the DoorTile from where the connexion will be made
    private DoorTileInstance    _currentAnchorTile;

    //(A) The direction established by the anchorTile
    private Direction           _currentDirectionToMatch;

    //(B) The object from the array that serves as blueprint for new instances
    private GameObject          _candidateRoomToInstanciate; 

    //(B) The script reference to the Candidate Room that tries to connect
    private RoomInstance        _currentCandidateRoomInstance;

    //(B) The object of Candidate Room that tries to connect
    private GameObject          _currentCandidateRoomObject;


    //(B) The script reference to the Candidate Room's selected door tile that tries to connect
    private DoorTileInstance    _currentCandidateDoorTileInstance;



    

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

        print("Next candidate room : " + newRoom.name);

        _candidateRoomToInstanciate = newRoom;

    }

    private void GenerateTestRoom()
    {
        CurrentGenerationState = GenerationPocessState.TRYING_PLACEMENT;

        //1) Create room at anchorPoint

        GameObject newRoom = Instantiate(_candidateRoomToInstanciate, _currentAnchorTile.ConnectionTileSnapPoint.position, Quaternion.identity);

        if (newRoom.TryGetComponent<RoomInstance>(out RoomInstance roomInstanceRef))
        {
            _currentCandidateRoomObject = newRoom;
            _currentCandidateRoomInstance = roomInstanceRef;
        }

        //2) Check if the candidate room has a matching anchor tile

        _currentDirectionToMatch = DirectionHelper.GetOppositeDirection(DirectionHelper.GetTileDirectionBasedOnRoomDirection(_currentAnchorTile.DefaultDirection, _currentAnchorRoom.CurrentDirection));

        print("Direction to match = : " + _currentDirectionToMatch);


       // LookForMatchingAnchorTileDirection(_currentDirectionToMatch);
    }

    private bool LookForMatchingAnchorTileDirection(Direction directionToMatch)
    {
        bool found = false;

        DoorTileInstance[] tileInstancesRef = _currentCandidateRoomInstance.TileConnectorsArray;

       for (int i = 0; i < tileInstancesRef.Length; i++)
        {

            Direction directionToCompare = DirectionHelper.GetTileDirectionBasedOnRoomDirection(
                tileInstancesRef[i].DefaultDirection, _currentCandidateRoomInstance.CurrentDirection);

            if (directionToCompare == directionToMatch)
            {
                found = true;  

                _currentCandidateDoorTileInstance = tileInstancesRef[i];

                break;
            }
        }

       if (!found)
        {

            print("No matching direction");

            return false;
        }


        print("Found matching tile : " + _currentCandidateDoorTileInstance);

        return true;


    }

    private void ForceMatchingAnchor()
    {
        //1) Select a door to force match

        int selectedIndex = RandomnessHelper.GetRandomFromList(0, _currentCandidateRoomInstance.TileConnectorsArray.Length);

        _currentCandidateDoorTileInstance = _currentCandidateRoomInstance.TileConnectorsArray[selectedIndex];

        print($"Forcing tile : {_currentCandidateDoorTileInstance}");


        //2) Solve the amount of rotation needed to match the required direction

        float rotationAmout = DirectionHelper.SolveNeededRotationAmount(_currentDirectionToMatch, _currentCandidateDoorTileInstance.DefaultDirection);

        //3) Apply new Rotation

        _currentCandidateRoomObject.transform.rotation = Quaternion.Euler(0f, rotationAmout, 0f);

        OnChangedDirection?.Invoke(_currentCandidateRoomInstance, rotationAmout);
    }

    private void TestingNewRoomPlacement()
    {
        Vector3 currentRoomPosition = _currentCandidateRoomObject.transform.position;

        print($"Current Candidate Room Position : {currentRoomPosition}");

        Vector3 neededOffset = RoomInstancePlacementHelper.DifferenceBetweenRoomOriginAndAnchorPoint(currentRoomPosition, _currentCandidateDoorTileInstance.ConnectionTileSnapPoint.position);

        print($"Needed offset : {neededOffset}");

        Vector3 newRoomPosition = currentRoomPosition + neededOffset;

        print($"Solved new position : {newRoomPosition}");

        _currentCandidateRoomObject.transform.position = newRoomPosition;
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

        yield return new WaitForSeconds(stepIntervals);

        if (LookForMatchingAnchorTileDirection(_currentDirectionToMatch))
        {
            yield return new WaitForSeconds(stepIntervals);

            print("Trying new room placement");

            TestingNewRoomPlacement();
        }
        else
        {
            yield return new WaitForSeconds(stepIntervals);

            print("Forcing candidate Anchor");

            ForceMatchingAnchor();

            yield return new WaitForSeconds(stepIntervals);

            LookForMatchingAnchorTileDirection(_currentDirectionToMatch);

            yield return new WaitForSeconds(stepIntervals);

            TestingNewRoomPlacement();

        }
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

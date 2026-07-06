
using System.Collections;
using UnityEngine;
using System.Collections.Generic;
using System;
using JetBrains.Annotations;
public class GeneratingProcess : MonoBehaviour
{
    public static event Action<RoomInstance, float> OnChangedDirection;

    [SerializeField]
    private GameObject[] _availableStartingRooms;

    [SerializeField]
    private GameObject[] _availableRooms;

    public List<RoomInstance> GeneratedRoomRefs = new List<RoomInstance>();
    public GenerationPocessState CurrentGenerationState { get; private set; }

    public int AmountOfRoomsToCreate; 
    public int RoomCounter;

    private int _successGenerations = 0;
    private int _failGenerations = 0;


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
        StartCoroutine(GeneratingCoroutine(0.2f));
    }
    private void GenerateStartingRoom()
    {
        CurrentGenerationState = GenerationPocessState.GENERATING_STARTING_ROOM;
       
        if (GeneratedRoomRefs.Count == 0)
        {
            float rotationAmout = DirectionHelper.GetRandomQuaternionEuler();

            GameObject newRoom = Instantiate(_availableStartingRooms[0], Vector3.zero, Quaternion.Euler(0f, rotationAmout, 0f));

            

            if (newRoom.TryGetComponent<RoomInstance>(out RoomInstance roomInstanceRef))
            {
                OnChangedDirection?.Invoke(roomInstanceRef, rotationAmout);

                GeneratedRoomRefs.Add(roomInstanceRef);     
            }    
        }
    }

    private void FindNewAnchorPoint()
    {
        CurrentGenerationState = GenerationPocessState.FINDING_NEXT_ANCHOR_POINT;

        RoomInstance newRoomInstance = GeneratedRoomRefs[RandomnessHelper.GetRandomFromList(0, GeneratedRoomRefs.Count)];

        List<DoorTileInstance> newCandidatesTiles = newRoomInstance.AvailableTileConnectorsArray;

        DoorTileInstance selectedTileRef = newCandidatesTiles[RandomnessHelper.GetRandomFromList(0, newCandidatesTiles.Count)];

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

        List<DoorTileInstance> tileInstancesRef = _currentCandidateRoomInstance.AvailableTileConnectorsArray;

       for (int i = 0; i < tileInstancesRef.Count; i++)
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

        int selectedIndex = RandomnessHelper.GetRandomFromList(0, _currentCandidateRoomInstance.AvailableTileConnectorsArray.Count);

        _currentCandidateDoorTileInstance = _currentCandidateRoomInstance.AvailableTileConnectorsArray[selectedIndex];

        print($"Forcing tile : {_currentCandidateDoorTileInstance}");


        //2) Solve the amount of rotation needed to match the required direction

        float rotationAmout = DirectionHelper.SolveNeededRotationAmount(_currentDirectionToMatch, _currentCandidateDoorTileInstance.DefaultDirection);

        //3) Apply new Rotation

        _currentCandidateRoomObject.transform.rotation = Quaternion.Euler(0f, rotationAmout, 0f);


        //For now just add to the list of generated rooms ,
        //later will need to verify if the room is overlaping another one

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

        //if (_currentCandidateRoomInstance.IsRoomOverlaping)
        //{
        //    CurrentGenerationState = GenerationPocessState.GENERATION_FAILED;
        //    print("GenerationFailed");
        //    GeneratedRoomRefs.Add(_currentCandidateRoomInstance);
        //}
        //else
        //{
        //    CurrentGenerationState = GenerationPocessState.GENERATION_COMPLETE;
        //    print("Generation succeded");
        //    GeneratedRoomRefs.Add(_currentCandidateRoomInstance);
        //}
               
    }

    private GenerationPocessState CheckIfValidPlacement()
    {
        if (_currentCandidateRoomInstance.IsRoomOverlaping)
        {
            return GenerationPocessState.GENERATION_FAILED;
        }

        return GenerationPocessState.GENERATION_COMPLETE;
    }
    private void UpdateRoomsAvailableTiles()
    {
        _currentAnchorRoom.AvailableTileConnectorsArray.Remove(_currentAnchorTile);
        _currentCandidateRoomInstance.AvailableTileConnectorsArray.Remove(_currentCandidateDoorTileInstance);

        CheckForUpdatedRoomAvailabilities();

    }

    private void CheckForUpdatedRoomAvailabilities()
    {
        if (!_currentAnchorRoom.IsRoomStillAvailable())
        {
            GeneratedRoomRefs.Remove(_currentAnchorRoom);
        }

        if (!_currentCandidateRoomInstance.IsRoomStillAvailable())
        {
            GeneratedRoomRefs.Remove(_currentCandidateRoomInstance);
        }


        ResetValues();

    }

    private void ResetValues()
    {

        _currentAnchorRoom = null;
        _currentAnchorTile = null;
        _currentDirectionToMatch = Direction.NORTH;
        _candidateRoomToInstanciate = null;
        _currentCandidateRoomInstance = null;
        _currentCandidateRoomObject = null;
        _currentCandidateDoorTileInstance = null;
              
    }

    private IEnumerator GeneratingCoroutine(float stepIntervals)
    {

        GenerateStartingRoom();

        while (true)
        {

            if (RoomCounter >= AmountOfRoomsToCreate)
            {
                print("Generations that have succeded : " + _successGenerations);
                print("Generations that have failed : " + _failGenerations);

                yield break;
            }

            do
            {

                print("Starting generation : " + RoomCounter);

                yield return new WaitForSeconds(stepIntervals);

                FindNewAnchorPoint();

                yield return new WaitForSeconds(stepIntervals);

                FindNextRoomCandidate();

                yield return new WaitForSeconds(stepIntervals);

                GenerateTestRoom();

                yield return new WaitForSeconds(stepIntervals);

                if (!LookForMatchingAnchorTileDirection(_currentDirectionToMatch))
                {
                    yield return new WaitForSeconds(stepIntervals);

                    print("Forcing candidate Anchor");

                    ForceMatchingAnchor();

                    yield return new WaitForSeconds(stepIntervals);

                    LookForMatchingAnchorTileDirection(_currentDirectionToMatch);
                }

                TestingNewRoomPlacement();

                yield return new WaitForSeconds(stepIntervals);

                CurrentGenerationState = CheckIfValidPlacement();

                if (CurrentGenerationState == GenerationPocessState.GENERATION_FAILED)
                {
                    print("Generation failed");

                    Destroy(_currentCandidateRoomObject);

                    ResetValues();

                    _failGenerations++;
                }
                else
                {
                    print("Generation Succeded");
                    _successGenerations++;
                }

            } while (CurrentGenerationState == GenerationPocessState.GENERATION_FAILED);

                GeneratedRoomRefs.Add(_currentCandidateRoomInstance);

                //if (LookForMatchingAnchorTileDirection(_currentDirectionToMatch))
                //{
                //    yield return new WaitForSeconds(stepIntervals);

                //    print("Trying new room placement");

                //    TestingNewRoomPlacement();
                //}
                //else
                //{
                //    yield return new WaitForSeconds(stepIntervals);

                //    print("Forcing candidate Anchor");

                //    ForceMatchingAnchor();

                //    yield return new WaitForSeconds(stepIntervals);

                //    LookForMatchingAnchorTileDirection(_currentDirectionToMatch);

                //    yield return new WaitForSeconds(stepIntervals);

                //    TestingNewRoomPlacement();

                //}



                UpdateRoomsAvailableTiles();

            RoomCounter++;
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

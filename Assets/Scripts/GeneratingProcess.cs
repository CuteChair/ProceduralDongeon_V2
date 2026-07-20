
using System.Collections;
using UnityEngine;
using System.Collections.Generic;
using System;
using JetBrains.Annotations;
using Unity.VisualScripting;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
public class GeneratingProcess : MonoBehaviour
{
    public static event Action<RoomInstance, float> OnChangedDirection;

    [SerializeField]
    private GameObject[] _availableStartingRooms;

    [SerializeField]
    private GameObject[] _availableRooms;

    public List<RoomInstance> GeneratedRoomRefs = new List<RoomInstance>();

    public GenerationProcessState CurrentGenerationState; //{ get; private set; }
    public GenerationProcessStatus CurrentGenerationStatus { get; private set; }

    public int AmountOfRoomsToCreate;
    public int RoomCounter;

    private int _successGenerations = 0;
    private int _failGenerations = 0;

    //private bool _didGenerationFailed = false;


    /// <summary>
    /// Fields for two rooms (A & B)
    /// 
    /// - A -> The room from where the connection is made
    /// 
    /// - B -> The room that tries to coonect with A
    /// </summary>


    //(A) The script reference to the room from where the connexion will be made
    [SerializeField]
    private RoomInstance _currentAnchorRoom;

    //(A) The script reference to the DoorTile from where the connexion will be made
    [SerializeField]
    private DoorTileInstance _currentAnchorTile;

    //(A) The direction established by the anchorTile
    [SerializeField]
    private Direction _currentDirectionToMatch;

    //(B) The object from the array that serves as blueprint for new instances
    [SerializeField]
    private GameObject _candidateRoomToInstanciate;

    //(B) The script reference to the Candidate Room that tries to connect
    [SerializeField]
    private RoomInstance _currentCandidateRoomInstance;

    //(B) The object of Candidate Room that tries to connect
    [SerializeField]
    private GameObject _currentCandidateRoomObject;


    //(B) The script reference to the Candidate Room's selected door tile that tries to connect
    [SerializeField]
    private DoorTileInstance _currentCandidateDoorTileInstance;





    private void Awake()
    {
        //StartCoroutine(GeneratingCoroutine(0.1f));
        GenerateStartingRoom();
        CurrentGenerationStatus = GenerationProcessStatus.STATUS_GENERATING;
    }

    public void NextGenerationStep(InputAction.CallbackContext ctx)
    {
        if (ctx.canceled)
        {
            GenerationProcessState newState = (GenerationProcessState)(((int)CurrentGenerationState + 1)%6);

            CurrentGenerationState = newState;

            print("Switch to : " + CurrentGenerationState);
        }
    }

    //public void PreviousGenerationStep(InputAction.CallbackContext ctx)
    //{
    //    if (ctx.canceled)
    //    {
    //        GenerationPocessState newState = (GenerationPocessState)(((int)CurrentGenerationState - 1);

    //        CurrentGenerationState = newState;

    //        print("Switch to : " + CurrentGenerationState);
    //    }
    //}
    public void OnExecuteCurrentGenerationStep(InputAction.CallbackContext ctx)
    {
        if (ctx.canceled)
        {

            switch (CurrentGenerationState)
            {

                case GenerationProcessState.FINDING_NEXT_ANCHOR_POINT:

                    print("FINDING_NEXT_ANCHOR_POINT");

                    FindNewAnchorPoint();

                    break;

                case GenerationProcessState.SELECTING_NEXT_ROOM_CANDIDATE:

                    print("SELECTING_NEXT_ROOM_CANDIDATE");

                    FindNextRoomCandidate();

                    break;

                case GenerationProcessState.GENERATING_TEST_ROOM:

                    print("GENERATING_TEST_ROOM");

                    GenerateTestRoom();

                    break;

                case GenerationProcessState.VERIFY_ROOM_ORIENTATION:

                    print("VERIFY_ROOM_ORIENTATION");

                    if (!LookForMatchingAnchorTileDirection(_currentDirectionToMatch))
                    {
                        ForceMatchingAnchor();
                    }

                    LookForMatchingAnchorTileDirection(_currentDirectionToMatch);

                    break;

                case GenerationProcessState.CORRECT_ROOM_PLACEMENT:

                    TestingNewRoomPlacement();

                    break;

                case GenerationProcessState.VERIFY_ROOM_PLACEMENT:

                    print("VERIFY_ROOM_PLACEMENT");

                    CheckIfValidPlacement();

                    if (CurrentGenerationStatus == GenerationProcessStatus.STATUS_FAILED)
                    {
                        print("ROOM PLACEMENT STATUS : FAILED");

                        Destroy(_currentCandidateRoomObject);
                    }
                    if (CurrentGenerationStatus == GenerationProcessStatus.STATUS_COMPLETE)
                    {
                        print("ROOM PLACEMENT STATUS : COMPLETE");
                        GeneratedRoomRefs.Add(_currentCandidateRoomInstance);

                        print("UPDATING ROOM AVAILABILITIES");

                        UpdateRoomsAvailableTiles();

                        RoomCounter++;
                    }

                    ResetValues();

                    break;
            }

            

        }
    }
    private void GenerateStartingRoom()
    {
        //CurrentGenerationState = GenerationPocessState.GENERATING_STARTING_ROOM;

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
        //CurrentGenerationState = GenerationPocessState.FINDING_NEXT_ANCHOR_POINT;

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
        CurrentGenerationState = GenerationProcessState.SELECTING_NEXT_ROOM_CANDIDATE;

        GameObject newRoom = _availableRooms[RandomnessHelper.GetRandomFromList(0, _availableRooms.Length)];

        print("Next candidate room : " + newRoom.name);

        _candidateRoomToInstanciate = newRoom;

    }

    private void GenerateTestRoom()
    {
        CurrentGenerationState = GenerationProcessState.GENERATING_TEST_ROOM;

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


        //if (!LookForMatchingAnchorTileDirection(_currentDirectionToMatch))
        //{
        //    ForceMatchingAnchor();
        //}

        //LookForMatchingAnchorTileDirection(_currentDirectionToMatch);
    }


    //This method will need refactoring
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

    //private GenerationPocessState CheckIfValidPlacement()
    //{
    //    if (_currentCandidateRoomInstance.IsRoomOverlaping)
    //    {
    //        return GenerationPocessState.GENERATION_FAILED;
    //    }

    //    return GenerationPocessState.GENERATION_COMPLETE;
    //}

    private void CheckIfValidPlacement()
    {
        if (_currentCandidateRoomInstance.IsRoomOverlaping)
        {
            CurrentGenerationStatus = GenerationProcessStatus.STATUS_FAILED;
        }

        else

        {
            CurrentGenerationStatus = GenerationProcessStatus.STATUS_COMPLETE;
        }
    }
    private void UpdateRoomsAvailableTiles()
    {
        if (_currentAnchorRoom == null)
        {
            print("_currentAnchorRoom is null");

            return;
        }

        if (_currentAnchorRoom.AvailableTileConnectorsArray == null)
        {
            print("_currentAnchorRoom.AvailableTileConnectorsArray is null");
            return;
        }

        if (_currentCandidateRoomInstance == null)
        {
            print("_currentCandidateRoomInstance is null");

            return;
        }

        if (_currentCandidateRoomInstance.AvailableTileConnectorsArray == null)
        {
            print("_currentCandidateRoomInstance.AvailableTileConnectorsArray is null");
            return;
        }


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

    //private IEnumerator GeneratingCoroutine(float stepIntervals)
    //{

    //    //Generating Starting Room : 
    //    GenerateStartingRoom();

    //    CurrentGenerationState = GenerationPocessState.FINDING_NEXT_ANCHOR_POINT;

    //    while (true)
    //    {
    //        if (RoomCounter >= AmountOfRoomsToCreate) //Check when reach amount of rooms to create
    //        {
    //            yield break;
    //        }

    //        do
    //        {

    //            switch (CurrentGenerationState)
    //            {
    //                case GenerationPocessState.FINDING_NEXT_ANCHOR_POINT:

    //                    print("Finding new Anchor Point");

    //                        FindNewAnchorPoint();

    //                    break;

    //                case GenerationPocessState.SELECTING_NEXT_ROOM_CANDIDATE:

    //                    print("Selecting Next Room Candidate");

    //                    FindNextRoomCandidate();
                        
    //                    break;

    //                case GenerationPocessState.GENERATING_TEST_ROOM:

    //                    print("Generating Test Room");

    //                    GenerateTestRoom();
                        
    //                    break;

    //                case GenerationPocessState.VERIFY_ROOM_PLACEMENT:

    //                    print("Verifying Room Placement");

    //                        TestingNewRoomPlacement();
                            
    //                        CheckIfValidPlacement();

    //                    break;
    //            }


    //            if (CurrentGenerationState == GenerationPocessState.GENERATION_COMPLETE)
    //            {
    //                if (_didGenerationFailed)
    //                {
    //                    print("Generation Failed");

    //                    //GenerationProcessHelper.GenerationFailedSetNewGenerationState(CurrentGenerationState);

    //                    Destroy(_currentCandidateRoomObject);
    //                }
    //                else
    //                {
    //                    print("Generation Succeeded");

                        

    //                    GeneratedRoomRefs.Add(_currentCandidateRoomInstance);

    //                    UpdateRoomsAvailableTiles();

    //                    RoomCounter++;
    //                }

    //                ResetValues();
    //            }

    //            GenerationProcessHelper.GenerationSucceedSetNewGenerationState(CurrentGenerationState);

    //        } while (_didGenerationFailed);

    //    }

    //}
    public enum GenerationProcessState
    {
        //GENERATING_STARTING_ROOM,               //Happens only once 

        //--------------------------------------------------------

        FINDING_NEXT_ANCHOR_POINT,              //Finding next connexion point 
        SELECTING_NEXT_ROOM_CANDIDATE,          //Selecting new room to place at connexion point
                                                        
        GENERATING_TEST_ROOM,
        VERIFY_ROOM_ORIENTATION,
        CORRECT_ROOM_PLACEMENT,
        VERIFY_ROOM_PLACEMENT,
        //PLACING_ROOM,                           //Physically creating new room

        //---------------------------------------------------------

        //GENERATION_COMPLETE,
        //GENERATION_FAILED
    }

    public enum GenerationProcessStatus
    {
        STATUS_GENERATING,
        STATUS_COMPLETE,
        STATUS_FAILED,
    }

    public static class GenerationProcessHelper
    {
        public static void GenerationSucceedSetNewGenerationState(GenerationProcessState currentState)
        {
            print("Finished State : " + currentState);

            currentState = (GenerationProcessState)(((int)currentState++)%5);

            print("New State : " + currentState);
        }
        public static void GenerationFailedSetNewGenerationState(GenerationProcessState currentState)
        {
            switch (currentState)
            {
                case GenerationProcessState.VERIFY_ROOM_PLACEMENT:

                    currentState = GenerationProcessState.FINDING_NEXT_ANCHOR_POINT;

                    break;
            }
        }
    }
    public static class RandomnessHelper
    {
        public static int GetRandomFromList(int min, int max)
        {
            int selected = UnityEngine.Random.Range(min, max);

            return selected;
        }
    }
}

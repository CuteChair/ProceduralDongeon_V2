
using System.Collections;
using UnityEngine;
using System.Collections.Generic;
using System;
public class GeneratingProcess : MonoBehaviour
{
    public static event Action<RoomInstance, float> OnChangedDirection;

    [Header("Assignable dependencies")]
    [SerializeField] 
    private GenerationTypeData generationTypeSO;

    [SerializeField]
    private HallwayRules _hallwayRules;

    [Header("Available Rooms")]
    [SerializeField]
    private GameObject[] _availableStartingRooms;

    [SerializeField]
    private GameObject[] _availableRooms;

    [Header("Debug info")]

    public List<RoomInstance> GeneratedRoomRefs = new List<RoomInstance>();

    public GenerationProcessState CurrentGenerationState; //{ get; private set; }
    public GenerationProcessStatus CurrentGenerationStatus { get; private set; }

    private int AmountOfRoomsToCreate;
    private int RoomCounter;

    private bool _isLocationValid = true;
    private bool _areRulesRespected = true;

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

        if (_hallwayRules == null)
        {
            print("HallwayRules SO is null, please assign it in the inspector");
            return;
        }

        if (generationTypeSO == null)
        {
            print("Couldn't start generation process");
            return;
        }

        print("Starting generation process with " + generationTypeSO.name + " settings");

        SetGenerationValues();  

        StartCoroutine(GeneratingCoroutine());
    }

    private void SetGenerationValues()
    {
        AmountOfRoomsToCreate = UnityEngine.Random.Range(generationTypeSO.MinRoomCount, generationTypeSO.MaxRoomCount);

        //Hallways rules

        int maxHallways = UnityEngine.Random.Range(generationTypeSO.MinAllowedHallways, generationTypeSO.MaxAllowedHallways);
        _hallwayRules.SetMaximumHallwayAllowed(maxHallways);

    }
    private IEnumerator GeneratingCoroutine()
    {
        CurrentGenerationStatus = GenerationProcessStatus.STATUS_GENERATING;
        GenerateStartingRoom();

        CurrentGenerationState = GenerationProcessState.FINDING_NEXT_ANCHOR_POINT;


        while (RoomCounter <= AmountOfRoomsToCreate)
        {
                switch (CurrentGenerationState)
                {
                    case GenerationProcessState.FINDING_NEXT_ANCHOR_POINT:

                        //print("FINDING_NEXT_ANCHOR_POINT");

                        FindNewAnchorPoint();
                                            
                        break;

                    case GenerationProcessState.SELECTING_NEXT_ROOM_CANDIDATE:

                        //print("SELECTING_NEXT_ROOM_CANDIDATE");

                            FindNextRoomCandidate();
                                                                                           
                        break;

                    case GenerationProcessState.GENERATING_TEST_ROOM:

                        //print("GENERATING_TEST_ROOM");

                        GenerateTestRoom();
                                           
                        break;

                    case GenerationProcessState.VERIFY_ROOM_ORIENTATION:

                        //print("VERIFY_ROOM_ORIENTATION");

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

                        //print("VERIFY_ROOM_PLACEMENT");

                        _areRulesRespected = CheckRulesRespected(_currentAnchorRoom, _currentCandidateRoomInstance);

                        _isLocationValid = CheckIfValidPlacement();

                        SetFinalGenerationStatus();

                        if (CurrentGenerationStatus == GenerationProcessStatus.STATUS_FAILED)
                        {
                            print("ROOM PLACEMENT STATUS : FAILED");

                            Destroy(_currentCandidateRoomObject);
                        }
                        if (CurrentGenerationStatus == GenerationProcessStatus.STATUS_COMPLETE)
                        {
                            print("ROOM PLACEMENT STATUS : COMPLETE");
                            GeneratedRoomRefs.Add(_currentCandidateRoomInstance);

                            //print("UPDATING ROOM AVAILABILITIES");

                            UpdateRoomsAvailableTiles();

                            RoomCounter++;
                        }

                        ResetValues();

                        break;
                }

               CurrentGenerationState = GenerationProcessHelper.FollowingGenerationState(CurrentGenerationState);

            
               yield return new WaitForSeconds(.01f); //Generator starts to make mistakes if the steps intervall get quicker

        } 

            yield break;
        
    }

    #region //DEBUG
    //public void OnExecuteCurrentGenerationStep(InputAction.CallbackContext ctx)
    //{
    //    if (ctx.canceled)
    //    {

    //        switch (CurrentGenerationState)
    //        {

    //            case GenerationProcessState.FINDING_NEXT_ANCHOR_POINT:

    //                print("FINDING_NEXT_ANCHOR_POINT");

    //                FindNewAnchorPoint();

    //                break;

    //            case GenerationProcessState.SELECTING_NEXT_ROOM_CANDIDATE:

    //                print("SELECTING_NEXT_ROOM_CANDIDATE");

    //                FindNextRoomCandidate();

    //                break;

    //            case GenerationProcessState.GENERATING_TEST_ROOM:

    //                print("GENERATING_TEST_ROOM");

    //                GenerateTestRoom();

    //                break;

    //            case GenerationProcessState.VERIFY_ROOM_ORIENTATION:

    //                print("VERIFY_ROOM_ORIENTATION");

    //                if (!LookForMatchingAnchorTileDirection(_currentDirectionToMatch))
    //                {
    //                    ForceMatchingAnchor();
    //                }

    //                LookForMatchingAnchorTileDirection(_currentDirectionToMatch);

    //                break;

    //            case GenerationProcessState.CORRECT_ROOM_PLACEMENT:

    //                TestingNewRoomPlacement();

    //                break;

    //            case GenerationProcessState.VERIFY_ROOM_PLACEMENT:

    //                print("VERIFY_ROOM_PLACEMENT");

    //                CheckIfValidPlacement();

    //                if (CurrentGenerationStatus == GenerationProcessStatus.STATUS_FAILED)
    //                {
    //                    print("ROOM PLACEMENT STATUS : FAILED");

    //                    Destroy(_currentCandidateRoomObject);
    //                }
    //                if (CurrentGenerationStatus == GenerationProcessStatus.STATUS_COMPLETE)
    //                {
    //                    print("ROOM PLACEMENT STATUS : COMPLETE");
    //                    GeneratedRoomRefs.Add(_currentCandidateRoomInstance);

    //                    print("UPDATING ROOM AVAILABILITIES");

    //                    UpdateRoomsAvailableTiles();

    //                    RoomCounter++;
    //                }

    //                ResetValues();

    //                break;
    //        }
    //    }
    //}

    //public void NextGenerationStep(InputAction.CallbackContext ctx)
    //{
    //    if (ctx.canceled)
    //    {
    //        GenerationProcessState newState = (GenerationProcessState)(((int)CurrentGenerationState + 1) % 6);

    //        CurrentGenerationState = newState;

    //        print("Switch to : " + CurrentGenerationState);
    //    }
    //}

    #endregion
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

        //print($"Selected Tile Script Reference : {selectedTileRef}");

        //print($"Selected Tile Object Reference : {selectedTileRef.gameObject.name}");

        _currentAnchorRoom = newRoomInstance;
        _currentAnchorTile = selectedTileRef;


    }

    private void FindNextRoomCandidate()
    {
        //CurrentGenerationState = GenerationProcessState.SELECTING_NEXT_ROOM_CANDIDATE;

        GameObject newRoom = _availableRooms[RandomnessHelper.GetRandomFromList(0, _availableRooms.Length)];

        //print("Next candidate room : " + newRoom.name);

        _candidateRoomToInstanciate = newRoom;

    }

    private bool CheckRulesRespected(RoomInstance anchorRoom, RoomInstance candidateRoom)
    {

        if (candidateRoom.RoomTags.Contains(RoomCategoriesTags.HALLWAY))
        {
            if (!_hallwayRules.CanPlaceHallwayHere(anchorRoom, candidateRoom))
            {
                
                return false;
            }
        }

        return true;

    }

    private void GenerateTestRoom()
    {
        //CurrentGenerationState = GenerationProcessState.GENERATING_TEST_ROOM;

        //1) Create room at anchorPoint

        GameObject newRoom = Instantiate(_candidateRoomToInstanciate, _currentAnchorTile.ConnectionTileSnapPoint.position, Quaternion.identity);

        if (newRoom.TryGetComponent<RoomInstance>(out RoomInstance roomInstanceRef))
        {
            _currentCandidateRoomObject = newRoom;
            _currentCandidateRoomInstance = roomInstanceRef;
        }

        //2) Check if the candidate room has a matching anchor tile

        _currentDirectionToMatch = DirectionHelper.GetOppositeDirection(DirectionHelper.GetTileDirectionBasedOnRoomDirection(_currentAnchorTile.DefaultDirection, _currentAnchorRoom.CurrentDirection));

        //print("Direction to match = : " + _currentDirectionToMatch);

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

            //print("No matching direction");

            return false;
        }


        //print("Found matching tile : " + _currentCandidateDoorTileInstance);

        return true;


    }

    private void ForceMatchingAnchor()
    {
        //1) Select a door to force match

        int selectedIndex = RandomnessHelper.GetRandomFromList(0, _currentCandidateRoomInstance.AvailableTileConnectorsArray.Count);

        _currentCandidateDoorTileInstance = _currentCandidateRoomInstance.AvailableTileConnectorsArray[selectedIndex];

        //print($"Forcing tile : {_currentCandidateDoorTileInstance}");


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

        //print($"Current Candidate Room Position : {currentRoomPosition}");

        Vector3 neededOffset = RoomInstancePlacementHelper.DifferenceBetweenRoomOriginAndAnchorPoint(currentRoomPosition, _currentCandidateDoorTileInstance.ConnectionTileSnapPoint.position);

        //print($"Needed offset : {neededOffset}");

        Vector3 newRoomPosition = currentRoomPosition + neededOffset;

        //print($"Solved new position : {newRoomPosition}");

        _currentCandidateRoomObject.transform.position = newRoomPosition;

    }

    private bool CheckIfValidPlacement()
    {
        if (_currentCandidateRoomInstance.IsRoomOverlaping)
        {
            //CurrentGenerationStatus = GenerationProcessStatus.STATUS_FAILED;

            return false;
        }

        else

        {
            //CurrentGenerationStatus = GenerationProcessStatus.STATUS_COMPLETE;
            return true;
        }
    }

    private void SetFinalGenerationStatus()
    {
        if (!_isLocationValid || !_areRulesRespected)
        {
            CurrentGenerationStatus = GenerationProcessStatus.STATUS_FAILED;
            return;
        }

        CurrentGenerationStatus = GenerationProcessStatus.STATUS_COMPLETE;

    }
    private void UpdateRoomsAvailableTiles()
    {
        //if (_currentAnchorRoom == null)
        //{
        //    print("_currentAnchorRoom is null");

        //    return;
        //}

        //if (_currentAnchorRoom.AvailableTileConnectorsArray == null)
        //{
        //    print("_currentAnchorRoom.AvailableTileConnectorsArray is null");
        //    return;
        //}

        //if (_currentCandidateRoomInstance == null)
        //{
        //    print("_currentCandidateRoomInstance is null");

        //    return;
        //}

        //if (_currentCandidateRoomInstance.AvailableTileConnectorsArray == null)
        //{
        //    print("_currentCandidateRoomInstance.AvailableTileConnectorsArray is null");
        //    return;
        //}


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
        public static GenerationProcessState FollowingGenerationState(GenerationProcessState currentState)
        {
            //print("Finished State : " + currentState);

            GenerationProcessState newState = (GenerationProcessState)(((int)currentState + 1)%6);

            //print("New State : " + newState);

            return newState;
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
